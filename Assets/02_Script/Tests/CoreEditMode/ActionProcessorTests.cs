using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TextRPG.Core.Actions;
using TextRPG.Core.Definitions;
using TextRPG.Core.State;

namespace TextRPG.Core.Tests
{
    public class ActionProcessorTests
    {
        private static readonly ActionKind Look = new ActionKind("look");

        private ScenarioFixture _fixture;
        private GameState _state;
        private List<string> _calls;
        private FakeRule _rule;
        private FakeJudge _judge;
        private FakeExecutor _executor;
        private ActionProcessor _processor;

        [SetUp]
        public void SetUp()
        {
            _fixture = new ScenarioFixture();
            _state = GameStateFactory.Create(_fixture.Build(), _fixture.WarriorId);
            _calls = new List<string>();
            _rule = new FakeRule(Look, _calls);
            _judge = new FakeJudge(_calls);
            _executor = new FakeExecutor(_calls);
            _processor = new ActionProcessor(new ActionValidator(new[] { _rule }), _judge, _executor);
        }

        // ---- 정상 흐름 ----

        [TestCase(ActionSource.FreeText)]
        [TestCase(ActionSource.Choice)]
        public void Process_ActionWithoutCheck_SkipsJudge_ForEverySource(ActionSource source)
        {
            var request = Request(source: source);

            var result = _processor.Process(request, _state);

            Assert.AreEqual(ActionStatus.Completed, result.Status);
            Assert.AreEqual(request.Id, result.ActionId);
            Assert.AreSame(request, result.Plan.Request);
            Assert.IsNull(result.Resolution.Outcome);
            Assert.IsTrue(result.Resolution.Succeeded);
            Assert.IsEmpty(result.StateChanges);
            Assert.IsEmpty(result.Events);
            Assert.IsFalse(result.EndsPlaythrough);
            CollectionAssert.AreEqual(new[] { "validate", "plan", "execute" }, _calls);
        }

        [Test]
        public void Process_ActionWithCheck_RunsEveryStageInOrder()
        {
            RequireCheck();

            var result = _processor.Process(Request(), _state);

            CollectionAssert.AreEqual(new[] { "validate", "plan", "judge", "execute" }, _calls);
            Assert.AreSame(result.Plan.Check, _judge.ReceivedCheck);
            Assert.AreSame(result.Resolution, _executor.ReceivedResolution);
            Assert.AreEqual(CheckOutcome.Success, result.Resolution.Outcome);
        }

        [Test]
        public void Process_StatChange_IsAppliedAndReported()
        {
            SetStatOnExecute(_fixture.Strength.Id, 2);

            var result = _processor.Process(Request(), _state);

            var change = result.StateChanges.Single();
            Assert.AreEqual(_fixture.Strength.Id, change.StatId);
            Assert.AreEqual(4, change.Before);
            Assert.AreEqual(2, change.After);
            Assert.AreEqual(2, _state.Stats[_fixture.Strength.Id]);
        }

        [Test]
        public void Process_EventsAndEnding_AreReported_AndListsAreReadOnly()
        {
            var gameEvent = new FakeEvent();
            var events = new List<IGameEvent> { gameEvent };
            _executor.OnExecute = (plan, resolution) => new ActionExecution(events: events, endsPlaythrough: true);

            var result = _processor.Process(Request(), _state);
            events.Clear();

            Assert.AreSame(gameEvent, result.Events.Single());
            Assert.IsTrue(result.EndsPlaythrough);
            Assert.Throws<NotSupportedException>(() => ((IList)result.Events).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList)result.StateChanges).Add(null));
        }

        // ---- 검증에서 멈추는 경우 ----

        private static IEnumerable<TestCaseData> MalformedRequests()
        {
            yield return Case("EmptyId", ActionErrorCode.MissingActionId,
                actor => new ActionRequest(default, ActionSource.FreeText, actor, Look, "본다"));
            yield return Case("UnknownSource", ActionErrorCode.UnknownSource,
                actor => new ActionRequest(ActionId.New(), (ActionSource)99, actor, Look, "본다"));
            yield return Case("BlankText", ActionErrorCode.MissingText,
                actor => new ActionRequest(ActionId.New(), ActionSource.FreeText, actor, Look, " "));
            yield return Case("OtherActor", ActionErrorCode.ActorMismatch,
                actor => new ActionRequest(ActionId.New(), ActionSource.FreeText, PlaythroughId.New(), Look, "본다"));
            yield return Case("EmptyActor", ActionErrorCode.ActorMismatch,
                actor => new ActionRequest(ActionId.New(), ActionSource.FreeText, default, Look, "본다"));
            yield return Case("EmptyKind", ActionErrorCode.MissingKind,
                actor => new ActionRequest(ActionId.New(), ActionSource.FreeText, actor, default, "본다"));
            yield return Case("UnsupportedKind", ActionErrorCode.UnsupportedAction,
                actor => new ActionRequest(ActionId.New(), ActionSource.FreeText, actor, new ActionKind("fly"), "난다"));
        }

        private static TestCaseData Case(
            string name, ActionErrorCode expected, Func<PlaythroughId, ActionRequest> create) =>
            new TestCaseData(expected, create).SetName("Process_Malformed_" + name + "_IsRejectedBeforeRule");

        [TestCaseSource(nameof(MalformedRequests))]
        public void Process_MalformedRequest(ActionErrorCode expected, Func<PlaythroughId, ActionRequest> create)
        {
            SetStatOnExecute(_fixture.Strength.Id, 0);

            var result = _processor.Process(create(_state.PlaythroughId), _state);

            Assert.AreEqual(ActionStatus.Rejected, result.Status);
            Assert.AreEqual(expected, result.ErrorCode);
            CollectionAssert.IsEmpty(_calls);
            AssertStateUnchanged();
        }

        [Test]
        public void Process_MissingParameter_AsksForClarification_AndStops()
        {
            SetStatOnExecute(_fixture.Strength.Id, 0);
            _rule.OnValidate = (request, state) => request.Parameters is FakeParameters
                ? ActionValidation.Valid
                : ActionValidation.Clarify(ActionErrorCode.MissingParameter, "무엇을 볼지 모른다.");

            var missing = _processor.Process(Request(), _state);

            Assert.AreEqual(ActionStatus.NeedsClarification, missing.Status);
            Assert.AreEqual(ActionErrorCode.MissingParameter, missing.ErrorCode);
            Assert.IsNull(missing.Plan);
            CollectionAssert.AreEqual(new[] { "validate" }, _calls);
            AssertStateUnchanged();

            var supplied = _processor.Process(Request(parameters: new FakeParameters()), _state);
            Assert.AreEqual(ActionStatus.Completed, supplied.Status);
        }

        [Test]
        public void Process_RejectedByRule_Stops()
        {
            SetStatOnExecute(_fixture.Strength.Id, 0);
            _rule.OnValidate = (request, state) =>
                ActionValidation.Invalid(ActionErrorCode.NotAllowedInState, "지금은 볼 수 없다.");

            var result = _processor.Process(Request(), _state);

            Assert.AreEqual(ActionStatus.Rejected, result.Status);
            Assert.AreEqual(ActionErrorCode.NotAllowedInState, result.ErrorCode);
            CollectionAssert.AreEqual(new[] { "validate" }, _calls);
            AssertStateUnchanged();
        }

        // ---- 판정 실패와 시스템 오류 ----

        [Test]
        public void Process_FailedCheck_IsCompletedAndStillExecuted()
        {
            RequireCheck();
            _judge.OnJudge = check => ActionResolution.FromCheck(CheckOutcome.Failure);
            SetStatOnExecute(_fixture.Strength.Id, 3);

            var result = _processor.Process(Request(), _state);

            Assert.AreEqual(ActionStatus.Completed, result.Status);
            Assert.IsFalse(result.Resolution.Succeeded);
            Assert.IsNull(result.Exception);
            Assert.AreEqual(3, _state.Stats[_fixture.Strength.Id], "실패한 행동도 결과를 남길 수 있어야 한다.");
        }

        [TestCase("validate")]
        [TestCase("plan")]
        [TestCase("judge")]
        [TestCase("execute")]
        public void Process_ExceptionInStage_IsSystemError_StopsThere_AndKeepsState(string stage)
        {
            var error = new InvalidOperationException("고장");
            RequireCheck();
            SetStatOnExecute(_fixture.Strength.Id, 0);
            if (stage == "validate") _rule.OnValidate = (request, state) => throw error;
            if (stage == "plan") _rule.OnPlan = (request, state) => throw error;
            if (stage == "judge") _judge.OnJudge = check => throw error;
            if (stage == "execute") _executor.OnExecute = (plan, resolution) => throw error;

            var request = Request();
            var result = _processor.Process(request, _state);

            Assert.AreEqual(ActionStatus.SystemError, result.Status);
            Assert.AreEqual(request.Id, result.ActionId);
            Assert.AreSame(error, result.Exception);
            Assert.IsNull(result.Resolution);
            Assert.AreEqual(stage, _calls.Last());
            AssertStateUnchanged();
        }

        [Test]
        public void Process_InvalidStatChange_IsSystemError_AndKeepsState()
        {
            SetStatOnExecute(_fixture.Strength.Id, 6);
            var outOfRange = _processor.Process(Request(), _state);

            SetStatOnExecute(ScenarioFixture.NewId<StatDefinition>(), 1);
            var unknownStat = _processor.Process(Request(), _state);

            Assert.IsInstanceOf<ArgumentOutOfRangeException>(outOfRange.Exception);
            Assert.IsInstanceOf<KeyNotFoundException>(unknownStat.Exception);
            Assert.AreEqual(ActionStatus.SystemError, outOfRange.Status);
            Assert.AreEqual(ActionStatus.SystemError, unknownStat.Status);
            Assert.IsEmpty(outOfRange.StateChanges);
            AssertStateUnchanged();
        }

        [Test]
        public void Process_CheckWithoutOutcome_IsSystemError_NotSuccess()
        {
            RequireCheck();
            _judge.OnJudge = check => ActionResolution.WithoutCheck;

            Assert.AreEqual(ActionStatus.SystemError, _processor.Process(Request(), _state).Status);
            CollectionAssert.DoesNotContain(_calls, "execute");
        }

        [Test]
        public void Process_PlanForAnotherRequest_IsSystemError()
        {
            _rule.OnPlan = (request, state) => new ActionPlan(Request(), TimeSpan.Zero);

            Assert.AreEqual(ActionStatus.SystemError, _processor.Process(Request(), _state).Status);
            CollectionAssert.DoesNotContain(_calls, "execute");
        }

        // ---- 구성과 인자 오류 ----

        [Test]
        public void Validator_DuplicateNullOrEmptyRule_IsRejected()
        {
            Assert.Throws<ArgumentException>(
                () => new ActionValidator(new[] { _rule, new FakeRule(Look, _calls) }));
            Assert.Throws<ArgumentException>(() => new ActionValidator(new IActionRule[] { null }));
            Assert.Throws<ArgumentException>(() => new ActionValidator(new[] { new FakeRule(default, _calls) }));
        }

        [Test]
        public void Validation_WithoutErrorCode_CannotBeInvalidOrClarify()
        {
            Assert.Throws<ArgumentException>(() => ActionValidation.Invalid(ActionErrorCode.None, "이유 없음"));
            Assert.Throws<ArgumentException>(() => ActionValidation.Clarify(ActionErrorCode.None, "이유 없음"));
        }

        [Test]
        public void Process_NullArgument_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _processor.Process(null, _state));
            Assert.Throws<ArgumentNullException>(() => _processor.Process(Request(), null));
        }

        private ActionRequest Request(
            ActionSource source = ActionSource.FreeText, IActionParameters parameters = null) =>
            new ActionRequest(
                ActionId.New(), source, _state.PlaythroughId, Look, "주변을 본다", parameters: parameters);

        private void RequireCheck() =>
            _rule.OnPlan = (request, state) => new ActionPlan(
                request, TimeSpan.FromMinutes(5), new ActionCheck(state, _fixture.Strength.Id, RiskLevel.Safe));

        private void SetStatOnExecute(EntityId<StatDefinition> statId, int value) =>
            _executor.OnExecute = (plan, resolution) => new ActionExecution(new StatChangeRequest(statId, value));

        private void AssertStateUnchanged()
        {
            Assert.AreEqual(4, _state.Stats[_fixture.Strength.Id]);
            Assert.AreEqual(2, _state.Stats[_fixture.Wisdom.Id]);
            Assert.AreEqual(2, _state.Stats.Count);
        }
    }
}

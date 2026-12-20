using System;
using System.Collections.Generic;
using TextRPG.Core.Actions;
using TextRPG.Core.State;

namespace TextRPG.Core.Tests
{
    // 호출 순서를 calls에 남기는 테스트용 대역들. 기본 동작은 "판정 없이 아무것도 바꾸지 않고 성공"이다.
    internal class FakeRule : IActionRule
    {
        private readonly List<string> _calls;

        public ActionKind Kind { get; }
        public Func<ActionRequest, GameState, ActionValidation> OnValidate = (request, state) => ActionValidation.Valid;
        public Func<ActionRequest, GameState, ActionPlan> OnPlan =
            (request, state) => new ActionPlan(request, TimeSpan.Zero);

        public FakeRule(ActionKind kind, List<string> calls)
        {
            Kind = kind;
            _calls = calls;
        }

        public ActionValidation Validate(ActionRequest request, GameState state)
        {
            _calls.Add("validate");
            return OnValidate(request, state);
        }

        public ActionPlan CreatePlan(ActionRequest request, GameState state)
        {
            _calls.Add("plan");
            return OnPlan(request, state);
        }
    }

    internal class FakeJudge : IActionJudge
    {
        private readonly List<string> _calls;

        public ActionCheck ReceivedCheck;
        public Func<ActionCheck, ActionResolution> OnJudge = check => ActionResolution.FromCheck(CheckOutcome.Success);

        public FakeJudge(List<string> calls) => _calls = calls;

        public ActionResolution Judge(ActionCheck check)
        {
            _calls.Add("judge");
            ReceivedCheck = check;
            return OnJudge(check);
        }
    }

    internal class FakeExecutor : IActionExecutor
    {
        private readonly List<string> _calls;

        public ActionResolution ReceivedResolution;
        public Func<ActionPlan, ActionResolution, ActionExecution> OnExecute = (plan, resolution) => new ActionExecution();

        public FakeExecutor(List<string> calls) => _calls = calls;

        public ActionExecution Execute(ActionPlan plan, ActionResolution resolution, GameState state)
        {
            _calls.Add("execute");
            ReceivedResolution = resolution;
            return OnExecute(plan, resolution);
        }
    }

    internal class FakeEvent : IGameEvent
    {
    }

    internal class FakeParameters : IActionParameters
    {
    }
}

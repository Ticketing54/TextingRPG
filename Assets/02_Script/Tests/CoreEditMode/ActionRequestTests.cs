using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TextRPG.Core.Actions;
using TextRPG.Core.Definitions;
using TextRPG.Core.State;

namespace TextRPG.Core.Tests
{
    public class ActionRequestTests
    {
        private ScenarioFixture _fixture;
        private GameState _state;

        [SetUp]
        public void SetUp()
        {
            _fixture = new ScenarioFixture();
            _state = GameStateFactory.Create(_fixture.Build(), _fixture.WarriorId);
        }

        [Test]
        public void ActionId_HasValueEquality_RejectsEmpty_AndNewIsUnique()
        {
            var guid = Guid.NewGuid();

            Assert.IsTrue(new ActionId(guid) == new ActionId(guid));
            Assert.AreEqual(new ActionId(guid).GetHashCode(), new ActionId(guid).GetHashCode());
            Assert.IsTrue(ActionId.New() != ActionId.New());
            Assert.Throws<ArgumentException>(() => new ActionId(Guid.Empty));
            Assert.IsTrue(default(ActionId).IsEmpty);
        }

        [Test]
        public void ActionKind_ComparesKeyExactly_AndRejectsBlank()
        {
            Assert.IsTrue(new ActionKind("look") == new ActionKind("look"));
            Assert.AreEqual(new ActionKind("look").GetHashCode(), new ActionKind("look").GetHashCode());
            Assert.IsTrue(new ActionKind("look") != new ActionKind("Look"));
            Assert.Throws<ArgumentException>(() => new ActionKind(" "));
            Assert.IsTrue(default(ActionKind).IsEmpty);
            Assert.DoesNotThrow(() => default(ActionKind).GetHashCode());
        }

        [Test]
        public void ActionTarget_ReturnsIdOnlyAsItsOwnType()
        {
            var target = ActionTarget.Of(_fixture.Strength.Id);

            Assert.IsTrue(target.TryGet<StatDefinition>(out var statId));
            Assert.AreEqual(_fixture.Strength.Id, statId);
            Assert.IsFalse(target.TryGet<CharacterPresetDefinition>(out var presetId));
            Assert.IsTrue(presetId.IsEmpty);
            Assert.Throws<ArgumentException>(() => ActionTarget.Of(default(EntityId<StatDefinition>)));
        }

        [Test]
        public void ActionCheck_ReadsStatValueFromState_AndUsesDefaults()
        {
            var check = new ActionCheck(_state, _fixture.Strength.Id, RiskLevel.Dangerous);
            _state.SetStat(_fixture.Strength.Id, 0);

            Assert.AreEqual(4, check.StatValue, "계획을 세운 순간의 값을 유지해야 한다.");
            Assert.AreEqual(10, check.Difficulty);
            Assert.AreEqual(0, check.Modifier);
            Assert.AreEqual(RiskLevel.Dangerous, check.RiskLevel);
        }

        [TestCase(5, -3)]
        [TestCase(19, 3)]
        public void ActionCheck_AtRangeBoundary_IsAccepted(int difficulty, int modifier)
        {
            Assert.DoesNotThrow(
                () => new ActionCheck(_state, _fixture.Strength.Id, RiskLevel.Safe, difficulty, modifier));
        }

        [TestCase(4, 0)]
        [TestCase(20, 0)]
        [TestCase(10, -4)]
        [TestCase(10, 4)]
        public void ActionCheck_OutOfRange_IsRejected(int difficulty, int modifier)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ActionCheck(_state, _fixture.Strength.Id, RiskLevel.Safe, difficulty, modifier));
        }

        [Test]
        public void ActionPlan_WithoutCheck_NeedsNoCheckValues_AndRejectsNegativeTime()
        {
            var request = new ActionRequest(
                ActionId.New(), ActionSource.Choice, _state.PlaythroughId, new ActionKind("look"), "둘러본다");

            Assert.IsFalse(new ActionPlan(request, TimeSpan.FromMinutes(5)).RequiresCheck);
            Assert.Throws<ArgumentOutOfRangeException>(() => new ActionPlan(request, TimeSpan.FromMinutes(-1)));
            Assert.Throws<ArgumentNullException>(() => new ActionPlan(null, TimeSpan.Zero));
        }

        [TestCase(CheckOutcome.CriticalFailure, false)]
        [TestCase(CheckOutcome.Failure, false)]
        [TestCase(CheckOutcome.PartialSuccess, true)]
        [TestCase(CheckOutcome.Success, true)]
        [TestCase(CheckOutcome.CriticalSuccess, true)]
        public void ActionResolution_SucceededFollowsOutcome(CheckOutcome outcome, bool succeeded)
        {
            Assert.AreEqual(succeeded, ActionResolution.FromCheck(outcome).Succeeded);
        }

        [Test]
        public void ActionTypes_HaveNoPublicMutableMembers()
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
            var types = typeof(ActionRequest).Assembly.GetTypes()
                .Where(t => t.IsPublic && !t.IsEnum && !t.IsInterface && t.Namespace == typeof(ActionRequest).Namespace)
                .ToList();

            CollectionAssert.Contains(types, typeof(ActionPlan));
            foreach (var type in types)
            {
                Assert.IsTrue(type.IsSealed, $"{type.Name}은(는) sealed여야 한다.");
                CollectionAssert.IsEmpty(type.GetProperties(flags).Where(p => p.CanWrite).Select(p => p.Name), type.Name);
                CollectionAssert.IsEmpty(type.GetFields(flags).Select(f => f.Name), type.Name);
            }
        }
    }
}

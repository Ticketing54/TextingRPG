using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TextRPG.Core.Definitions;
using TextRPG.Core.State;

namespace TextRPG.Core.Tests
{
    public class GameStateFactoryTests
    {
        private ScenarioFixture _fixture;
        private ScenarioDefinition _scenario;

        [SetUp]
        public void SetUp()
        {
            _fixture = new ScenarioFixture();
            _scenario = _fixture.Build();
        }

        [Test]
        public void Create_RecordsScenarioPresetAndPlaythrough()
        {
            var state = GameStateFactory.Create(_scenario, _fixture.WarriorId);

            Assert.AreEqual(_scenario.Identity.Id, state.ScenarioId);
            Assert.AreEqual(3, state.ScenarioVersion);
            Assert.AreEqual(_fixture.WarriorId, state.PresetId);
            Assert.IsFalse(state.PlaythroughId.IsEmpty);
        }

        [Test]
        public void Create_PresetOverridesCommonInitialValues()
        {
            var warrior = GameStateFactory.Create(_scenario, _fixture.WarriorId);
            var traveler = GameStateFactory.Create(_scenario, _fixture.TravelerId);

            Assert.AreEqual(4, warrior.Stats[_fixture.Strength.Id]);
            Assert.AreEqual(2, warrior.Stats[_fixture.Wisdom.Id]);
            Assert.AreEqual(1, traveler.Stats[_fixture.Strength.Id]);
            Assert.AreEqual(2, traveler.Stats[_fixture.Wisdom.Id]);
        }

        [Test]
        public void Create_SamePresetTwice_GivesIndependentPlaythroughs()
        {
            var first = GameStateFactory.Create(_scenario, _fixture.WarriorId);
            var second = GameStateFactory.Create(_scenario, _fixture.WarriorId);

            first.SetStat(_fixture.Strength.Id, 0);

            Assert.AreNotEqual(first.PlaythroughId, second.PlaythroughId);
            Assert.AreEqual(0, first.Stats[_fixture.Strength.Id]);
            Assert.AreEqual(4, second.Stats[_fixture.Strength.Id]);
        }

        [Test]
        public void ChangingState_DoesNotAffectDefinition()
        {
            var state = GameStateFactory.Create(_scenario, _fixture.WarriorId);

            state.SetStat(_fixture.Strength.Id, 0);
            state.SetStat(_fixture.Wisdom.Id, 5);

            Assert.AreEqual(4, _scenario.Presets.GetRequired(_fixture.WarriorId).StatOverrides[_fixture.Strength.Id]);
            Assert.AreEqual(1, _scenario.InitialState.StatValues[_fixture.Strength.Id]);
            Assert.AreEqual(2, _scenario.InitialState.StatValues[_fixture.Wisdom.Id]);
            Assert.AreEqual(4, GameStateFactory.Create(_scenario, _fixture.WarriorId).Stats[_fixture.Strength.Id]);
        }

        [Test]
        public void Create_MissingPresetOrScenario_Fails()
        {
            Assert.Throws<KeyNotFoundException>(
                () => GameStateFactory.Create(_scenario, ScenarioFixture.NewId<CharacterPresetDefinition>()));
            Assert.Throws<KeyNotFoundException>(() => GameStateFactory.Create(_scenario, default));
            Assert.Throws<ArgumentNullException>(() => GameStateFactory.Create(null, _fixture.WarriorId));
        }

        [Test]
        public void SetStat_UnknownStat_FailsWithoutAddingIt()
        {
            var state = GameStateFactory.Create(_scenario, _fixture.WarriorId);

            Assert.Throws<KeyNotFoundException>(() => state.SetStat(ScenarioFixture.NewId<StatDefinition>(), 1));
            Assert.AreEqual(2, state.Stats.Count);
        }

        [TestCase(-1)]
        [TestCase(6)]
        public void SetStat_OutOfRange_FailsAndKeepsPreviousValue(int value)
        {
            var state = GameStateFactory.Create(_scenario, _fixture.WarriorId);

            Assert.Throws<ArgumentOutOfRangeException>(() => state.SetStat(_fixture.Strength.Id, value));
            Assert.AreEqual(4, state.Stats[_fixture.Strength.Id]);
            Assert.AreEqual(2, state.Stats[_fixture.Wisdom.Id]);
        }

        [TestCase(0)]
        [TestCase(5)]
        public void SetStat_AtRangeBoundary_IsApplied(int value)
        {
            var state = GameStateFactory.Create(_scenario, _fixture.WarriorId);

            state.SetStat(_fixture.Strength.Id, value);

            Assert.AreEqual(value, state.Stats[_fixture.Strength.Id]);
        }

        [Test]
        public void Stats_CannotBeModifiedThroughExposedCollection()
        {
            var state = GameStateFactory.Create(_scenario, _fixture.WarriorId);
            var exposed = state.Stats as IDictionary;

            Assert.IsNotNull(exposed);
            Assert.Throws<NotSupportedException>(() => exposed[_fixture.Strength.Id] = 0);
            Assert.AreEqual(4, state.Stats[_fixture.Strength.Id]);
        }

        // 다른 어셈블리(AI, UI)는 GameState를 직접 만들거나 바꿀 수 없어야 한다.
        [Test]
        public void GameState_ExposesOnlyReadAccessOutsideCore()
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            var type = typeof(GameState);

            CollectionAssert.IsEmpty(type.GetConstructors());
            CollectionAssert.IsEmpty(type.GetFields(flags));
            CollectionAssert.IsEmpty(type.GetProperties(flags).Where(p => p.GetSetMethod() != null));
            CollectionAssert.IsEmpty(type.GetMethods(flags).Where(m => !m.IsSpecialName).Select(m => m.Name));
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TextRPG.Core.Definitions;

namespace TextRPG.Core.Tests
{
    public class ScenarioDefinitionTests
    {
        private ScenarioFixture _fixture;

        [SetUp]
        public void SetUp() => _fixture = new ScenarioFixture();

        [Test]
        public void ValidInput_ExposesDefinedData()
        {
            var scenario = _fixture.Build();

            Assert.AreEqual("test-scenario", scenario.Identity.Key);
            Assert.AreEqual(3, scenario.Identity.Version);
            Assert.AreEqual(1, scenario.Identity.SchemaVersion);
            Assert.AreEqual("시험 시나리오", scenario.Metadata.Title);
            Assert.AreEqual("힘", scenario.Stats.GetRequired(_fixture.Strength.Id).DisplayName);
            Assert.AreEqual(4, scenario.Presets.GetRequired(_fixture.WarriorId).StatOverrides[_fixture.Strength.Id]);
            Assert.AreEqual(2, scenario.InitialState.StatValues[_fixture.Wisdom.Id]);
        }

        [Test]
        public void ChangingInputCollections_DoesNotAffectDefinition()
        {
            var scenario = _fixture.Build();

            _fixture.Stats.Clear();
            _fixture.Presets.Clear();
            _fixture.InitialStats[_fixture.Strength.Id] = 5;
            _fixture.WarriorStats[_fixture.Strength.Id] = 0;

            Assert.AreEqual(2, scenario.Stats.GetAll().Count);
            Assert.AreEqual(2, scenario.Presets.GetAll().Count);
            Assert.AreEqual(1, scenario.InitialState.StatValues[_fixture.Strength.Id]);
            Assert.AreEqual(4, scenario.Presets.GetRequired(_fixture.WarriorId).StatOverrides[_fixture.Strength.Id]);
        }

        [Test]
        public void ReturnedDictionaries_CannotBeModified()
        {
            var scenario = _fixture.Build();
            var id = _fixture.Strength.Id;

            AssertReadOnly(scenario.InitialState.StatValues, id);
            AssertReadOnly(scenario.Presets.GetRequired(_fixture.WarriorId).StatOverrides, id);
        }

        // 새 정의 타입이나 속성을 추가할 때 setter나 공개 필드가 섞이는 것을 막는다.
        [Test]
        public void DefinitionTypes_HaveNoPublicMutableMembers()
        {
            var types = typeof(ScenarioDefinition).Assembly.GetTypes()
                .Where(t => t.IsClass && t.IsPublic && t.Namespace == typeof(ScenarioDefinition).Namespace)
                .ToList();
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;

            CollectionAssert.Contains(types, typeof(ScenarioDefinition));
            foreach (var type in types)
            {
                Assert.IsTrue(type.IsSealed, $"{type.Name}은(는) sealed여야 한다.");
                CollectionAssert.IsEmpty(type.GetProperties(flags).Where(p => p.CanWrite).Select(p => p.Name), type.Name);
                CollectionAssert.IsEmpty(type.GetFields(flags).Select(f => f.Name), type.Name);
            }
        }

        [Test]
        public void Stat_DefaultRangeIsZeroToFive_AndInvalidRangeIsRejected()
        {
            Assert.AreEqual(0, _fixture.Strength.MinValue);
            Assert.AreEqual(5, _fixture.Strength.MaxValue);
            Assert.Throws<ArgumentException>(
                () => new StatDefinition(ScenarioFixture.NewId<StatDefinition>(), "bad", "bad", minValue: 3, maxValue: 2));
        }

        [TestCase(0)]
        [TestCase(5)]
        public void PresetStat_AtRangeBoundary_IsAccepted(int value)
        {
            ReplaceWarrior(_fixture.Strength.Id, value);

            Assert.DoesNotThrow(() => _fixture.Build());
        }

        [TestCase(-1)]
        [TestCase(6)]
        public void PresetStat_OutOfRange_IsRejected(int value)
        {
            ReplaceWarrior(_fixture.Strength.Id, value);

            Assert.Throws<ArgumentException>(() => _fixture.Build());
        }

        [Test]
        public void PresetStat_UnknownStat_IsRejected()
        {
            ReplaceWarrior(ScenarioFixture.NewId<StatDefinition>(), 1);

            Assert.Throws<ArgumentException>(() => _fixture.Build());
        }

        [TestCase(-1)]
        [TestCase(6)]
        public void InitialStat_OutOfRange_IsRejected(int value)
        {
            _fixture.InitialStats[_fixture.Strength.Id] = value;

            Assert.Throws<ArgumentException>(() => _fixture.Build());
        }

        [Test]
        public void InitialStat_UnknownOrMissingStat_IsRejected()
        {
            _fixture.InitialStats.Remove(_fixture.Wisdom.Id);
            Assert.Throws<ArgumentException>(() => _fixture.Build());

            _fixture.InitialStats[_fixture.Wisdom.Id] = 2;
            _fixture.InitialStats[ScenarioFixture.NewId<StatDefinition>()] = 1;
            Assert.Throws<ArgumentException>(() => _fixture.Build());
        }

        [Test]
        public void Scenario_WithoutPreset_IsRejected()
        {
            _fixture.Presets.Clear();

            Assert.Throws<ArgumentException>(() => _fixture.Build());
        }

        [Test]
        public void DuplicateKey_IsRejectedWithinOneKind()
        {
            _fixture.Stats.Add(new StatDefinition(ScenarioFixture.NewId<StatDefinition>(), "strength", "다른 힘"));
            Assert.Throws<ArgumentException>(() => _fixture.Build());

            _fixture = new ScenarioFixture();
            _fixture.Presets.Add(Preset("warrior"));
            Assert.Throws<ArgumentException>(() => _fixture.Build());
        }

        [Test]
        public void SameKey_AcrossDifferentKinds_IsAccepted()
        {
            _fixture.Presets.Add(Preset("strength"));

            Assert.DoesNotThrow(() => _fixture.Build());
        }

        [Test]
        public void Identity_InvalidValues_AreRejected()
        {
            var id = new ScenarioId(Guid.NewGuid());

            Assert.Throws<ArgumentException>(() => new ScenarioIdentity(default, "key", 1, 1));
            Assert.Throws<ArgumentException>(() => new ScenarioIdentity(id, " ", 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScenarioIdentity(id, "key", 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScenarioIdentity(id, "key", 1, 0));
        }

        [Test]
        public void Definitions_EmptyIdOrBlankName_AreRejected()
        {
            var none = new Dictionary<EntityId<StatDefinition>, int>();

            Assert.Throws<ArgumentException>(() => new ScenarioMetadata(""));
            Assert.Throws<ArgumentException>(() => new StatDefinition(default, "key", "name"));
            Assert.Throws<ArgumentException>(
                () => new StatDefinition(ScenarioFixture.NewId<StatDefinition>(), "", "name"));
            Assert.Throws<ArgumentException>(() => new CharacterPresetDefinition(default, "key", "name", none));
            Assert.Throws<ArgumentException>(
                () => new CharacterPresetDefinition(ScenarioFixture.NewId<CharacterPresetDefinition>(), "key", "", none));
        }

        private static CharacterPresetDefinition Preset(string key) => new CharacterPresetDefinition(
            ScenarioFixture.NewId<CharacterPresetDefinition>(), key, key, new Dictionary<EntityId<StatDefinition>, int>());

        private void ReplaceWarrior(EntityId<StatDefinition> statId, int value) =>
            _fixture.Presets[0] = new CharacterPresetDefinition(
                _fixture.WarriorId, "warrior", "전사", new Dictionary<EntityId<StatDefinition>, int> { [statId] = value });

        private static void AssertReadOnly(
            IReadOnlyDictionary<EntityId<StatDefinition>, int> values, EntityId<StatDefinition> id)
        {
            var before = values[id];
            var exposed = values as IDictionary;

            Assert.IsNotNull(exposed);
            Assert.Throws<NotSupportedException>(() => exposed[id] = before + 1);
            Assert.Throws<NotSupportedException>(() => exposed.Clear());
            Assert.AreEqual(before, values[id]);
        }
    }
}

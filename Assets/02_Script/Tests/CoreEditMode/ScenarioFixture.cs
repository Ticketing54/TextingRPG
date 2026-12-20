using System;
using System.Collections.Generic;
using TextRPG.Core.Definitions;

namespace TextRPG.Core.Tests
{
    // 능력치 2개와 프리셋 2개를 가진 최소 시나리오. 테스트마다 필요한 부분만 바꿔 쓴다.
    // 공통 초기값은 힘 1, 지혜 2이고 전사 프리셋은 힘만 4로 바꾼다.
    internal class ScenarioFixture
    {
        public readonly StatDefinition Strength = new StatDefinition(NewId<StatDefinition>(), "strength", "힘");
        public readonly StatDefinition Wisdom = new StatDefinition(NewId<StatDefinition>(), "wisdom", "지혜");

        public readonly List<StatDefinition> Stats;
        public readonly Dictionary<EntityId<StatDefinition>, int> InitialStats;
        public readonly Dictionary<EntityId<StatDefinition>, int> WarriorStats;
        public readonly List<CharacterPresetDefinition> Presets;

        public readonly EntityId<CharacterPresetDefinition> WarriorId = NewId<CharacterPresetDefinition>();
        public readonly EntityId<CharacterPresetDefinition> TravelerId = NewId<CharacterPresetDefinition>();

        public ScenarioFixture()
        {
            Stats = new List<StatDefinition> { Strength, Wisdom };
            InitialStats = new Dictionary<EntityId<StatDefinition>, int> { [Strength.Id] = 1, [Wisdom.Id] = 2 };
            WarriorStats = new Dictionary<EntityId<StatDefinition>, int> { [Strength.Id] = 4 };
            Presets = new List<CharacterPresetDefinition>
            {
                new CharacterPresetDefinition(WarriorId, "warrior", "전사", WarriorStats),
                new CharacterPresetDefinition(
                    TravelerId, "traveler", "여행자", new Dictionary<EntityId<StatDefinition>, int>())
            };
        }

        public ScenarioDefinition Build() => new ScenarioDefinition(
            new ScenarioIdentity(new ScenarioId(Guid.NewGuid()), "test-scenario", version: 3, schemaVersion: 1),
            new ScenarioMetadata("시험 시나리오"),
            Stats,
            Presets,
            new InitialStateDefinition(InitialStats));

        public static EntityId<T> NewId<T>() => new EntityId<T>(Guid.NewGuid());
    }
}

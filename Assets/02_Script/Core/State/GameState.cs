using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using TextRPG.Core.Definitions;

namespace TextRPG.Core.State
{
    // 플레이 한 판의 현재 상태. 밖에서는 읽기만 할 수 있고, 변경은 Core 내부의 담당 시스템만 한다.
    public sealed class GameState
    {
        // 변경할 값을 검사하는 데만 쓴다. 불변이므로 다른 플레이와 공유해도 안전하다.
        private readonly IReadOnlyRegistry<StatDefinition> _statDefinitions;
        private readonly Dictionary<EntityId<StatDefinition>, int> _stats;

        public PlaythroughId PlaythroughId { get; }
        public ScenarioId ScenarioId { get; }
        public int ScenarioVersion { get; }
        public EntityId<CharacterPresetDefinition> PresetId { get; }
        public IReadOnlyDictionary<EntityId<StatDefinition>, int> Stats { get; }

        // stats의 소유권을 넘겨받는다. 호출한 쪽은 이후 stats를 사용하지 않아야 한다.
        internal GameState(
            PlaythroughId playthroughId, ScenarioDefinition scenario,
            EntityId<CharacterPresetDefinition> presetId, Dictionary<EntityId<StatDefinition>, int> stats)
        {
            PlaythroughId = playthroughId;
            ScenarioId = scenario.Identity.Id;
            ScenarioVersion = scenario.Identity.Version;
            PresetId = presetId;
            _statDefinitions = scenario.Stats;
            _stats = stats;
            Stats = new ReadOnlyDictionary<EntityId<StatDefinition>, int>(_stats);
        }

        // 정의되지 않은 능력치이거나 범위를 벗어나면 예외를 던지고 상태는 그대로 둔다. 값을 범위에 맞춰 자르지 않는다.
        internal void SetStat(EntityId<StatDefinition> id, int value)
        {
            var stat = _statDefinitions.GetRequired(id);
            if (!stat.IsInRange(value))
                throw new ArgumentOutOfRangeException(
                    nameof(value), value, $"능력치 '{stat.Key}'의 범위 {stat.MinValue}~{stat.MaxValue}를 벗어났다.");
            _stats[id] = value;
        }
    }
}

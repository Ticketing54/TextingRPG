using System;
using System.Collections.Generic;

namespace TextRPG.Core.Definitions
{
    // 작가가 정의한 시나리오 전체. 생성할 때 내부 참조와 값 범위를 모두 검사하므로
    // 만들어진 객체는 항상 유효하며 이후 바뀌지 않는다.
    public sealed class ScenarioDefinition
    {
        public ScenarioIdentity Identity { get; }
        public ScenarioMetadata Metadata { get; }
        public IReadOnlyRegistry<StatDefinition> Stats { get; }
        public IReadOnlyRegistry<CharacterPresetDefinition> Presets { get; }
        public InitialStateDefinition InitialState { get; }

        public ScenarioDefinition(
            ScenarioIdentity identity, ScenarioMetadata metadata,
            IEnumerable<StatDefinition> stats, IEnumerable<CharacterPresetDefinition> presets,
            InitialStateDefinition initialState)
        {
            Identity = identity ?? throw new ArgumentNullException(nameof(identity));
            Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            InitialState = initialState ?? throw new ArgumentNullException(nameof(initialState));
            Stats = new Registry<StatDefinition>(stats);
            Presets = new Registry<CharacterPresetDefinition>(presets);

            if (Presets.GetAll().Count == 0)
                throw new ArgumentException("캐릭터 프리셋이 하나 이상 있어야 한다.", nameof(presets));

            ValidateStatValues(initialState.StatValues, "공통 초기 상태", nameof(initialState));
            foreach (var stat in Stats.GetAll())
            {
                if (!initialState.StatValues.ContainsKey(stat.Id))
                    throw new ArgumentException($"공통 초기 상태에 능력치 '{stat.Key}'의 값이 없다.", nameof(initialState));
            }
            foreach (var preset in Presets.GetAll())
                ValidateStatValues(preset.StatOverrides, $"프리셋 '{preset.Key}'", nameof(presets));
        }

        private void ValidateStatValues(
            IReadOnlyDictionary<EntityId<StatDefinition>, int> values, string owner, string paramName)
        {
            foreach (var pair in values)
            {
                if (!Stats.TryGet(pair.Key, out var stat))
                    throw new ArgumentException($"{owner}이(가) 정의되지 않은 능력치를 참조한다: {pair.Key}", paramName);
                if (!stat.IsInRange(pair.Value))
                    throw new ArgumentException(
                        $"{owner}의 능력치 '{stat.Key}' 값 {pair.Value}이(가) 범위 {stat.MinValue}~{stat.MaxValue}를 벗어났다.",
                        paramName);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using TextRPG.Core.Definitions;

namespace TextRPG.Core.State
{
    public static class GameStateFactory
    {
        // 공통 초기값에 프리셋 값을 덮어써 새 플레이를 만든다.
        // 값 범위와 참조는 ScenarioDefinition 생성 시 이미 검사됐다. 없는 프리셋이면 KeyNotFoundException을 던진다.
        public static GameState Create(ScenarioDefinition scenario, EntityId<CharacterPresetDefinition> presetId)
        {
            if (scenario == null) throw new ArgumentNullException(nameof(scenario));

            var preset = scenario.Presets.GetRequired(presetId);
            var stats = new Dictionary<EntityId<StatDefinition>, int>(scenario.InitialState.StatValues);
            foreach (var pair in preset.StatOverrides)
                stats[pair.Key] = pair.Value;

            return new GameState(PlaythroughId.New(), scenario, preset.Id, stats);
        }
    }
}

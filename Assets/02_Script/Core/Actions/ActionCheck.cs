using System;
using TextRPG.Core.Definitions;
using TextRPG.Core.State;

namespace TextRPG.Core.Actions
{
    // 판정에 들어갈 값. 능력치 값은 만드는 순간의 상태에서 직접 읽는다.
    public sealed class ActionCheck
    {
        // 초기 밸런스 값 (TRPG-001 검토에서 승인).
        public const int MinDifficulty = 5;
        public const int MaxDifficulty = 19;
        public const int DefaultDifficulty = 10;
        public const int MinModifier = -3;
        public const int MaxModifier = 3;

        public EntityId<StatDefinition> StatId { get; }
        public int StatValue { get; }

        // 난이도(DC). 성공 확률을 정한다.
        public int Difficulty { get; }

        // 상황 보정.
        public int Modifier { get; }

        // 실패했을 때 결과의 위험성. 성공 확률에는 영향을 주지 않는다.
        public RiskLevel RiskLevel { get; }

        public ActionCheck(
            GameState state, EntityId<StatDefinition> statId, RiskLevel riskLevel,
            int difficulty = DefaultDifficulty, int modifier = 0)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (difficulty < MinDifficulty || difficulty > MaxDifficulty)
                throw new ArgumentOutOfRangeException(
                    nameof(difficulty), difficulty, $"난이도는 {MinDifficulty}~{MaxDifficulty}여야 한다.");
            if (modifier < MinModifier || modifier > MaxModifier)
                throw new ArgumentOutOfRangeException(
                    nameof(modifier), modifier, $"상황 보정은 {MinModifier}~{MaxModifier}여야 한다.");

            StatId = statId;
            StatValue = state.Stats[statId];
            RiskLevel = riskLevel;
            Difficulty = difficulty;
            Modifier = modifier;
        }
    }
}

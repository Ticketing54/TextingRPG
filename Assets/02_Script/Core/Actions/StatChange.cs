using TextRPG.Core.Definitions;

namespace TextRPG.Core.Actions
{
    // 능력치를 이 값으로 바꿔 달라는 요청. 값이 올바른지는 적용할 때 GameState가 검사한다.
    public sealed class StatChangeRequest
    {
        public EntityId<StatDefinition> StatId { get; }
        public int NewValue { get; }

        public StatChangeRequest(EntityId<StatDefinition> statId, int newValue)
        {
            StatId = statId;
            NewValue = newValue;
        }
    }

    // 실제로 적용된 능력치 변경 내역.
    public sealed class StatChange
    {
        public EntityId<StatDefinition> StatId { get; }
        public int Before { get; }
        public int After { get; }

        internal StatChange(EntityId<StatDefinition> statId, int before, int after)
        {
            StatId = statId;
            Before = before;
            After = after;
        }
    }
}

namespace TextRPG.Core.Actions
{
    // 행동이 성공했는지에 대한 결론. 판정 실패도 정상적인 결론이며 시스템 오류가 아니다.
    public sealed class ActionResolution
    {
        public static readonly ActionResolution WithoutCheck = new ActionResolution(null);

        // 판정하지 않은 행동이면 null.
        public CheckOutcome? Outcome { get; }

        // 판정하지 않았거나 부분 성공 이상이면 true.
        public bool Succeeded => Outcome == null || Outcome >= CheckOutcome.PartialSuccess;

        private ActionResolution(CheckOutcome? outcome)
        {
            Outcome = outcome;
        }

        public static ActionResolution FromCheck(CheckOutcome outcome) => new ActionResolution(outcome);
    }
}

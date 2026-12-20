namespace TextRPG.Core.Actions
{
    // 판정 등급. 나쁜 결과부터 좋은 결과 순서다.
    public enum CheckOutcome
    {
        CriticalFailure,
        Failure,
        PartialSuccess,
        Success,
        CriticalSuccess
    }
}

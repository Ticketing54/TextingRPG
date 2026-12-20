namespace TextRPG.Core.Actions
{
    public enum ActionErrorCode
    {
        None,

        // 요청 형식과 주체. ActionValidator가 검사한다.
        MissingActionId,
        UnknownSource,
        MissingText,
        ActorMismatch,
        MissingKind,
        UnsupportedAction,

        // 행동마다 다른 조건. IActionRule이 검사한다.
        MissingParameter,
        InvalidParameter,
        MissingTarget,
        InvalidTarget,
        NotAllowedInState
    }
}

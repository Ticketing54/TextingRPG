namespace TextRPG.Core.Actions
{
    // 플레이어가 하려는 행동. 자유 입력과 선택지 모두 이 형태로 들어온다.
    // AI나 UI가 잘못 만든 요청도 담을 수 있으며, 올바른지는 ActionValidator가 판단한다.
    public sealed class ActionRequest
    {
        public ActionId Id { get; }
        public ActionSource Source { get; }

        // 행동 주체. 지금은 플레이어만 행동하므로 어느 플레이의 플레이어인지로 식별한다.
        public PlaythroughId Actor { get; }

        public ActionKind Kind { get; }

        // 플레이어가 쓴 문장이나 선택지 문구.
        public string RawText { get; }

        // 대상이 없는 행동이면 null.
        public ActionTarget Target { get; }

        // 추가 값이 필요 없는 행동이면 null.
        public IActionParameters Parameters { get; }

        public ActionRequest(
            ActionId id, ActionSource source, PlaythroughId actor, ActionKind kind, string rawText,
            ActionTarget target = null, IActionParameters parameters = null)
        {
            Id = id;
            Source = source;
            Actor = actor;
            Kind = kind;
            RawText = rawText;
            Target = target;
            Parameters = parameters;
        }
    }
}

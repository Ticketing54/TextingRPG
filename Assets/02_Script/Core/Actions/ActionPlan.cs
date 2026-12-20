using System;

namespace TextRPG.Core.Actions
{
    // 검증을 통과한 요청을 어떻게 처리할지 정한 계획.
    public sealed class ActionPlan
    {
        public ActionRequest Request { get; }

        // 게임 안에서 걸릴 예정 시간. 실제로 시간을 진행시키는 것은 후속 시스템이다.
        public TimeSpan TimeCost { get; }

        // 판정이 필요 없는 행동이면 null.
        public ActionCheck Check { get; }
        public bool RequiresCheck => Check != null;

        public ActionPlan(ActionRequest request, TimeSpan timeCost, ActionCheck check = null)
        {
            if (timeCost < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(timeCost), timeCost, "예정 시간은 0 이상이어야 한다.");

            Request = request ?? throw new ArgumentNullException(nameof(request));
            TimeCost = timeCost;
            Check = check;
        }
    }
}

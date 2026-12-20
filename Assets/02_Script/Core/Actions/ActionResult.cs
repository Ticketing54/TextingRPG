using System;
using System.Collections.Generic;

namespace TextRPG.Core.Actions
{
    public enum ActionStatus
    {
        // 끝까지 처리했다. 판정에 실패한 행동도 여기에 속하며 성패는 Resolution에 있다.
        Completed,

        // 정보가 부족해 처리하지 않았다.
        NeedsClarification,

        // 검증에서 거부했다.
        Rejected,

        // 처리 중 예외가 발생했다. 상태는 바뀌지 않았다.
        SystemError
    }

    public sealed class ActionResult
    {
        private static readonly IReadOnlyList<StatChange> NoChanges = Array.AsReadOnly(Array.Empty<StatChange>());
        private static readonly IReadOnlyList<IGameEvent> NoEvents = Array.AsReadOnly(Array.Empty<IGameEvent>());

        public ActionId ActionId { get; }
        public ActionStatus Status { get; }

        // 거부되거나 추가 확인이 필요한 이유. 그 밖에는 None.
        public ActionErrorCode ErrorCode { get; }
        public string ErrorDetail { get; }

        // SystemError일 때만 값이 있다.
        public Exception Exception { get; }

        // Completed일 때만 값이 있다.
        public ActionPlan Plan { get; }
        public ActionResolution Resolution { get; }

        public IReadOnlyList<StatChange> StateChanges { get; }
        public IReadOnlyList<IGameEvent> Events { get; }
        public bool EndsPlaythrough { get; }

        private ActionResult(
            ActionId actionId, ActionStatus status,
            ActionErrorCode errorCode = ActionErrorCode.None, string errorDetail = null, Exception exception = null,
            ActionPlan plan = null, ActionResolution resolution = null,
            IReadOnlyList<StatChange> stateChanges = null, IReadOnlyList<IGameEvent> events = null,
            bool endsPlaythrough = false)
        {
            ActionId = actionId;
            Status = status;
            ErrorCode = errorCode;
            ErrorDetail = errorDetail;
            Exception = exception;
            Plan = plan;
            Resolution = resolution;
            StateChanges = stateChanges ?? NoChanges;
            Events = events ?? NoEvents;
            EndsPlaythrough = endsPlaythrough;
        }

        internal static ActionResult NotValid(ActionId actionId, ActionValidation validation) =>
            new ActionResult(
                actionId,
                validation.Validity == ActionValidity.Clarify ? ActionStatus.NeedsClarification : ActionStatus.Rejected,
                validation.ErrorCode, validation.Detail);

        internal static ActionResult Failed(ActionId actionId, Exception exception) =>
            new ActionResult(actionId, ActionStatus.SystemError, errorDetail: exception.Message, exception: exception);

        internal static ActionResult Completed(
            ActionPlan plan, ActionResolution resolution, ActionExecution execution, StatChange change) =>
            new ActionResult(
                plan.Request.Id, ActionStatus.Completed, plan: plan, resolution: resolution,
                stateChanges: change == null ? NoChanges : Array.AsReadOnly(new[] { change }),
                events: execution.Events, endsPlaythrough: execution.EndsPlaythrough);
    }
}

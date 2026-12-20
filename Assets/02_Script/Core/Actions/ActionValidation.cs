using System;

namespace TextRPG.Core.Actions
{
    public enum ActionValidity
    {
        Valid,

        // 뜻은 알겠으나 정보가 부족하다. 플레이어에게 되물어야 한다.
        Clarify,

        Invalid
    }

    public sealed class ActionValidation
    {
        public static readonly ActionValidation Valid =
            new ActionValidation(ActionValidity.Valid, ActionErrorCode.None, null);

        public ActionValidity Validity { get; }
        public ActionErrorCode ErrorCode { get; }

        // 개발자용 설명. 플레이어에게 보여 줄 문장은 ErrorCode를 보고 바깥에서 만든다.
        public string Detail { get; }

        private ActionValidation(ActionValidity validity, ActionErrorCode errorCode, string detail)
        {
            Validity = validity;
            ErrorCode = errorCode;
            Detail = detail;
        }

        public static ActionValidation Clarify(ActionErrorCode errorCode, string detail) =>
            new ActionValidation(ActionValidity.Clarify, RequireError(errorCode), detail);

        public static ActionValidation Invalid(ActionErrorCode errorCode, string detail) =>
            new ActionValidation(ActionValidity.Invalid, RequireError(errorCode), detail);

        private static ActionErrorCode RequireError(ActionErrorCode errorCode) =>
            errorCode != ActionErrorCode.None
                ? errorCode
                : throw new ArgumentException("통과하지 못한 검증에는 오류 코드가 필요하다.", nameof(errorCode));
    }
}

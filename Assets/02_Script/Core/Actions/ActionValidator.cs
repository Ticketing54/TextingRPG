using System;
using System.Collections.Generic;
using TextRPG.Core.State;

namespace TextRPG.Core.Actions
{
    // 모든 행동에 공통인 검사를 먼저 하고, 통과하면 행동별 규칙에 나머지 검사를 맡긴다.
    public sealed class ActionValidator
    {
        private readonly Dictionary<ActionKind, IActionRule> _rules = new Dictionary<ActionKind, IActionRule>();

        public ActionValidator(IEnumerable<IActionRule> rules)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            foreach (var rule in rules)
            {
                if (rule == null || rule.Kind.IsEmpty)
                    throw new ArgumentException("null이거나 행동 종류가 빈 규칙이 있다.", nameof(rules));
                if (!_rules.TryAdd(rule.Kind, rule))
                    throw new ArgumentException($"같은 행동의 규칙이 중복됐다: {rule.Kind}", nameof(rules));
            }
        }

        // 통과하면 rule은 이 요청을 처리할 규칙이고, 통과하지 못하면 null이다.
        public ActionValidation Validate(ActionRequest request, GameState state, out IActionRule rule)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (state == null) throw new ArgumentNullException(nameof(state));

            rule = null;
            if (request.Id.IsEmpty)
                return ActionValidation.Invalid(ActionErrorCode.MissingActionId, "ActionId가 비어 있다.");
            if (!Enum.IsDefined(typeof(ActionSource), request.Source))
                return ActionValidation.Invalid(ActionErrorCode.UnknownSource, $"알 수 없는 입력 출처다: {request.Source}");
            if (string.IsNullOrWhiteSpace(request.RawText))
                return ActionValidation.Invalid(ActionErrorCode.MissingText, "원문이 비어 있다.");
            if (request.Actor != state.PlaythroughId)
                return ActionValidation.Invalid(
                    ActionErrorCode.ActorMismatch, $"이 플레이의 플레이어가 아니다: {request.Actor}");
            if (request.Kind.IsEmpty)
                return ActionValidation.Invalid(ActionErrorCode.MissingKind, "행동 종류가 비어 있다.");
            if (!_rules.TryGetValue(request.Kind, out var found))
                return ActionValidation.Invalid(
                    ActionErrorCode.UnsupportedAction, $"지원하지 않는 행동이다: {request.Kind}");

            var validation = found.Validate(request, state)
                ?? throw new InvalidOperationException($"규칙이 검증 결과를 주지 않았다: {request.Kind}");
            if (validation.Validity == ActionValidity.Valid)
                rule = found;
            return validation;
        }
    }
}

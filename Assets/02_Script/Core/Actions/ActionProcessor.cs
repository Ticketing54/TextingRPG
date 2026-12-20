using System;
using TextRPG.Core.State;

namespace TextRPG.Core.Actions
{
    // 모든 행동이 거치는 단일 처리 흐름: 검증 -> 계획 -> 판정(필요할 때만) -> 실행 -> 상태 적용.
    public sealed class ActionProcessor
    {
        private readonly ActionValidator _validator;
        private readonly IActionJudge _judge;
        private readonly IActionExecutor _executor;

        public ActionProcessor(ActionValidator validator, IActionJudge judge, IActionExecutor executor)
        {
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
            _judge = judge ?? throw new ArgumentNullException(nameof(judge));
            _executor = executor ?? throw new ArgumentNullException(nameof(executor));
        }

        public ActionResult Process(ActionRequest request, GameState state)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (state == null) throw new ArgumentNullException(nameof(state));

            // 규칙, 판정, 실행의 오류를 판정 실패와 섞이지 않게 SystemError로 돌려준다.
            // 상태를 바꾸는 Apply가 마지막 단계이고 변경도 한 건뿐이라, 예외가 나면 상태는 처음 그대로다.
            try
            {
                var validation = _validator.Validate(request, state, out var rule);
                if (validation.Validity != ActionValidity.Valid)
                    return ActionResult.NotValid(request.Id, validation);

                var plan = Require(rule.CreatePlan(request, state), "계획");
                if (!ReferenceEquals(plan.Request, request))
                    throw new InvalidOperationException("계획이 다른 요청을 가리킨다.");

                var resolution = ActionResolution.WithoutCheck;
                if (plan.RequiresCheck)
                {
                    resolution = Require(_judge.Judge(plan.Check), "판정 결과");
                    if (resolution.Outcome == null)
                        throw new InvalidOperationException("판정이 필요한 행동인데 판정 등급이 없다.");
                }

                var execution = Require(_executor.Execute(plan, resolution, state), "실행 결과");

                return ActionResult.Completed(plan, resolution, execution, Apply(execution.StatChange, state));
            }
            catch (Exception exception)
            {
                return ActionResult.Failed(request.Id, exception);
            }
        }

        private static StatChange Apply(StatChangeRequest change, GameState state)
        {
            if (change == null) return null;

            state.Stats.TryGetValue(change.StatId, out var before);
            state.SetStat(change.StatId, change.NewValue);
            return new StatChange(change.StatId, before, change.NewValue);
        }

        private static T Require<T>(T value, string name) where T : class =>
            value ?? throw new InvalidOperationException($"{name}이(가) null이다.");
    }
}

using TextRPG.Core.State;

namespace TextRPG.Core.Actions
{
    // 행동 종류 하나의 규칙. 두 메서드 모두 상태를 읽기만 해야 한다.
    public interface IActionRule
    {
        ActionKind Kind { get; }

        // 파라미터, 대상, 현재 상태를 검사한다. 요청 형식과 주체는 이미 검사된 뒤에 호출된다.
        ActionValidation Validate(ActionRequest request, GameState state);

        // 검증을 통과한 요청만 들어온다.
        ActionPlan CreatePlan(ActionRequest request, GameState state);
    }
}

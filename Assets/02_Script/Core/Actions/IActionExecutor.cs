using TextRPG.Core.State;

namespace TextRPG.Core.Actions
{
    // 행동의 결과를 정한다. 상태를 직접 바꾸지 않고 바꿀 내용을 ActionExecution으로 돌려준다.
    // 실제 효과와 사건은 TRPG-006/007에서 구현한다.
    public interface IActionExecutor
    {
        ActionExecution Execute(ActionPlan plan, ActionResolution resolution, GameState state);
    }
}

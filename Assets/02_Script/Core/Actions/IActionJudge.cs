namespace TextRPG.Core.Actions
{
    // 판정 담당. 실제 2d6 판정은 TRPG-005에서 구현한다.
    public interface IActionJudge
    {
        ActionResolution Judge(ActionCheck check);
    }
}

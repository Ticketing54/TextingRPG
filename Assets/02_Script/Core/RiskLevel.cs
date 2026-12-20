namespace TextRPG.Core
{
    // 행동이 실패했을 때 결과가 얼마나 위험한지를 나타낸다.
    // 성공 확률은 난이도(DC)가 정하며, 위험도는 주사위 확률을 직접 바꾸지 않는다.
    public enum RiskLevel
    {
        Safe,
        Dangerous,
        Reckless
    }
}

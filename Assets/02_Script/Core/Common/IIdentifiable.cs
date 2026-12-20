namespace TextRPG.Core
{
    // Registry에 담을 수 있는 정의. 자기 타입의 ID와 사람이 읽는 이름표를 가진다.
    public interface IIdentifiable<T>
    {
        EntityId<T> Id { get; }
        string Key { get; }
    }
}

using System.Collections.Generic;

namespace TextRPG.Core
{
    // ID로 정의를 찾는 읽기 전용 목록. 전역이 아니라 시나리오마다 따로 가진다.
    public interface IReadOnlyRegistry<T> where T : class, IIdentifiable<T>
    {
        bool Contains(EntityId<T> id);

        // 없으면 false를 반환하고 item은 null이다.
        bool TryGet(EntityId<T> id, out T item);

        // 없으면 KeyNotFoundException을 던진다.
        T GetRequired(EntityId<T> id);

        // 등록한 순서대로 반환한다.
        IReadOnlyList<T> GetAll();
    }
}

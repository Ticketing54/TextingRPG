using System;

namespace TextRPG.Core
{
    // 정의 데이터 한 건을 가리키는 ID. T가 다르면 다른 타입이므로 서로 대입하거나 비교할 수 없다.
    // default 값은 비어 있는 ID이며, 받는 쪽에서 IsEmpty로 거부한다.
    public readonly struct EntityId<T> : IEquatable<EntityId<T>>
    {
        public Guid Value { get; }
        public bool IsEmpty => Value == Guid.Empty;

        public EntityId(Guid value)
        {
            Value = Guard.NotEmpty(value, nameof(value));
        }

        public bool Equals(EntityId<T> other) => Value == other.Value;
        public override bool Equals(object obj) => obj is EntityId<T> other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public override string ToString() => $"{typeof(T).Name}:{Value}";

        public static bool operator ==(EntityId<T> left, EntityId<T> right) => left.Equals(right);
        public static bool operator !=(EntityId<T> left, EntityId<T> right) => !left.Equals(right);
    }
}

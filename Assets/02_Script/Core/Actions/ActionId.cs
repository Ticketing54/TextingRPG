using System;

namespace TextRPG.Core.Actions
{
    // 행동 요청 하나를 추적하는 ID. 같은 요청이 두 번 처리되는 것을 막아 주지는 않는다.
    public readonly struct ActionId : IEquatable<ActionId>
    {
        public Guid Value { get; }
        public bool IsEmpty => Value == Guid.Empty;

        public ActionId(Guid value)
        {
            Value = Guard.NotEmpty(value, nameof(value));
        }

        public static ActionId New() => new ActionId(Guid.NewGuid());

        public bool Equals(ActionId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is ActionId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public override string ToString() => $"ActionId:{Value}";

        public static bool operator ==(ActionId left, ActionId right) => left.Equals(right);
        public static bool operator !=(ActionId left, ActionId right) => !left.Equals(right);
    }
}

using System;

namespace TextRPG.Core
{
    // 시나리오를 가리키는 ID. 버전이 올라가도 바뀌지 않는다.
    public readonly struct ScenarioId : IEquatable<ScenarioId>
    {
        public Guid Value { get; }
        public bool IsEmpty => Value == Guid.Empty;

        public ScenarioId(Guid value)
        {
            Value = Guard.NotEmpty(value, nameof(value));
        }

        public bool Equals(ScenarioId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is ScenarioId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public override string ToString() => $"ScenarioId:{Value}";

        public static bool operator ==(ScenarioId left, ScenarioId right) => left.Equals(right);
        public static bool operator !=(ScenarioId left, ScenarioId right) => !left.Equals(right);
    }
}

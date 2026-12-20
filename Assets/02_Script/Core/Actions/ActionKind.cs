using System;

namespace TextRPG.Core.Actions
{
    // 행동 종류의 이름. 대소문자까지 그대로 비교한다(Ordinal).
    // enum이 아니므로 새 행동을 추가할 때 이 타입을 고치지 않고 규칙(IActionRule)만 등록하면 된다.
    public readonly struct ActionKind : IEquatable<ActionKind>
    {
        public string Key { get; }
        public bool IsEmpty => Key == null;

        public ActionKind(string key)
        {
            Key = Guard.NotBlank(key, nameof(key));
        }

        public bool Equals(ActionKind other) => string.Equals(Key, other.Key, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is ActionKind other && Equals(other);
        public override int GetHashCode() => Key == null ? 0 : StringComparer.Ordinal.GetHashCode(Key);
        public override string ToString() => $"ActionKind:{Key}";

        public static bool operator ==(ActionKind left, ActionKind right) => left.Equals(right);
        public static bool operator !=(ActionKind left, ActionKind right) => !left.Equals(right);
    }
}

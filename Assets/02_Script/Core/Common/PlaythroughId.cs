using System;

namespace TextRPG.Core
{
    // 플레이 한 판을 가리키는 ID. 새 게임을 시작할 때마다 새로 만든다.
    public readonly struct PlaythroughId : IEquatable<PlaythroughId>
    {
        public Guid Value { get; }
        public bool IsEmpty => Value == Guid.Empty;

        public PlaythroughId(Guid value)
        {
            Value = Guard.NotEmpty(value, nameof(value));
        }

        public static PlaythroughId New() => new PlaythroughId(Guid.NewGuid());

        public bool Equals(PlaythroughId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is PlaythroughId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public override string ToString() => $"PlaythroughId:{Value}";

        public static bool operator ==(PlaythroughId left, PlaythroughId right) => left.Equals(right);
        public static bool operator !=(PlaythroughId left, PlaythroughId right) => !left.Equals(right);
    }
}

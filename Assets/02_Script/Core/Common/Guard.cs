using System;

namespace TextRPG.Core
{
    internal static class Guard
    {
        public static Guid NotEmpty(Guid value, string name) =>
            value != Guid.Empty ? value : throw new ArgumentException("빈 GUID는 ID로 쓸 수 없다.", name);

        public static string NotBlank(string value, string name) =>
            !string.IsNullOrWhiteSpace(value) ? value : throw new ArgumentException("빈 문자열은 쓸 수 없다.", name);

        public static int Positive(int value, string name) =>
            value > 0 ? value : throw new ArgumentOutOfRangeException(name, value, "1 이상이어야 한다.");
    }
}

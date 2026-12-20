using System;

namespace TextRPG.Core.Definitions
{
    public sealed class StatDefinition : IIdentifiable<StatDefinition>
    {
        public const int DefaultMinValue = 0;
        public const int DefaultMaxValue = 5;

        public EntityId<StatDefinition> Id { get; }
        public string Key { get; }
        public string DisplayName { get; }
        public int MinValue { get; }
        public int MaxValue { get; }

        public StatDefinition(
            EntityId<StatDefinition> id, string key, string displayName,
            int minValue = DefaultMinValue, int maxValue = DefaultMaxValue)
        {
            Guard.NotEmpty(id.Value, nameof(id));
            if (minValue > maxValue)
                throw new ArgumentException($"최솟값 {minValue}이(가) 최댓값 {maxValue}보다 크다.", nameof(minValue));

            Id = id;
            Key = Guard.NotBlank(key, nameof(key));
            DisplayName = Guard.NotBlank(displayName, nameof(displayName));
            MinValue = minValue;
            MaxValue = maxValue;
        }

        public bool IsInRange(int value) => value >= MinValue && value <= MaxValue;
    }
}

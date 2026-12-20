using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace TextRPG.Core.Definitions
{
    public sealed class CharacterPresetDefinition : IIdentifiable<CharacterPresetDefinition>
    {
        public EntityId<CharacterPresetDefinition> Id { get; }
        public string Key { get; }
        public string DisplayName { get; }

        // 공통 초기값과 다른 능력치만 담는다. 여기에 없는 능력치는 공통 초기값을 쓴다.
        public IReadOnlyDictionary<EntityId<StatDefinition>, int> StatOverrides { get; }

        public CharacterPresetDefinition(
            EntityId<CharacterPresetDefinition> id, string key, string displayName,
            IReadOnlyDictionary<EntityId<StatDefinition>, int> statOverrides)
        {
            Guard.NotEmpty(id.Value, nameof(id));
            Id = id;
            Key = Guard.NotBlank(key, nameof(key));
            DisplayName = Guard.NotBlank(displayName, nameof(displayName));
            StatOverrides = new ReadOnlyDictionary<EntityId<StatDefinition>, int>(
                new Dictionary<EntityId<StatDefinition>, int>(statOverrides));
        }
    }
}

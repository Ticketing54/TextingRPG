using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace TextRPG.Core.Definitions
{
    // 모든 프리셋이 함께 쓰는 시작 상태. 시나리오의 모든 능력치에 값이 있어야 한다.
    public sealed class InitialStateDefinition
    {
        public IReadOnlyDictionary<EntityId<StatDefinition>, int> StatValues { get; }

        public InitialStateDefinition(IReadOnlyDictionary<EntityId<StatDefinition>, int> statValues)
        {
            StatValues = new ReadOnlyDictionary<EntityId<StatDefinition>, int>(
                new Dictionary<EntityId<StatDefinition>, int>(statValues));
        }
    }
}

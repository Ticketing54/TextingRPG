using System;

namespace TextRPG.Core.Actions
{
    // 행동의 대상. 어떤 종류의 정의든 가리킬 수 있지만, 꺼낼 때는 원래 종류의 ID로만 꺼낼 수 있다.
    public sealed class ActionTarget
    {
        private readonly Type _entityType;
        private readonly Guid _value;

        private ActionTarget(Type entityType, Guid value)
        {
            _entityType = entityType;
            _value = value;
        }

        public static ActionTarget Of<T>(EntityId<T> id) =>
            new ActionTarget(typeof(T), Guard.NotEmpty(id.Value, nameof(id)));

        public bool TryGet<T>(out EntityId<T> id)
        {
            var matches = _entityType == typeof(T);
            id = matches ? new EntityId<T>(_value) : default;
            return matches;
        }

        public override string ToString() => $"{_entityType.Name}:{_value}";
    }
}

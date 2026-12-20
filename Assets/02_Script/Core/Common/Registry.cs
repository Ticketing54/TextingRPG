using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace TextRPG.Core
{
    // 한 목록 안에서 ID와 Key는 각각 겹칠 수 없다. Key는 대소문자까지 그대로 비교한다(Ordinal).
    public sealed class Registry<T> : IReadOnlyRegistry<T> where T : class, IIdentifiable<T>
    {
        private readonly Dictionary<EntityId<T>, T> _byId = new Dictionary<EntityId<T>, T>();
        private readonly ReadOnlyCollection<T> _all;

        public Registry(IEnumerable<T> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));

            var all = new List<T>();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (item == null)
                    throw new ArgumentException($"{typeof(T).Name} 목록에 null이 있다.", nameof(items));
                if (item.Id.IsEmpty)
                    throw new ArgumentException($"{typeof(T).Name} 목록에 빈 ID가 있다.", nameof(items));
                if (!_byId.TryAdd(item.Id, item))
                    throw new ArgumentException($"ID가 중복됐다: {item.Id}", nameof(items));
                if (!keys.Add(item.Key))
                    throw new ArgumentException($"{typeof(T).Name} Key가 중복됐다: '{item.Key}'", nameof(items));
                all.Add(item);
            }
            _all = all.AsReadOnly();
        }

        public bool Contains(EntityId<T> id) => _byId.ContainsKey(id);

        public bool TryGet(EntityId<T> id, out T item) => _byId.TryGetValue(id, out item);

        public T GetRequired(EntityId<T> id) =>
            _byId.TryGetValue(id, out var item) ? item : throw new KeyNotFoundException($"등록되지 않은 ID다: {id}");

        public IReadOnlyList<T> GetAll() => _all;
    }
}

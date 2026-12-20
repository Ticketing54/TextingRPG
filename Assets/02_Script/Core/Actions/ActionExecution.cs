using System;
using System.Collections.Generic;

namespace TextRPG.Core.Actions
{
    // 실행 단계가 정한 결과. 아직 상태에 적용되지 않았다.
    // 여러 변경을 한꺼번에 적용하거나 되돌리는 기능이 없으므로 상태 변경은 한 건만 담는다.
    public sealed class ActionExecution
    {
        // 바꿀 것이 없으면 null.
        public StatChangeRequest StatChange { get; }
        public IReadOnlyList<IGameEvent> Events { get; }
        public bool EndsPlaythrough { get; }

        public ActionExecution(
            StatChangeRequest statChange = null, IEnumerable<IGameEvent> events = null, bool endsPlaythrough = false)
        {
            StatChange = statChange;
            Events = new List<IGameEvent>(events ?? Array.Empty<IGameEvent>()).AsReadOnly();
            EndsPlaythrough = endsPlaythrough;
        }
    }
}

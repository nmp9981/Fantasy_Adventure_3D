using System;
using System.Collections.Generic;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>퀘스트의 상태. Ready 는 목표를 채워 보고만 남은 상태.</summary>
    public enum QuestState { Locked, Available, Active, Ready, Done }

    /// <summary>저장 파일에 남기는 퀘스트 한 건.</summary>
    [Serializable]
    public class QuestSave
    {
        public string id;
        public bool done;
        public int[] counts;
    }

    /// <summary>받은 퀘스트와 잡은 마릿수를 기록한다.</summary>
    public class QuestLog
    {
        readonly PlayerStats _player;
        readonly Dictionary<string, QuestSave> _taken = new Dictionary<string, QuestSave>();
        public QuestDatabase Db { get; }

        public QuestLog(PlayerStats player, QuestDatabase db)
        {
            _player = player; Db = db;
        }

        public QuestState StateOf(QuestData q)
        {
            if (_taken.TryGetValue(q.id, out var taken))
            {
                if (taken.done) return QuestState.Done;
                for (int i = 0; i < q.goals.Count; i++)
                    if (taken.counts[i] < q.goals[i].count) return QuestState.Active;
                return QuestState.Ready;
            }
            bool before = string.IsNullOrEmpty(q.requires)
                || (_taken.TryGetValue(q.requires, out var first) && first.done);
            return before && _player.Level >= q.level ? QuestState.Available : QuestState.Locked;
        }

        /// <summary>
        /// 교관 머리 위에 띄울 아이콘(Resources/UI). 보상을 받을 수 있는 것, 새로 시작할 수 있는 것(제한 레벨 이상),
        /// 진행 중인 것 순서로 고른다. 없으면 null.
        /// </summary>
        public string Mark()
        {
            bool Any(QuestState state) => Db.quests.Exists(q => StateOf(q) == state);
            return Any(QuestState.Ready) ? "quest_mark_ready"
                 : Any(QuestState.Available) ? "quest_mark_new"
                 : Any(QuestState.Active) ? "quest_mark_doing" : null;
        }

        /// <summary>goal 번째 목표에서 지금까지 잡은 수.</summary>
        public int Count(QuestData q, int goal) =>
            !_taken.TryGetValue(q.id, out var taken) ? 0 : taken.done ? q.goals[goal].count : taken.counts[goal];

        public bool Accept(QuestData q)
        {
            if (!_player.Ready || _player.Dead || StateOf(q) != QuestState.Available) return false;
            _taken[q.id] = new QuestSave { id = q.id, counts = new int[q.goals.Count] };
            return true;
        }

        /// <summary>목표를 채운 퀘스트를 끝내고 경험치와 메소를 받는다.</summary>
        public bool Complete(QuestData q)
        {
            if (!_player.Ready || _player.Dead || StateOf(q) != QuestState.Ready) return false;
            _taken[q.id].done = true;
            _player.AddExp(q.exp);
            _player.AddMeso(q.meso);
            return true;
        }

        /// <summary>몬스터 하나를 쓰러뜨렸다. 진행 중인 퀘스트의 목표를 올린다.</summary>
        public void CountKill(string kind)
        {
            foreach (var q in Db.quests)
            {
                if (!_taken.TryGetValue(q.id, out var taken) || taken.done) continue;
                for (int i = 0; i < q.goals.Count; i++)
                    if (q.goals[i].kind == kind && taken.counts[i] < q.goals[i].count) taken.counts[i]++;
            }
        }

        public void Clear() => _taken.Clear();

        public QuestSave[] Save()
        {
            var list = new List<QuestSave>();
            foreach (var t in _taken.Values)
                list.Add(new QuestSave { id = t.id, done = t.done, counts = (int[])t.counts.Clone() });
            return list.ToArray();
        }

        // 지워진 퀘스트는 버리고, 목표 수가 바뀌었으면 맞춘다.
        public void Load(QuestSave[] saved)
        {
            _taken.Clear();
            foreach (var s in saved ?? new QuestSave[0])
            {
                var q = Db.Find(s.id);
                if (q == null) continue;
                var counts = new int[q.goals.Count];
                for (int i = 0; s.counts != null && i < counts.Length && i < s.counts.Length; i++)
                    counts[i] = Math.Max(0, Math.Min(s.counts[i], q.goals[i].count));
                _taken[q.id] = new QuestSave { id = q.id, done = s.done, counts = counts };
            }
        }
    }
}

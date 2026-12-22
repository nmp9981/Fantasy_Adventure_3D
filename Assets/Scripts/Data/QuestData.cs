using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>잡아야 하는 몬스터 한 종류와 마릿수.</summary>
    [Serializable]
    public class QuestGoal
    {
        public string kind;
        public int count;
    }

    /// <summary>퀘스트 하나. requires 는 먼저 끝내야 하는 퀘스트 id(없으면 빈칸).</summary>
    [Serializable]
    public class QuestData
    {
        public string id, name, requires = "";
        public int level = 1;
        public List<QuestGoal> goals = new List<QuestGoal>();
        public long exp;
        public int meso;
        /// <summary>맡길 때와 끝냈을 때 NPC 가 하는 말.</summary>
        public string offer, done;
    }

    [Serializable]
    public class MonsterName
    {
        public string kind, name;
    }

    /// <summary>Resources/Game/quests.json.</summary>
    [Serializable]
    public class QuestDatabase
    {
        public List<MonsterName> monsters = new List<MonsterName>();
        public List<QuestData> quests = new List<QuestData>();

        public static QuestDatabase Load()
        {
            var asset = Resources.Load<TextAsset>("Game/quests");
            if (asset == null) throw new InvalidOperationException("Resources/Game/quests.json 이 없습니다.");
            return JsonUtility.FromJson<QuestDatabase>(asset.text);
        }

        public QuestData Find(string id) => quests.Find(q => q.id == id);
        public string NameOf(string kind) => monsters.Find(m => m.kind == kind)?.name ?? kind;
    }
}

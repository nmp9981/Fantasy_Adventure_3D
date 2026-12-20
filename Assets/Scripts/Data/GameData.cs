using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Data
{
    [Serializable]
    public class StatBlock
    {
        public int hp, mp, str, dex, intel, luk;
    }

    [Serializable]
    public class JobData
    {
        public string id;
        public string name;
    }

    [Serializable]
    public class AttackData
    {
        public string mainStat;   // str, dex, intel, luk
        public bool ranged;
        public float range;
        public float cooldown;
        public float power;       // 주 능력치에 곱하는 배율
        public string fxColor = "#ffffff"; // 공격 이펙트 색
        public float hitHeight = 3f;       // 근접 판정의 전체 높이(m). 플레이어 위치를 중심으로 위아래 절반씩
    }

    [Serializable]
    public class ClassData
    {
        public string id;
        public string name;
        public AttackData attack;
        public StatBlock baseStats;
        public StatBlock perLevel;
        public List<JobData> jobs;

        public int MainStat(StatBlock s)
        {
            switch (attack.mainStat) { case "dex": return s.dex; case "intel": return s.intel; case "luk": return s.luk; default: return s.str; }
        }

        /// <summary>레벨 level(1부터)의 능력치. 기본치 + 레벨당 증가량 × (level-1).</summary>
        public StatBlock StatsAt(int level)
        {
            int n = Mathf.Max(0, level - 1);
            return new StatBlock
            {
                hp = baseStats.hp + perLevel.hp * n,
                mp = baseStats.mp + perLevel.mp * n,
                str = baseStats.str + perLevel.str * n,
                dex = baseStats.dex + perLevel.dex * n,
                intel = baseStats.intel + perLevel.intel * n,
                luk = baseStats.luk + perLevel.luk * n,
            };
        }
    }

    [Serializable]
    public class ClassDatabase
    {
        public int maxLevel = 100;
        public List<ClassData> classes;

        /// <summary>Resources/Game/classes.json 을 읽는다.</summary>
        public static ClassDatabase Load()
        {
            var asset = Resources.Load<TextAsset>("Game/classes");
            if (asset == null) throw new InvalidOperationException("Resources/Game/classes.json 이 없습니다.");
            return JsonUtility.FromJson<ClassDatabase>(asset.text);
        }

        public ClassData Find(string id) => classes.Find(c => c.id == id);
    }
}

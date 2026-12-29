using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>몬스터 하나가 떨어뜨리는 장비 한 가지.</summary>
    [Serializable]
    public class EquipChance
    {
        /// <summary>items.json 의 장비 id.</summary>
        public string id;
        /// <summary>도감에 적힌 드롭 확률(%).</summary>
        public float rate;
    }

    [Serializable]
    public class MonsterEquips
    {
        public string kind;
        public List<EquipChance> items = new List<EquipChance>();
    }

    /// <summary>Resources/Game/drops.json. 몬스터별 장비 드롭 표.</summary>
    [Serializable]
    public class DropTable
    {
        /// <summary>도감 확률에 곱하는 배수. 1 이면 도감 그대로다.</summary>
        public float rateScale = 1f;
        public List<MonsterEquips> monsters = new List<MonsterEquips>();

        static DropTable _values;
        static readonly List<EquipChance> None = new List<EquipChance>();

        public static DropTable Values
        {
            get
            {
                if (_values != null) return _values;
                var asset = Resources.Load<TextAsset>("Game/drops");
                return _values = asset != null ? JsonUtility.FromJson<DropTable>(asset.text) : new DropTable();
            }
        }

        /// <summary>kind 몬스터가 떨어뜨리는 장비. 없으면 빈 목록.</summary>
        public IReadOnlyList<EquipChance> Of(string kind) => monsters.Find(m => m.kind == kind)?.items ?? None;

        /// <summary>한 마리를 잡았을 때 drop 이 나올 확률(0~1).</summary>
        public float Chance(EquipChance drop) => Mathf.Clamp01(drop.rate * rateScale / 100f);
    }
}

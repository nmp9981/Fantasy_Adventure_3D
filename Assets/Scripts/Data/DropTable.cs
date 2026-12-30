using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>몬스터 하나가 떨어뜨리는 장비 또는 전리품 한 가지.</summary>
    [Serializable]
    public class EquipChance
    {
        /// <summary>items.json 의 장비 또는 전리품 id.</summary>
        public string id;
        /// <summary>도감에 적힌 드롭 확률(%).</summary>
        public float rate;
    }

    [Serializable]
    public class MonsterEquips
    {
        public string kind;
        public List<EquipChance> items = new List<EquipChance>();
        /// <summary>이 몬스터의 전리품(기타 아이템).</summary>
        public List<EquipChance> etc = new List<EquipChance>();
        /// <summary>광석·보석 원석. 줍으면 기타 아이템이 된다.</summary>
        public List<EquipChance> ores = new List<EquipChance>();
        /// <summary>이 몬스터가 떨어뜨리는 주문서.</summary>
        public List<EquipChance> scrolls = new List<EquipChance>();
    }

    /// <summary>Resources/Game/drops.json. 몬스터별 장비·전리품 드롭 표.</summary>
    [Serializable]
    public class DropTable
    {
        /// <summary>장비의 도감 확률에 곱하는 배수. 1 이면 도감 그대로다.</summary>
        public float rateScale = 1f;
        /// <summary>원석의 도감 확률에 곱하는 배수.</summary>
        public float oreRateScale = 1f;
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

        /// <summary>kind 몬스터의 전리품. 없으면 빈 목록.</summary>
        public IReadOnlyList<EquipChance> EtcOf(string kind) => monsters.Find(m => m.kind == kind)?.etc ?? None;

        /// <summary>전리품이 나올 확률(0~1). 도감 값을 그대로 쓴다.</summary>
        public float EtcChance(EquipChance drop) => Mathf.Clamp01(drop.rate / 100f);

        /// <summary>kind 몬스터가 떨어뜨리는 원석. 없으면 빈 목록.</summary>
        public IReadOnlyList<EquipChance> OresOf(string kind) => monsters.Find(m => m.kind == kind)?.ores ?? None;

        /// <summary>원석이 나올 확률(0~1).</summary>
        public float OreChance(EquipChance drop) => Mathf.Clamp01(drop.rate * oreRateScale / 100f);

        /// <summary>kind 몬스터가 떨어뜨리는 주문서. 없으면 빈 목록. 확률은 장비와 같이 Chance 로 구한다.</summary>
        public IReadOnlyList<EquipChance> ScrollsOf(string kind) => monsters.Find(m => m.kind == kind)?.scrolls ?? None;

        /// <summary>한 마리를 잡았을 때 장비 drop 이 나올 확률(0~1).</summary>
        public float Chance(EquipChance drop) => Mathf.Clamp01(drop.rate * rateScale / 100f);
    }
}

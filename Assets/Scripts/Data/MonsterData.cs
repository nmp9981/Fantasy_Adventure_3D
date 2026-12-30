using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>몬스터 한 종류의 능력치. Resources/Game/monsters.json 에서 읽는다.</summary>
    [Serializable]
    public class MonsterData
    {
        public string kind, name;
        public int level = 1, hp = 1, mp, exp;
        /// <summary>한 번의 피해가 이 값 이상이면 뒤로 밀려난다.</summary>
        public int knockback;
        /// <summary>물리·마법 공격력.</summary>
        public int attack, magicAttack;
        /// <summary>받는 피해에서 빼는 물리·마법 방어력.</summary>
        public int defense, magicDefense;
        /// <summary>캐릭터 대비 이동 속도(%). -65 면 캐릭터의 35%.</summary>
        public int speed;
        /// <summary>회피율(%). 플레이어 공격의 빗나감 확률에 더한다.</summary>
        public float evasion;
        /// <summary>언데드는 힐에 피해를 입는다.</summary>
        public bool undead;
        /// <summary>떨어뜨리는 메소의 가운데 값과 확률.</summary>
        public int meso;
        public float mesoChance = 1f;
        /// <summary>마법 공격을 하는가. 아니면 부딪칠 때만 피해를 준다.</summary>
        public bool castsMagic;
        /// <summary>캐릭터 키가 playerHeight 일 때의 키.</summary>
        public int height = 100;
    }

    /// <summary>몬스터 목록.</summary>
    [Serializable]
    public class MonsterDatabase
    {
        /// <summary>게임 안 캐릭터의 키(m).</summary>
        public const float PlayerWorldHeight = 2f;

        public int playerHeight = 173;
        /// <summary>메소가 가운데 값에서 위아래로 흔들리는 비율.</summary>
        public float mesoSpread = 0.2f;
        public List<MonsterData> monsters = new List<MonsterData>();

        static MonsterDatabase _cached;

        public static MonsterDatabase Load()
        {
            if (_cached != null) return _cached;
            var text = Resources.Load<TextAsset>("Game/monsters");
            _cached = text != null ? JsonUtility.FromJson<MonsterDatabase>(text.text) : new MonsterDatabase();
            return _cached;
        }

        public MonsterData Find(string kind) => monsters.Find(m => m.kind == kind);
        public string NameOf(string kind) => Find(kind)?.name ?? kind;

        /// <summary>게임 안에서의 키(m).</summary>
        public float WorldHeight(MonsterData m) => PlayerWorldHeight * m.height / playerHeight;
        /// <summary>캐릭터의 이동 속도가 playerSpeed 일 때의 몬스터 속도.</summary>
        public float WorldSpeed(MonsterData m, float playerSpeed) => playerSpeed * Mathf.Max(0, 100 + m.speed) / 100f;
        public int MesoMin(MonsterData m) => Mathf.RoundToInt(m.meso * (1f - mesoSpread));
        public int MesoMax(MonsterData m) => Mathf.RoundToInt(m.meso * (1f + mesoSpread));
    }
}

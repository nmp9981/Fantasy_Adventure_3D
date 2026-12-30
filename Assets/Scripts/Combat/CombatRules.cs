using System;
using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>명중·치명타 판정. 확률은 Resources/Game/combat.json 에서 읽는다.</summary>
    public static class CombatRules
    {
        /// <summary>무기 상수. min 과 max 가 다르면 모션(찌르기·베기)에 따라 하나를 쓴다. 창은 찌를 때 max 다.</summary>
        [Serializable]
        public class Weapon { public string kind; public float min, max; public bool stabUsesMax; }

        /// <summary>kind 무기의 상수.</summary>
        public static Weapon Constants(string kind) =>
            Array.Find(Values.weapons, w => w.kind == kind) ?? new Weapon { kind = kind, min = 1f, max = 1f };

        /// <summary>combat.json 의 값.</summary>
        [Serializable]
        public class Data
        {
            public float critChance = 0.2f;
            public float critMultiplier = 1.5f;
            public float enemyMissChance = 0.1f;
            /// <summary>투사체 판정의 가로 반지름(m). 세로는 이 값의 1.5배.</summary>
            public float projectileRadius = 1.5f;
            /// <summary>시야(정면)와 몬스터의 각도가 이 값(도) 이하면 투사체가 그 몬스터를 향해 날아간다.</summary>
            public float autoAimAngle = 30f;
            public float knockbackDistance = 0.5f;
            public float knockbackSeconds = 0.12f;
            public float hitStunSeconds = 0.3f;
            /// <summary>떨어진 메소를 줍는 가로 거리(m).</summary>
            public float mesoPickupRadius = 1.0f;
            /// <summary>줍지 않은 메소가 사라지기까지의 시간(초).</summary>
            public float mesoLifetime = 60f;
            /// <summary>물리방어력 1 이 줄여 주는 받는 피해. 줄인 뒤에도 피해는 1 이상이다.</summary>
            public float damagePerDefense = 0.08f;
            /// <summary>무기를 벗었을 때 주먹 공격의 사거리(m)와 위력 배율.</summary>
            public float unarmedRange = 1.6f;
            public float unarmedPower = 0.5f;
            /// <summary>단검의 근접 사거리(m). 단검을 든 도적은 던지지 않고 벤다.</summary>
            public float daggerRange = 2.2f;
            /// <summary>무기별 상수(주스탯에 곱한다). 목록에 없는 무기는 1.</summary>
            public Weapon[] weapons = new Weapon[0];
            /// <summary>2차 마스터리를 찍지 않은 숙련도.</summary>
            public float mastery = 0.1f;
            /// <summary>마법의 스킬 공격력 = 스킬 퍼데미지(1.0 = 100%) × 이 값.</summary>
            public float magicSkillBase = 22f;
            /// <summary>찌르기·베기가 갈리는 무기가 기본 공격에서 찌를 확률.</summary>
            public float stabChance = 0.5f;
            /// <summary>표창의 공격력.</summary>
            public int shurikenAttack = 15;
            /// <summary>럭키세븐 최소·최대 피해의 LUK 배율.</summary>
            public float luckyMin = 2.5f, luckyMax = 5f;
        }

        static Data _data;

        public static Data Values
        {
            get
            {
                if (_data == null)
                {
                    var asset = Resources.Load<TextAsset>("Game/combat");
                    _data = asset != null ? JsonUtility.FromJson<Data>(asset.text) : new Data();
                }
                return _data;
            }
        }

        /// <summary>0 이상 1 미만의 난수 공급원. 테스트에서 고정값으로 바꿔 끼운다.</summary>
        public static Func<float> Roll = DefaultRoll;

        public static float DefaultRoll() => Mathf.Min(UnityEngine.Random.value, 0.999999f);

        /// <summary>확률 chance 의 판정이 성공했는가.</summary>
        public static bool Chance(float chance) => Roll() < chance;
    }
}

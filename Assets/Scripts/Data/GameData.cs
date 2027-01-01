using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Fantasy.Data
{
    [Serializable]
    public class StatBlock
    {
        public int hp, mp, str, dex, intel, luk;
    }

    /// <summary>레벨업이나 전직 때 늘어나는 HP·MP 의 범위(양 끝 포함).</summary>
    [Serializable]
    public class Growth
    {
        public int hpMin, hpMax, mpMin, mpMax;
        /// <summary>참이면 MP 에 INT/10(소수점 버림)을 더한다.</summary>
        public bool intMp;
    }

    [Serializable]
    public class JobData
    {
        /// <summary>2차 전직하며 늘어나는 HP·MP.</summary>
        public Growth advance = new Growth();
        /// <summary>아대를 낀 이 직업의 크리티컬 퍼뎀(2.0 = 200%). 0 이면 기본값.</summary>
        public float critDamage;
        public string id;
        public string name;
        /// <summary>2차 전직으로 얻는 스킬. 1차 스킬 뒤 칸(C, V)에 붙는다.</summary>
        public List<SkillData> skills = new List<SkillData>();
        /// <summary>2차 전직의 패시브·버프 스킬.</summary>
        public List<SkillData> extras = new List<SkillData>();
    }

    [Serializable]
    public class WeaponData
    {
        public string kind;   // 시작 무기 모양. 착용 중인 모양은 ItemData.weaponKind 를 따른다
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
        /// <summary>몬스터와의 틈(m)이 이 값 이하면 던지지 않고 무기를 휘두른다. 0 이면 쓰지 않는다.</summary>
        public float closeRange;
        /// <summary>휘두르기 피해 = Max(1, 스탯 공격력 × closePower).</summary>
        public float closePower;
        public float hitHeight = 3f;       // 근접 판정의 전체 높이(m). 플레이어 위치를 중심으로 위아래 절반씩
    }

    [Serializable]
    public class SkillData
    {
        public string id;
        public string name;
        /// <summary>툴팁에 보일 설명.</summary>
        public string desc = "";
        public string key;          // 입력 키 이름(UnityEngine.InputSystem.Key), 예: "Z"
        public int unlockLevel;
        public int mpCost;
        public float cooldown;
        public string type;         // "burst"(주변 범위) | "shot"(전방 투사체) | "melee"(전방 근접)
        public float power;         // 기본 공격 피해에 곱하는 배율
        public float radius;        // burst 반경
        public float range;         // shot·melee 사거리
        /// <summary>melee 가 한 번에 치는 최대 마릿수. 가까운 적부터 친다.</summary>
        public int maxTargets = 1;
        /// <summary>MP 와 함께 쓰는 HP. 남은 HP 가 이 값 이하면 쓸 수 없다.</summary>
        public int hpCost;
        /// <summary>먼저 배워야 하는 스킬의 id 와 그 레벨. 비우면 선행 조건이 없다.</summary>
        public string requires = "";
        public int requiresLevel;
        /// <summary>buff 가 올리는 것: attack, guard, hp, defense, booster, speed. 크기는 power 다.</summary>
        public string buff = "";
        /// <summary>shot 이 맞았을 때의 추가 효과: poison, freeze, splash, leech.</summary>
        public string effect = "";
        /// <summary>buff·debuff·poison·freeze 가 이어지는 시간(초).</summary>
        public float seconds;

        /// <summary>최대 스킬 레벨. 0 이면 ClassDatabase.skillMaxLevel.</summary>
        public int maxLevel;
        /// <summary>이 무기를 들었을 때만 통한다(쉼표로 여럿). 비우면 상관없다.</summary>
        public string weapons = "";
        /// <summary>효과 설명. {열 이름} 자리에 레벨의 값을 넣는다.</summary>
        public string text = "";
        /// <summary>패시브·버프의 레벨별 값. 비어 있으면 power 를 쓰는 예전 방식의 스킬이다.</summary>
        public List<SkillColumn> table = new List<SkillColumn>();

        public bool HasTable => table != null && table.Count > 0;
        public bool Passive => type == "passive";

        public bool Allows(string weaponKind) =>
            string.IsNullOrEmpty(weapons) || Array.IndexOf(weapons.Split(','), weaponKind) >= 0;

        /// <summary>level 에서의 key 값. 배우지 않았거나 없는 열이면 0.</summary>
        public float Value(string key, int level)
        {
            if (level < 1 || table == null) return 0f;
            foreach (var c in table)
                if (c.k == key) return c.v[Mathf.Min(level, c.v.Length) - 1];
            return 0f;
        }

        /// <summary>level 의 효과를 사람이 읽는 말로.</summary>
        public string Describe(int level)
        {
            string result = text;
            foreach (var c in table) result = result.Replace("{" + c.k + "}", Value(c.k, level).ToString("0.#"));
            return result;
        }

        /// <summary>power 가 뜻하는 것을 사람이 읽는 말로. withTime 이면 지속 시간도 붙인다.</summary>
        public string Effect(float power, bool withTime = true)
        {
            string value = $"{power * 100f:0}";
            string time = withTime && seconds > 0f ? $", {seconds:0}초" : "";
            if (type == "heal") return $"회복·언데드 피해 {value}%";
            if (type == "debuff") return $"적 공격력 -{value}%{time}";
            if (type != "buff") return directPower > 0f ? $"대상 {directPower * 100f:0}%, 주변 {value}%" : $"데미지 {value}%";
            switch (buff)
            {
                case "attack": return $"공격력 +{value}%{time}";
                case "guard": return $"받는 피해 -{value}%{time}";
                case "hp": return $"최대 HP·MP +{value}%{time}";
                case "defense": return $"방어력 +{value}{time}";
                case "booster": return $"공격 간격 -{value}%{time}";
                default: return $"이동 속도 +{value}%{time}";
            }
        }
        public bool pierce;         // shot 이 적을 관통하는가
        /// <summary>shot 은 한 번에 던지는 수, melee 는 한 마리를 치는 횟수. 한 번마다 따로 피해를 준다.</summary>
        public int shots = 1;
        /// <summary>"shuriken" 이면 표창, "arrow" 면 화살 모양, "claw" 면 맞은 자리에 할퀸 자국, "stab"(melee) 이면 두 번 찌르는 동작, 비우면 빛 구슬.</summary>
        public string shape = "";
        /// <summary>이 무기를 들어야만 쓸 수 있다(예: claw). 비우면 아무 무기나.</summary>
        public string needWeapon = "";
        /// <summary>"lucky" 면 럭키세븐 피해 식을 쓰고 power 를 퍼데미지로 본다. 비우면 기본 공격 피해 × power.</summary>
        public string formula = "";
        /// <summary>맞은 대상에게만 쓰는 퍼뎀(애로우 봄 50%). 0 이면 power 를 그대로 쓴다.</summary>
        public float directPower;
        /// <summary>크리티컬 퍼뎀을 더하지 않고 곱한다.</summary>
        public bool critMultiplies;
        public string fxColor = "#ffffff";
        /// <summary>SkillFx 의 이펙트 이름: fire, poison, ice, holy, bomb, iron, drain. 비우면 기본 이펙트.</summary>
        public string fx = "";
    }

    [Serializable]
    public class SkillColumn
    {
        public string k;
        public float[] v = new float[0];
    }

    [Serializable]
    public class ClassData
    {
        public string id;
        public string name;
        public WeaponData weapon;
        /// <summary>이 직업으로 1차 전직하는 레벨. 0 이면 ClassDatabase.firstJobLevel.</summary>
        public int firstJobLevel;
        /// <summary>자동배분이 포인트를 넣는 순서("STR", "DEX", "INT", "LUK"). 끝까지 가면 처음부터 반복한다.</summary>
        public List<string> autoAp;
        public AttackData attack;
        public List<SkillData> skills = new List<SkillData>();
        /// <summary>1차 전직의 패시브·버프 스킬.</summary>
        public List<SkillData> extras = new List<SkillData>();
        public StatBlock baseStats;
        /// <summary>이 직업으로 레벨이 1 오를 때 늘어나는 HP·MP.</summary>
        public Growth levelUp = new Growth();
        /// <summary>이 직업으로 1차 전직하며 늘어나는 HP·MP.</summary>
        public Growth advance = new Growth();
        public List<JobData> jobs;

        public int MainStat(StatBlock s)
        {
            switch (attack.mainStat) { case "dex": return s.dex; case "intel": return s.intel; case "luk": return s.luk; default: return s.str; }
        }

        /// <summary>시작 능력치의 사본. 레벨과 전직으로 늘어난 HP·MP 는 캐릭터가 따로 갖는다.</summary>
        public StatBlock Base() => new StatBlock
        {
            hp = baseStats.hp, mp = baseStats.mp,
            str = baseStats.str, dex = baseStats.dex, intel = baseStats.intel, luk = baseStats.luk,
        };
    }

    [Serializable]
    public class ClassDatabase
    {
        public int maxLevel = 100;
        /// <summary>캐릭터를 만들면 갖는 직업과 시작하는 맵.</summary>
        public string startClass = "beginner", startMap = "lith";
        /// <summary>새로 만든 캐릭터의 레벨. 그 레벨까지의 능력치 포인트를 갖고 시작한다.</summary>
        public int startLevel = 8;
        /// <summary>1차·2차 전직을 할 수 있는 레벨.</summary>
        public int firstJobLevel = 10, secondJobLevel = 30;
        /// <summary>c 직업으로 1차 전직할 수 있는 레벨.</summary>
        public int FirstJobLevel(ClassData c) => c.firstJobLevel > 0 ? c.firstJobLevel : firstJobLevel;
        /// <summary>어느 직업으로든 1차 전직을 할 수 있게 되는 가장 낮은 레벨.</summary>
        public int LowestFirstJobLevel => classes.FindAll(c => c.id != startClass).ConvertAll(FirstJobLevel).Min();
        /// <summary>레벨이 1 오를 때마다 받는 능력치 포인트.</summary>
        public int apPerLevel = 5;
        /// <summary>레벨이 1 오를 때마다 받는 스킬 포인트.</summary>
        public int skillPointsPerLevel = 3;
        /// <summary>스킬 레벨의 상한. 모든 스킬은 1 에서 시작한다.</summary>
        public int skillMaxLevel = 20;
        /// <summary>스킬 레벨이 1 오를 때마다 늘어나는 위력 비율(0.05 = 5%).</summary>
        public float skillPowerPerLevel = 0.05f;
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

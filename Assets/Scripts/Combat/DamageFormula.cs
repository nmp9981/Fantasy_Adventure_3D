using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>
    /// 공격 한 번이 낼 수 있는 피해 범위. 몬스터의 방어력은 맞을 때 계산한다.
    /// 물리: 스탯 공격력(min~max)에서 방어력을 뺀 뒤 percent(스킬 퍼데미지)를 곱한다.
    /// 마법: min~max 는 스킬 공격력까지 곱한 값이고, 거기서 마법 방어력을 뺀다.
    /// </summary>
    public struct Blow
    {
        public float min, max, percent;
        public bool magic;
        /// <summary>스킬 퍼뎀(1.0 = 100%). 크리티컬 퍼뎀을 더할 때의 바탕이다.</summary>
        public float skill;
        /// <summary>true 면 크리티컬 퍼뎀을 더하지 않고 곱한다(애로우 봄).</summary>
        public bool critMultiplies;

        public Blow(float min, float max, float percent = 1f, bool magic = false, float skill = 0f)
        {
            this.min = min; this.max = max; this.percent = percent; this.magic = magic;
            this.skill = skill > 0f ? skill : percent;
            critMultiplies = false;
        }

        /// <summary>정해진 크기의 물리 공격.</summary>
        public static implicit operator Blow(int damage) => new Blow(damage, damage);
    }

    /// <summary>명중·방어·스탯 공격력·마법 데미지 식. 모두 입력만으로 정해진다.</summary>
    public static class DamageFormula
    {
        /// <summary>스탯 공격력 최대: (주스탯 × 무기 상수 + 부스탯) × 공격력 / 100.</summary>
        public static float StatMax(float main, float constant, float sub, float attack) => (main * constant + sub) * attack / 100f;

        /// <summary>스탯 공격력 최소: (주스탯 × 무기 상수 × 0.9 × 숙련도 + 부스탯) × 공격력 / 100.</summary>
        public static float StatMin(float main, float constant, float mastery, float sub, float attack) =>
            (main * constant * 0.9f * mastery + sub) * attack / 100f;

        /// <summary>마법 데미지 최대: {(마력²/1000 + 마력) / 30 + INT/200} × 스킬 공격력.</summary>
        public static float MagicMax(float magic, float intel, float skillAttack) =>
            ((magic * magic / 1000f + magic) / 30f + intel / 200f) * skillAttack;

        /// <summary>마법 데미지 최소: {(마력²/1000 + 마력 × 0.9 × 숙련도) / 30 + INT/200} × 스킬 공격력.</summary>
        public static float MagicMin(float magic, float intel, float mastery, float skillAttack) =>
            ((magic * magic / 1000f + magic * 0.9f * mastery) / 30f + intel / 200f) * skillAttack;

        /// <summary>
        /// 크리티컬이 터졌을 때 피해에 곱하는 값. 퍼뎀은 "스킬 + 크리티컬 - 100" 으로 더한다
        /// (럭키세븐 150% + 크리티컬 200% → 250%). critDamage 2.0 = 200%.
        /// </summary>
        public static float CritFactor(Blow blow, float critDamage) =>
            blow.critMultiplies || blow.skill <= 0f ? critDamage : (blow.skill + critDamage - 1f) / blow.skill;

        /// <summary>힐의 타겟 계수: 1.5 + 5 / (자신을 포함한 대상 수).</summary>
        public static float HealTargetFactor(int targets) => 1.5f + 5f / Mathf.Max(1, targets);

        /// <summary>힐 최대: (INT × 1.2 + LUK) × 마력 / 1000 × 타겟 계수 × 스킬 퍼뎀.</summary>
        public static float HealMax(float intel, float luk, float magic, int targets, float percent) =>
            (intel * 1.2f + luk) * magic / 1000f * HealTargetFactor(targets) * percent;

        /// <summary>힐 최소: (INT × 0.3 + LUK) × 마력 / 1000 × 타겟 계수 × 스킬 퍼뎀.</summary>
        public static float HealMin(float intel, float luk, float magic, int targets, float percent) =>
            (intel * 0.3f + luk) * magic / 1000f * HealTargetFactor(targets) * percent;

        /// <summary>D: 몬스터 레벨 - 캐릭터 레벨. 캐릭터가 더 높으면 0.</summary>
        public static int LevelGap(int monsterLevel, int playerLevel) => Mathf.Max(0, monsterLevel - playerLevel);

        /// <summary>필요 명중률: (55 + 2D) × 몬스터 회피율 / 15.</summary>
        public static float RequiredAccuracy(int gap, float evasion) => (55 + 2 * gap) * evasion / 15f;

        /// <summary>맞힐 확률. 필요 명중률을 채우면 1, 모자라면 채운 만큼(비례)이다.</summary>
        public static float HitChance(float accuracy, float required) => required <= 0f ? 1f : Mathf.Clamp01(accuracy / required);

        /// <summary>방어를 적용한 피해(치명타 전, 1 미만일 수 있다). roll 0 이 최소, 1 이 최대다.</summary>
        public static float Damage(Blow blow, int gap, int defense, int magicDefense, float roll)
        {
            float low, high;
            if (blow.magic)
            {
                float guard = magicDefense * (1f + 0.01f * gap);
                low = blow.min - guard * 0.6f; high = blow.max - guard * 0.5f;
            }
            else
            {
                float scale = Mathf.Max(0f, 1f - 0.01f * gap);
                low = blow.min * scale - defense * 0.6f; high = blow.max * scale - defense * 0.5f;
            }
            return Mathf.Max(0f, Mathf.Lerp(low, high, roll)) * blow.percent;
        }
    }
}

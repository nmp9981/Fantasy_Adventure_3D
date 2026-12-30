using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Player;

namespace Fantasy.Tests
{
    public class DamageFormulaTests
    {
        GameObject _go;
        PlayerStats _s;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("FormulaPlayer");
            _go.AddComponent<CharacterController>();
            _go.AddComponent<HumanoidModel>();
            _s = _go.AddComponent<PlayerStats>();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            CombatRules.Roll = CombatRules.DefaultRoll;
            foreach (var text in Object.FindObjectsByType<DamageText>(FindObjectsSortMode.None)) Object.DestroyImmediate(text.gameObject);
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Object.DestroyImmediate(e.gameObject);
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void StatAttack_UsesMainAndSubStat_AndMastery()
        {
            _s.StartNew("warrior");                       // STR 9, DEX 8, 카알 대검(한손검, 상수 4) 공격력 27
            _s.StatAttack(out float min, out float max);
            Assert.AreEqual((9 * 4f + 8) * 27 / 100f, max, 0.001f);
            Assert.AreEqual((9 * 4f * 0.9f * 0.1f + 8) * 27 / 100f, min, 0.001f);
        }

        [Test]
        public void WeaponConstants_FollowTheTable()
        {
            Assert.AreEqual(4.6f, CombatRules.Constants("sword").max, 0.001f);
            Assert.AreEqual(3.4f, CombatRules.Constants("bow").min, 0.001f);
            var axe = CombatRules.Constants("axe2h");
            Assert.AreEqual((3.4f, 4.8f, false), (axe.min, axe.max, axe.stabUsesMax));
            var spear = CombatRules.Constants("spear");
            Assert.AreEqual((3f, 5f, true), (spear.min, spear.max, spear.stabUsesMax));
            foreach (var item in Fantasy.Data.ItemDatabase.Load().items)
                if (item.slot == "WEAPON" && item.weaponKind != "wand" && item.weaponKind != "staff")
                    Assert.Greater(CombatRules.Constants(item.weaponKind).max, 1f, item.weaponKind + " 의 상수가 없다");
        }

        [Test]
        public void AccuracyAndEvasion_DependOnTheClass()
        {
            _s.StartNew("warrior");                       // DEX 8, LUK 4
            Assert.AreEqual(8 * 0.8f + 4 * 0.5f, _s.Accuracy, 0.001f);
            Assert.AreEqual(8 * 0.25f + 4 * 0.5f, _s.Evasion, 0.001f);
            _s.StartNew("archer");                        // DEX 9, LUK 4
            Assert.AreEqual(9 * 0.6f + 4 * 0.3f, _s.Accuracy, 0.001f);
        }

        [Test]
        public void RequiredAccuracy_GrowsWithTheLevelGap()
        {
            Assert.AreEqual(0, DamageFormula.LevelGap(5, 10));
            Assert.AreEqual((55 + 2 * 10) * 15 / 15f, DamageFormula.RequiredAccuracy(10, 15), 0.001f);
            Assert.AreEqual(1f, DamageFormula.HitChance(0f, 0f));
            Assert.AreEqual(0.5f, DamageFormula.HitChance(20f, 40f), 0.001f);
        }

        [Test]
        public void Magic_MatchesTheGivenExample()
        {
            Assert.AreEqual(2700f, DamageFormula.MagicMax(500, 400, 100), 0.01f);
            Assert.AreEqual(((250f + 500 * 0.9f * 0.1f) / 30f + 2f) * 100f, DamageFormula.MagicMin(500, 400, 0.1f, 100), 0.01f);
        }

        [Test]
        public void Defense_PhysicalBeforeSkillPercent_MagicAfter()
        {
            // 물리: (100 × 0.9 - 20 × 0.5) × 2, (50 × 0.9 - 20 × 0.6) × 2
            var physical = new Blow(50, 100, 2f);
            Assert.AreEqual((100 * 0.9f - 10) * 2, DamageFormula.Damage(physical, 10, 20, 99, 1f), 0.01f);
            Assert.AreEqual((50 * 0.9f - 12) * 2, DamageFormula.Damage(physical, 10, 20, 99, 0f), 0.01f);
            // 마법: 스킬 데미지 - MDEF × 0.5(0.6) × (1 + 0.01D)
            var magic = new Blow(100, 200, 1f, true);
            Assert.AreEqual(200 - 20 * 0.5f * 1.1f, DamageFormula.Damage(magic, 10, 99, 20, 1f), 0.01f);
            Assert.AreEqual(100 - 20 * 0.6f * 1.1f, DamageFormula.Damage(magic, 10, 99, 20, 0f), 0.01f);
        }

        [Test]
        public void Heal_UsesIntLukMagic_AndTargetFactor()
        {
            float[] factor = { 6.5f, 4f, 3.1667f, 2.75f, 2.5f, 2.3333f };
            for (int n = 1; n <= 6; n++) Assert.AreEqual(factor[n - 1], DamageFormula.HealTargetFactor(n), 0.001f);
            Assert.AreEqual((100 * 1.2f + 20) * 200 / 1000f * 6.5f * 3f, DamageFormula.HealMax(100, 20, 200, 1, 3f), 0.01f);
            Assert.AreEqual((100 * 0.3f + 20) * 200 / 1000f * 4f * 3f, DamageFormula.HealMin(100, 20, 200, 2, 3f), 0.01f);
        }

        [Test]
        public void Crit_AddsToSkillPercent_ButArrowBombMultiplies()
        {
            // 럭키세븐 150% + 크리티컬 200% - 100 = 250%
            var lucky = new Blow(100, 100, 1.5f);
            Assert.AreEqual(250f, 150f * DamageFormula.CritFactor(lucky, 2f), 0.01f);
            Assert.AreEqual(1.5f, DamageFormula.CritFactor(100, 1.5f), 0.001f, "기본 공격은 그대로 150%");
            var bomb = new Blow(100, 100, 0.5f) { critMultiplies = true };
            Assert.AreEqual(1.5f, DamageFormula.CritFactor(bomb, 1.5f), 0.001f);
        }

        [UnityTest]
        public IEnumerator Hit_AppliesLevelGapDefenseAndAccuracy()
        {
            _s.StartNew("warrior");
            var go = new GameObject("Dummy");
            var e = go.AddComponent<Enemy>(); e.speed = 0; e.touchDamage = 0; e.maxHp = 1000;
            e.level = 11; e.defense = 20;                  // D = 10
            yield return null;
            CombatRules.Roll = () => 0.99f;                // 치명타 없음, 거의 최대
            e.Hit(100, _s);
            Assert.AreEqual(1000 - Mathf.RoundToInt(Mathf.Lerp(90 - 12, 90 - 10, 0.99f)), e.Hp);
            int hp = e.Hp;
            e.evasion = 100f;                              // 필요 명중률이 훨씬 커서 빗나간다
            CombatRules.Roll = () => 0.5f;
            e.Hit(100, _s);
            Assert.AreEqual(hp, e.Hp);
        }
    }
}

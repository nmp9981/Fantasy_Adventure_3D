using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Data;
using Fantasy.Player;
using Fantasy.UI;

namespace Fantasy.Tests
{
    public class PassiveSkillTests
    {
        GameObject _go;
        PlayerStats _s;
        PlayerSkills _skills;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("Player");
            _go.AddComponent<CharacterController>();
            _s = _go.AddComponent<PlayerStats>();
            _skills = _go.AddComponent<PlayerSkills>();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            CombatRules.Roll = CombatRules.DefaultRoll;
            Object.DestroyImmediate(_go);
        }

        void Become(string cls, string job, int level = 70)
        {
            _s.StartNew(cls, "시험");
            _s.Level = level;
            if (job != null) typeof(PlayerStats).GetProperty("Job").SetValue(_s, _s.Class.jobs.Find(j => j.id == job));
            typeof(PlayerStats).GetMethod("RefreshSkills", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(_s, null);
            typeof(PlayerStats).GetMethod("Recalc", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(_s, new object[] { true });
        }

        int Slot(string id) => _s.Skills.FindIndex(k => k.id == id);

        void Raise(string id, int times)
        {
            for (int n = 0; n < times; n++) Assert.IsTrue(_s.RaiseSkill(Slot(id)), $"{id} {n + 1}레벨");
        }

        [Test]
        public void EveryJob_HasPassiveAndBuffSkills_WithIconsAndFullTables()
        {
            var db = ClassDatabase.Load();
            foreach (var c in db.classes)
            {
                if (c.id == db.startClass) continue;
                var all = new System.Collections.Generic.List<SkillData>(c.extras);
                foreach (var j in c.jobs) { Assert.IsNotEmpty(j.extras, j.id); all.AddRange(j.extras); }
                foreach (var k in all)
                {
                    Assert.IsTrue(k.type == "passive" || k.type == "buff", k.id);
                    Assert.IsNotNull(SkillWindow.Icon(k.id), k.id);
                    foreach (var col in k.table) Assert.AreEqual(k.maxLevel, col.v.Length, k.id + "." + col.k);
                    StringAssert.DoesNotContain("{", k.Describe(k.maxLevel), k.id);
                }
            }
        }

        [Test]
        public void Prerequisites_AndMaxLevels_AreApplied_AndLevelsSurviveSave()
        {
            Become("warrior", "fighter");
            Assert.IsFalse(_s.CanRaiseSkill(Slot("max_hp_up")), "HP 회복력 향상 5가 먼저다");
            Raise("hp_recovery", 5);
            Raise("max_hp_up", 10);
            Assert.IsFalse(_s.CanRaiseSkill(Slot("max_hp_up")), "최대 10레벨");
            Raise("sword_mastery", 3);

            var save = _s.ToSave();
            _s.StartNew("mage", "다른");
            _s.ApplySave(save);
            Assert.AreEqual((5, 10, 3), (_s.SkillLevel(Slot("hp_recovery")), _s.SkillLevel(Slot("max_hp_up")), _s.SkillLevel(Slot("sword_mastery"))));
        }

        [Test]
        public void OldSave_WithoutSkillIds_KeepsAttackSkillLevels()
        {
            Become("warrior", "fighter");
            var save = _s.ToSave();
            save.skillIds = new string[0];
            save.skillUps = new[] { 4, 2, 3, 1 };
            _s.ApplySave(save);
            Assert.AreEqual((4, 2, 3, 1), (_s.SkillLevel(0), _s.SkillLevel(1), _s.SkillLevel(2), _s.SkillLevel(3)));
            Assert.AreEqual("rage", _s.Skills[2].id);
        }

        [Test]
        public void Passives_ChangeStats_OnlyWithTheRightWeapon()
        {
            Become("warrior", "fighter");
            float acc = _s.Accuracy;
            Raise("sword_mastery", 20);
            Assert.AreEqual(60f, _s.PassiveValue("mastery"));
            Assert.AreEqual(acc + 20f, _s.Accuracy, 0.01f);
            Raise("axe_mastery", 20);
            Assert.AreEqual(60f, _s.PassiveValue("mastery"), "도끼를 들지 않았다");

            Become("archer", "hunter");
            Raise("critical_shot", 20);
            Assert.AreEqual(CombatRules.Values.critChance + 0.4f, _s.CritChance, 0.001f);
            Assert.AreEqual(2f, _s.CritDamage, 0.001f);
        }

        [Test]
        public void LevelUp_AddsTheExtraHp_AfterLearning()
        {
            CombatRules.Roll = () => 0f;
            Become("warrior", "fighter", 40);
            Raise("hp_recovery", 5);
            Raise("max_hp_up", 10);
            int before = _s.MaxHp;
            _s.AddExp(_s.Exp.NeedFor(40) - _s.CurExp);
            Assert.AreEqual(41, _s.Level);
            Assert.AreEqual(before + 24 + 40, _s.MaxHp);
        }

        [Test]
        public void MagicGuard_TakesDamageFromMp_AndBuffsSpendTheTableCost()
        {
            Become("mage", "cleric");
            Raise("magic_guard", 20);
            _s.Hp = _s.MaxHp; _s.Mp = _s.MaxMp;
            int mp = _s.Mp;
            Assert.IsTrue(_skills.TryCast(Slot("magic_guard")));
            Assert.AreEqual(mp - 12, _s.Mp);
            int hp = _s.Hp; mp = _s.Mp;
            _s.TakeDamage(1000);
            int toHp = hp - _s.Hp, toMp = mp - _s.Mp;
            Assert.AreEqual(0.8f, toMp / (float)(toHp + toMp), 0.02f);
        }

        [Test]
        public void DarkSight_HidesUntilCastAgain()
        {
            Become("thief", "assassin");
            Raise("dark_sight", 20);
            _s.Hp = _s.MaxHp; _s.Mp = _s.MaxMp;
            Assert.IsTrue(_skills.TryCast(Slot("dark_sight")));
            Assert.IsTrue(_s.Hidden);
            int hp = _s.Hp;
            _s.ReceiveAttack(100);
            Assert.AreEqual(hp, _s.Hp);
            Assert.IsFalse(_skills.TryCast(0), "숨은 동안에는 공격하지 못한다");
        }

        [Test]
        public void Booster_NeedsItsWeapon_AndPaysHpAndMp()
        {
            Become("warrior", "fighter");
            Raise("sword_mastery", 5);
            Raise("sword_booster", 1);
            Raise("axe_mastery", 5);
            Raise("axe_booster", 1);
            _s.Hp = _s.MaxHp; _s.Mp = _s.MaxMp;
            int hp = _s.Hp, mp = _s.Mp;
            Assert.IsFalse(_skills.TryCast(Slot("axe_booster")));
            Assert.IsTrue(_skills.TryCast(Slot("sword_booster")));
            Assert.AreEqual((hp - 29, mp - 29), (_s.Hp, _s.Mp));
            Assert.Less(_s.AttackCooldownScale, 1f);
        }

        [Test]
        public void SkillWindow_ShowsFiveRows_AndScrollsTheRest()
        {
            Assert.AreEqual(0f, SkillWindow.MaxScroll(5));
            Assert.AreEqual(3 * SkillWindow.RowH, SkillWindow.MaxScroll(8));
            Assert.Less(SkillWindow.PanelRect(1820f).yMax, 1024f - GameHUD.BarHeight);
        }

        [Test]
        public void BuffsAreBoundById_AndPassivesHaveNoKey()
        {
            Become("warrior", "fighter");
            Assert.AreEqual("skill:0", _s.SkillAction(0));
            Assert.AreEqual("buff:sword_booster", _s.SkillAction(Slot("sword_booster")));
            Assert.AreEqual(Slot("sword_booster"), _s.SkillIndex("buff:sword_booster"));
            Assert.AreEqual(-1, _s.SkillIndex("buff:magic_guard"));
            CollectionAssert.Contains(SkillWindow.Rows(_s, 1), Slot("iron_body"));
            CollectionAssert.Contains(SkillWindow.Rows(_s, 2), Slot("sword_booster"));
            Assert.AreEqual(8, SkillWindow.Rows(_s, 2).Count);
        }
    }
}

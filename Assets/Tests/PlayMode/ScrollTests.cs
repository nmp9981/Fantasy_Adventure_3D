using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Data;
using Fantasy.Player;
using Fantasy.UI;

namespace Fantasy.Tests
{
    public class ScrollTests
    {
        const string Sword60 = "scroll_2043001", Sword100 = "scroll_2043000";
        Func<float> _roll;

        [SetUp] public void Keep() => _roll = CombatRules.Roll;
        [TearDown] public void Restore() => CombatRules.Roll = _roll;

        static IEnumerator Warrior()
        {
            yield return FieldHelper.Open("henesys");
            FieldHelper.Stats.StartNew("warrior");
            yield return null;
        }

        [Test]
        public void Scrolls_ComeInThreeRates_WithoutTheExcludedKinds()
        {
            var db = ScrollDatabase.Values;
            var items = ItemDatabase.Load();
            Assert.Greater(db.scrolls.Count, 100);
            foreach (var s in db.scrolls)
            {
                CollectionAssert.Contains(new[] { 10, 60, 100 }, s.rate, s.name);
                Assert.IsNotEmpty(s.Bonuses(), s.name);
                Assert.Greater(db.MaxUpgrades(s.slot), 0, s.name);
                Assert.IsTrue(items.items.Any(s.Fits), $"{s.name}: 바를 장비가 있어야 한다");
                Assert.IsNotNull(ItemUi.Icon(s.icon), s.name);
                bool dropped = DropTable.Values.monsters.Any(m => m.scrolls.Any(d => d.id == s.id));
                Assert.IsTrue(dropped || items.shopStock.Contains(s.id), $"{s.name}: 얻을 방법이 있어야 한다");
                Assert.AreEqual(s.rate == 100, items.shopStock.Contains(s.id), $"{s.name}: 상점은 100% 만 판다");
            }
            foreach (var bad in new[] { "상의 힘", "하의 민첩", "투구 민첩", "귀 장식 민첩", "귀 장식 행운" })
                Assert.IsFalse(db.scrolls.Any(s => s.name.StartsWith(bad)), bad);
            foreach (var m in DropTable.Values.monsters)
                foreach (var d in m.scrolls) Assert.IsNotNull(db.Find(d.id), $"{m.kind} {d.id}");
        }

        [Test]
        public void Scrolls_UseTheOriginalValues()
        {
            var db = ScrollDatabase.Values;
            var helmet = db.Find("scroll_2040002");
            Assert.AreEqual((5, 3, 1), (helmet.defense, helmet.magicDefense, helmet.accuracy));
            var sword = db.Find("scroll_2043002");
            Assert.AreEqual((5, 3, 1), (sword.attack, sword.str, sword.defense));
        }

        [Test]
        public void ArmorScrolls_AreOnlyTheChosenKinds()
        {
            var kinds = ScrollDatabase.Values.scrolls.Where(s => s.slot != "WEAPON")
                .Select(s => s.name.Substring(0, s.name.IndexOf(" 주문서", StringComparison.Ordinal))).Distinct();
            CollectionAssert.AreEquivalent(new[]
            {
                "투구 방어력", "투구 체력", "상의 방어력", "하의 방어력", "전신 갑옷 방어력", "전신 갑옷 민첩", "장갑 공격력", "장갑 민첩",
                "신발 민첩", "신발 점프력", "신발 이동속도", "방패 방어력", "귀 장식 지력"
            }, kinds);
        }

        [UnityTest]
        public IEnumerator Success_AddsStats_Failure_OnlyUsesAChance()
        {
            yield return Warrior();
            var s = FieldHelper.Stats;
            var sword = s.Equipped("WEAPON");
            var original = s.Items.Find(sword.id);
            int attack = s.TotalAttack, baseAttack = original.attack;
            s.AddScroll(Sword60); s.AddScroll(Sword60);

            CombatRules.Roll = () => 0.59f;
            Assert.IsTrue(s.UseScroll(Sword60, sword, out var success, out _));
            Assert.IsTrue(success);
            var upgraded = s.Equipped("WEAPON");
            Assert.AreEqual(attack + 2, s.TotalAttack);
            Assert.AreEqual(6, s.UpgradesLeft(upgraded));
            Assert.AreEqual(baseAttack, original.attack, "같은 종류의 다른 장비는 그대로다");
            Assert.AreEqual(1, s.ScrollCount(Sword60));

            CombatRules.Roll = () => 0.6f;
            Assert.IsTrue(s.UseScroll(Sword60, upgraded, out success, out _));
            Assert.IsFalse(success);
            Assert.AreEqual(attack + 2, s.TotalAttack);
            Assert.AreEqual(5, s.UpgradesLeft(s.Equipped("WEAPON")));
            Assert.AreEqual(0, s.ScrollCount(Sword60));
            Assert.AreEqual(0, s.Scrolls.Count);
        }

        [UnityTest]
        public IEnumerator WrongPart_OrNoChanceLeft_KeepsTheScroll()
        {
            yield return Warrior();
            var s = FieldHelper.Stats;
            s.AddScroll(Sword100);
            var armor = s.Bag.First(i => i.slot != "WEAPON");
            Assert.IsFalse(s.UseScroll(Sword100, armor, out _, out var why));
            Assert.IsNotEmpty(why);

            for (int i = 0; i < 7; i++) s.AddScroll(Sword100);
            for (int i = 0; i < 7; i++) Assert.IsTrue(s.UseScroll(Sword100, s.Equipped("WEAPON"), out _, out _));
            Assert.IsFalse(s.UseScroll(Sword100, s.Equipped("WEAPON"), out _, out _), "무기는 7번까지");
            Assert.AreEqual(1, s.ScrollCount(Sword100));
        }

        [UnityTest]
        public IEnumerator Upgrades_SurviveSaveData()
        {
            yield return Warrior();
            var s = FieldHelper.Stats;
            s.AddScroll(Sword100); s.AddScroll(Sword100);
            Assert.IsTrue(s.UseScroll(Sword100, s.Equipped("WEAPON"), out _, out _));
            int attack = s.TotalAttack;
            var save = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(s.ToSave()));
            s.StartNew("warrior");
            s.ApplySave(save);
            Assert.AreEqual(attack, s.TotalAttack);
            Assert.AreEqual(1, s.Equipped("WEAPON").successes);
            Assert.AreEqual(6, s.UpgradesLeft(s.Equipped("WEAPON")));
            Assert.AreEqual(1, s.ScrollCount(Sword100));
        }

        [UnityTest]
        public IEnumerator Shop_SellsAndBuysBack_HundredPercentScrolls()
        {
            yield return Warrior();
            var s = FieldHelper.Stats;
            Assert.IsTrue(s.ShopStock().Any(g => g.id == Sword100));
            Assert.IsFalse(s.ShopStock().Any(g => g.id == "scroll_2044700"), "검사에게 아대 주문서는 안 판다");
            s.AddMeso(10000);
            Assert.IsTrue(s.Buy(Sword100, 2, out var why), why);
            Assert.AreEqual(2, s.ScrollCount(Sword100));
            Assert.AreEqual(4000, s.Meso);
            Assert.IsTrue(s.SellScroll(0, 2));
            Assert.AreEqual(7000, s.Meso);
        }

        [UnityTest]
        public IEnumerator KilledMonster_CanDropAScroll_AndItIsPickedUp()
        {
            yield return Warrior();
            var s = FieldHelper.Stats;
            var id = DropTable.Values.ScrollsOf("snail")[0].id;
            var drop = ScrollDrop.Spawn(s.transform.position, id);
            Assert.IsNotNull(drop);
            yield return new WaitForSeconds(Drop.PickupDelay + 0.3f);
            Assert.AreEqual(1, s.ScrollCount(id));
        }
    }
}

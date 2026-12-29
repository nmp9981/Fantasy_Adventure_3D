using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Data;

namespace Fantasy.Tests
{
    /// <summary>몬스터의 장비 드롭. 표는 도감의 몬스터별 드롭 정보로 만들었다.</summary>
    public class DropTests
    {
        System.Func<float> _roll;

        [SetUp]
        public void SetUp() => _roll = CombatRules.Roll;

        [TearDown]
        public void TearDown()
        {
            CombatRules.Roll = _roll;
            // 장면이 남아 있으므로, 떨어뜨린 것을 치워 다음 테스트에 섞이지 않게 한다.
            foreach (var d in Object.FindObjectsByType<Drop>(FindObjectsSortMode.None)) Object.DestroyImmediate(d.gameObject);
        }

        [Test]
        public void Table_HasOnlyKnownItems_AndSaneChances()
        {
            var table = DropTable.Values;
            var items = ItemDatabase.Load();
            Assert.AreEqual(43, table.monsters.Count);
            Assert.AreEqual(42, table.monsters.Count(m => m.items.Count > 0));
            Assert.AreEqual(42, table.monsters.Count(m => m.etc.Count > 0));
            foreach (var m in table.monsters)
                foreach (var d in m.etc)
                {
                    Assert.IsNotNull(items.FindEtc(d.id), m.kind + " " + d.id);
                    Assert.IsNotNull(Fantasy.UI.ItemUi.Icon(items.FindEtc(d.id).icon), d.id);
                    Assert.That(table.EtcChance(d), Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), m.kind + " " + d.id);
                }
            Assert.AreEqual(176, table.monsters.SelectMany(m => m.items).Select(i => i.id).Distinct().Count());
            foreach (var m in table.monsters)
                foreach (var d in m.items)
                {
                    Assert.IsNotNull(items.Find(d.id), m.kind + " " + d.id);
                    Assert.That(table.Chance(d), Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), m.kind + " " + d.id);
                }
            var ores = table.monsters.SelectMany(m => m.ores).ToArray();
            Assert.AreEqual(16, ores.Select(o => o.id).Distinct().Count());
            foreach (var o in ores)
            {
                var data = items.FindEtc(o.id);
                Assert.IsNotNull(data, o.id);
                StringAssert.EndsWith("원석", data.name);
                StringAssert.DoesNotContain("크리스탈", data.name);
                Assert.IsNotNull(Fantasy.UI.ItemUi.Icon(data.icon), o.id);
                Assert.That(table.OreChance(o), Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), o.id);
            }
            Assert.IsEmpty(table.Of("없는 몬스터"));
        }

        [UnityTest]
        public IEnumerator Claw_UsesTheStrongestStarInTheBag()
        {
            yield return FieldHelper.Open("e01");
            var s = FieldHelper.Stats;
            s.StartNew("thief");
            while (s.Level < 10) s.AddExp(1000);
            Assert.AreEqual("claw", s.WeaponKind);
            int bare = s.TotalAttack;
            Assert.IsNull(s.Star);
            Assert.IsTrue(s.AddEquip("star_2070001"));
            Assert.IsTrue(s.AddEquip("star_2070006"));
            Assert.AreEqual("star_2070006", s.Star.id);
            Assert.AreEqual(bare + 27 - 15, s.TotalAttack);
            int slot = s.Bag.ToList().IndexOf(s.Star);
            Assert.IsFalse(s.Equip(slot), "표창은 착용하지 않는다");
            Assert.IsTrue(s.SellItem(slot));
            Assert.AreEqual(bare + 17 - 15, s.TotalAttack);
        }

        [UnityTest]
        public IEnumerator KillingAMonster_DropsEquip_WhichGoesToTheBag_UnlessItIsFull()
        {
            yield return FieldHelper.Open("e01");
            var s = FieldHelper.Stats;
            s.StartNew("warrior");
            var enemy = Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)
                .First(e => DropTable.Values.Of(e.kind).Count > 0);
            var expected = DropTable.Values.Of(enemy.kind).Select(d => d.id).ToArray();
            CombatRules.Roll = () => 0f;
            enemy.TakeDamage(1000000, s);
            var drops = EquipDrop.All.ToArray();
            CollectionAssert.AreEquivalent(expected, drops.Select(d => d.Item.id).ToArray());
            Assert.IsTrue(drops.All(d => d.GetComponentInChildren<SpriteRenderer>().sprite != null));
            var etcs = EtcDrop.All.Select(d => d.Etc.id).ToArray();
            CollectionAssert.IsSubsetOf(DropTable.Values.EtcOf(enemy.kind).Select(d => d.id).ToArray(), etcs);
            CollectionAssert.IsSubsetOf(DropTable.Values.OresOf(enemy.kind).Select(d => d.id).ToArray(), etcs);

            var dir = System.Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            var cc = s.GetComponent<CharacterController>();
            var spot = drops[0].transform.position; spot.y = s.transform.position.y;
            if (!string.IsNullOrEmpty(dir))
            {
                cc.enabled = false; s.transform.position = spot + new Vector3(-3.5f, 0.5f, 0f); cc.enabled = true;
                yield return new WaitForSeconds(2.5f);
                Directory.CreateDirectory(dir);
                yield return new WaitForEndOfFrame();
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, "equip_drop.png"), shot.EncodeToPNG());
                Object.Destroy(shot);
            }

            // 가방이 가득 차면 줍지 않고 남는다.
            while (s.HasBagRoom) Assert.IsTrue(s.AddEquip("cap_leather"));
            Assert.IsFalse(s.AddEquip("cap_leather"));
            int count = EquipDrop.All.Count;
            cc.enabled = false; s.transform.position = spot; cc.enabled = true;
            yield return new WaitForSeconds(Drop.PickupDelay + 0.2f);
            Assert.AreEqual(count, EquipDrop.All.Count);

            // 빈 칸이 생기면 줍는다.
            Assert.IsTrue(s.SellItem(0));
            string id = drops[0].Item.id;
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(count - 1, EquipDrop.All.Count);
            Assert.IsTrue(s.Bag.Any(i => expected.Contains(i.id)), id);
        }
    }
}

using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Data;
using Fantasy.Player;
using Fantasy.UI;
using Fantasy.World;

namespace Fantasy.Tests
{
    /// <summary>소비 아이템: 회복, 버프, 마을 귀환.</summary>
    public class ConsumableTests
    {
        static bool Use(PlayerStats s, string id)
        {
            for (int i = 0; i < s.Potions.Count; i++)
                if (s.Potions[i].data.id == id) return s.UsePotion(i);
            Assert.Fail(id + " 가 가방에 없다");
            return false;
        }

        static IEnumerator Start(string map)
        {
            yield return FieldHelper.Open(map);
            var s = FieldHelper.Stats; s.StartNew("warrior");
            s.AddMeso(1000000);
        }

        static void Get(string id, int count = 1) => Assert.IsTrue(FieldHelper.Stats.Buy(id, count, out var why), id + " " + why);

        [UnityTest]
        public IEnumerator EveryTableItem_HasItsEffect_Icon_AndIsSold()
        {
            yield return Start("forest");
            var s = FieldHelper.Stats;
            var expected = new (string id, int hp, int mp, string stat, int value)[]
            {
                ("food_eel", 1000, 0, null, 0), ("drink_water", 0, 800, null, 0), ("food_icepop", 2000, 0, null, 0), ("food_bingsu", 0, 2000, null, 0),
                ("buff_warrior", 0, 0, "공격력", 5), ("buff_mage", 0, 0, "마력", 5), ("buff_aim", 0, 0, "명중률", 10), ("buff_dodge", 0, 0, "회피율", 10),
                ("buff_speed", 0, 0, "이동속도", 10), ("buff_sage", 0, 0, "마력", 10), ("buff_sap", 0, 0, "마법방어력", 10),
                ("drake_blood", 0, 0, "공격력", 8), ("drake_meat", 0, 0, "물리방어력", 10),
            };
            foreach (var (id, hp, mp, stat, value) in expected)
            {
                var data = s.Items.FindPotion(id);
                Assert.AreEqual((hp, mp), (data.hp, data.mp), id);
                var buffs = new System.Collections.Generic.List<(string, int)>(data.Buffs());
                if (stat == null) Assert.AreEqual(0, buffs.Count, id);
                else { CollectionAssert.AreEqual(new[] { (stat, value) }, buffs, id); Assert.Greater(data.seconds, 0f, id); }
            }
            Assert.AreEqual(50, s.Items.FindPotion("elixir_half").hpPercent);
            Assert.AreEqual(100, s.Items.FindPotion("elixir_full").mpPercent);
            Assert.IsTrue(s.Items.FindPotion("scroll_town").returnTown);
            foreach (var p in s.Items.potions)
            {
                Assert.IsNotNull(ItemUi.Icon(p.icon), p.id);
                Assert.IsTrue(s.ShopStock().Exists(g => g.id == p.id), p.id);
            }
        }

        [UnityTest]
        public IEnumerator Buffs_Add_ReplaceSameStat_AndExpire()
        {
            yield return Start("forest");
            var s = FieldHelper.Stats;
            int attack = s.TotalAttack, defense = s.Defense;
            Get("buff_warrior"); Get("drake_blood"); Get("drake_meat"); Get("buff_speed");
            Assert.IsTrue(Use(s, "buff_warrior"));
            Assert.AreEqual(attack + 5, s.TotalAttack);
            Assert.IsTrue(Use(s, "drake_blood"));
            Assert.AreEqual(attack + 8, s.TotalAttack, "같은 능력은 겹치지 않는다");
            Assert.IsTrue(Use(s, "drake_meat")); Assert.IsTrue(Use(s, "buff_speed"));
            Assert.AreEqual(defense + 10, s.Defense);
            Assert.AreEqual(10, s.SpeedBonus);
            Assert.AreEqual(3, s.Buffs.Count);

            var dir = System.Environment.GetEnvironmentVariable("FANTASY_HUD_SHOT_DIR");
            if (!string.IsNullOrEmpty(dir) && !Application.isBatchMode)
            {
                Object.FindFirstObjectByType<GameHUD>();
                Directory.CreateDirectory(dir);
                yield return new WaitForSeconds(0.3f);
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, "buffs.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }

            s.ExpireBuffs(Time.time + 1000f);
            Assert.AreEqual(0, s.Buffs.Count);
            Assert.AreEqual(attack, s.TotalAttack);
            Assert.AreEqual(0, s.SpeedBonus);
        }

        [UnityTest]
        public IEnumerator Elixir_HealsByPercent()
        {
            yield return Start("forest");
            var s = FieldHelper.Stats;
            Get("elixir_half"); Get("elixir_full");
            Assert.IsFalse(Use(s, "elixir_half"), "가득 차 있으면 쓰지 않는다");
            s.TakeDamage(100000 > s.MaxHp ? s.MaxHp - 1 : 1);
            int hp = s.Hp;
            Assert.Less(hp, s.MaxHp);
            Assert.IsTrue(Use(s, "elixir_half"));
            Assert.AreEqual(Mathf.Min(s.MaxHp, hp + s.MaxHp * 50 / 100), s.Hp);
        }

        [UnityTest]
        public IEnumerator ReturnScroll_GoesToNearestTown_ButNotFromTown()
        {
            yield return Start("s02");
            var s = FieldHelper.Stats;
            var world = WorldMapData.Load();
            var town = world.NearestTown("s02");
            Assert.IsTrue(world.Find(town).town);
            foreach (var node in world.maps) Assert.IsNotNull(world.NearestTown(node.id), node.id);
            Get("scroll_town", 2);
            Assert.IsTrue(Use(s, "scroll_town"));
            for (int i = 0; i < 300 && MapLoader.Instance.CurrentId != town; i++) yield return null;
            Assert.AreEqual(town, MapLoader.Instance.CurrentId);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(Use(s, "scroll_town"), "마을에서는 쓰지 않는다");
        }
    }
}

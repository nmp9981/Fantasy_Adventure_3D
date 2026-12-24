using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Data;
using Fantasy.World;
using Object = UnityEngine.Object;

namespace Fantasy.Tests
{
    public class MonsterTests
    {
        [TearDown]
        public void Restore() => CombatRules.Roll = CombatRules.DefaultRoll;

        [Test]
        public void Data_FollowsTheSheet()
        {
            var db = MonsterDatabase.Load();
            Assert.AreEqual(8, db.monsters.Count);
            var snail = db.Find("snail");
            Assert.AreEqual(8, snail.hp); Assert.AreEqual(3, snail.exp); Assert.AreEqual(12, snail.attack);
            Assert.AreEqual(2.1f, db.WorldSpeed(snail, 6f), 0.001f);
            Assert.AreEqual(2f * 66 / 173, db.WorldHeight(snail), 0.001f);
            Assert.AreEqual(4, db.MesoMin(snail)); Assert.AreEqual(6, db.MesoMax(snail));
            Assert.AreEqual(20, db.Find("pig").magicDefense);
            Assert.AreEqual(1f, db.Find("orange_mushroom").evasion);
        }

        [UnityTest]
        public IEnumerator EachMap_HasTheRequestedMonsters()
        {
            var expected = new (string map, string[] kinds)[]
            {
                ("lith", new[] { "snail" }),
                ("henesys", MonsterDatabase.Load().monsters.Select(m => m.kind).ToArray()),
                ("forest", new[] { "slime", "stump" }),
                ("plateau", new[] { "red_snail", "stump" }),
                ("kerning", new[] { "orange_mushroom" }),
            };
            foreach (var (map, kinds) in expected)
            {
                yield return FieldHelper.Open(map);
                CollectionAssert.AreEquivalent(kinds, Enemy.All.Select(e => e.kind).Distinct().ToArray(), map);
            }
        }

        [UnityTest]
        public IEnumerator Defense_ReducesDamage_AndMesoDropsByChance()
        {
            yield return FieldHelper.Open("plateau");
            var stats = FieldHelper.Stats;
            stats.StartNew("warrior");
            var red = Enemy.All.First(e => e.kind == "red_snail");
            red.speed = 0f; red.touchDamage = 0;

            CombatRules.Roll = () => 0.9f;          // 빗나감·치명타 없음, 메소(65%) 없음
            red.Hit(10, stats);
            Assert.AreEqual(red.maxHp - 7, red.Hp, "물리 방어력 3 만큼 줄어야 한다");

            int before = MesoDrop.All.Count;
            red.Hit(1000, stats);
            Assert.IsTrue(red.Dead);
            Assert.AreEqual(before, MesoDrop.All.Count);
        }

        /// <summary>여덟 종류를 캐릭터 옆에 세워 화면을 남긴다(눈으로 확인용).</summary>
        [UnityTest]
        public IEnumerator Lineup_Screenshot()
        {
            var dir = Environment.GetEnvironmentVariable("FANTASY_HUD_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("캡처 폴더가 없다");
            yield return FieldHelper.Open("henesys");
            var stats = FieldHelper.Stats;
            stats.StartNew("warrior");
            yield return null;
            FieldHelper.Teleport(stats, new Vector3(-20f, 1.1f, 0f));
            var order = MonsterDatabase.Load().monsters.Select(m => m.kind).ToList();
            foreach (var e in Enemy.All.ToArray()) { e.speed = 0f; e.touchDamage = 0; }
            var used = Enemy.All.GroupBy(e => e.kind).Select(g => g.First()).OrderBy(e => order.IndexOf(e.kind)).ToArray();
            foreach (var e in Enemy.All.Except(used).ToArray()) Object.Destroy(e.gameObject);
            yield return null;
            Time.timeScale = 1f;
            for (int page = 0; page < 2; page++)
            {
                for (int i = 0; i < used.Length; i++)
                {
                    var t = used[i].transform;
                    int slot = i - page * 4;
                    t.position = slot >= 0 && slot < 4
                        ? new Vector3(-20f + new[] { -5.2f, -2.6f, 2.6f, 5.2f }[slot], t.localScale.y * 0.5f, 0f)
                        : new Vector3(100f, t.localScale.y * 0.5f, 0f);
                }
                yield return new WaitForSeconds(1.5f);
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, $"monsters_{page}.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }
        }
    }
}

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
            Assert.AreEqual(43, db.monsters.Count);
            Assert.AreEqual(397f, db.Find("stone_golem").height); Assert.AreEqual(397f, db.Find("dark_stone_golem").height);
            Assert.AreEqual(db.Find("drake").height, db.Find("red_drake").height);
            Assert.AreEqual(310f, db.Find("tauromacis").height); Assert.AreEqual(310f, db.Find("taurospear").height);
            Assert.AreEqual(318f, db.Find("mushmom").height); Assert.AreEqual(326f, db.Find("jr_balrog").height);
            Assert.AreEqual(211f, db.Find("drake").height); Assert.AreEqual(211f, db.Find("copper_drake").height);
            Assert.AreEqual(db.Find("evil_eye").height, db.Find("cold_eye").height);
            Assert.AreEqual(db.Find("pig").height, db.Find("iron_hog").height);
            Assert.AreEqual(db.Find("ligator").height, db.Find("croco").height);
            Assert.AreEqual(22, db.Find("dark_axe_stump").level); Assert.AreEqual(1500, db.Find("lupin").hp); Assert.AreEqual(125, db.Find("lupin").magicAttack);
            Assert.AreEqual(db.Find("pig").height, db.Find("wild_boar").height);
            Assert.AreEqual(db.Find("pig").height, db.Find("fire_boar").height);
            Assert.AreEqual(db.Find("axe_stump").height, db.Find("dark_axe_stump").height);
            Assert.AreEqual(43, db.monsters.Select(m => m.kind).Distinct().Count());
            var axe = db.Find("axe_stump");
            Assert.AreEqual(405, axe.hp); Assert.AreEqual(44, axe.exp); Assert.AreEqual(-50f, axe.speed);
            Assert.AreEqual(171f, axe.height); Assert.AreEqual(76f, db.Find("stirge").height);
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
                ("lith", new string[0]),
                ("henesys", new string[0]),
                ("forest", new string[0]),
                ("plateau", new string[0]),
                ("kerning", new string[0]),
                ("s01", new[] { "snail" }),
                ("s02", new[] { "snail", "blue_snail" }),
                ("s05", new[] { "red_snail", "stump" }),
                ("s08", new[] { "slime", "pig", "orange_mushroom" }),
                ("s11", new[] { "ribbon_pig" }),
                ("e01", new[] { "orange_mushroom" }),
                ("n02", new[] { "blue_mushroom" }),
                ("w04", new[] { "copper_drake" }),
                ("w09", new[] { "lupin", "zombie_lupin" }),
                ("w15", new[] { "taurospear" }),
                ("r06", new[] { "bubbling", "octopus" }),
                ("r10", new[] { "stirge", "axe_stump" }),
                ("n07", new[] { "wild_boar", "evil_eye" }),
                ("n17", new[] { "cold_eye", "stone_golem" }),
                ("e05", new[] { "green_mushroom" }),
                ("e15", new[] { "axe_stump", "dark_axe_stump" }),
                ("swamp", new[] { "jr_necki" }),
                ("sleepywood", new string[0]),
                ("anthill", new[] { "horny_mushroom", "zombie_mushroom" }),
                ("temple", new[] { "jr_balrog" }),
                ("m08", new[] { "mushmom" }),
                ("m09", new[] { "taurospear", "tauromacis" }),
                ("m10", new[] { "croco", "ligator" }),
                ("m15", new[] { "wraith", "jr_wraith" }),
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
            yield return FieldHelper.Open("s05");
            var stats = FieldHelper.Stats;
            stats.StartNew("warrior");
            var red = Enemy.All.First(e => e.kind == "red_snail");
            red.speed = 0f; red.touchDamage = 0;

            CombatRules.Roll = () => 0.9f;          // 빗나감·치명타 없음, 메소(65%) 없음
            red.Hit(10, stats);
            Assert.AreEqual(red.maxHp - 8, red.Hp, "10 × (1 - 0.01×D) - 방어력 3 × 0.5~0.6");

            int before = MesoDrop.All.Count;
            red.Hit(1000, stats);
            Assert.IsTrue(red.Dead);
            Assert.AreEqual(before, MesoDrop.All.Count);
        }

        static GameObject Spawn(MonsterDatabase db, string kind, Vector3 ground)
        {
            var m = db.Find(kind);
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.transform.position = ground + Vector3.up * (db.WorldHeight(m) * 0.5f);
            body.transform.localScale = Vector3.one * db.WorldHeight(m);
            Object.DestroyImmediate(body.GetComponent<SphereCollider>());
            var enemy = body.AddComponent<Enemy>();
            enemy.Apply(m, db, 6f);
            enemy.speed = 0f; enemy.touchDamage = 0;
            MonsterModel.Build(body, kind);
            return body;
        }

        [UnityTest]
        public IEnumerator Monsters_WalkOrFly_AndFallWhenKilled()
        {
            yield return FieldHelper.Open("henesys");
            var stats = FieldHelper.Stats;
            stats.StartNew("warrior");
            var db = MonsterDatabase.Load();
            var pig = Spawn(db, "pig", new Vector3(30f, 0f, 0f));
            var motion = pig.GetComponent<MonsterMotion>();
            var bird = Spawn(db, "stirge", new Vector3(34f, 0f, 0f)).GetComponent<MonsterMotion>();
            var slime = Spawn(db, "slime", new Vector3(38f, 0f, 0f)).GetComponent<MonsterMotion>();
            Assert.AreEqual(4, motion.Limbs.Count, "네 다리");
            Assert.IsTrue(bird.Flying);
            Assert.AreEqual(2, bird.Limbs.Count(l => l.wing), "두 날개");
            Assert.AreEqual(0, slime.Limbs.Count);

            float widest = 0f;
            for (float end = Time.time + 0.8f; Time.time < end;)
            {
                pig.transform.position += Vector3.right * (2f * Time.deltaTime);
                yield return null;
                widest = Mathf.Max(widest, Quaternion.Angle(Quaternion.identity, motion.Limbs[0].pivot.localRotation));
            }
            Assert.Greater(widest, 10f, "걸을 때 다리가 흔들려야 한다");
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, motion.Limbs[0].pivot.localRotation), 1f, "멈추면 다리도 멈춘다");

            var enemy = pig.GetComponent<Enemy>();
            enemy.respawnDelay = 2f;
            enemy.TakeDamage(100000, stats);
            yield return new WaitForSeconds(0.6f);
            var look = pig.transform.GetChild(0);
            Assert.Greater(Vector3.Angle(look.up, Vector3.up), 70f, "옆으로 넘어져야 한다");
            Assert.IsTrue(pig.GetComponentInChildren<MeshRenderer>().enabled, "넘어지는 동안은 보인다");
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(pig.GetComponentInChildren<MeshRenderer>().enabled, "동작이 끝나면 사라진다");
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(enemy.Dead);
            Assert.IsTrue(pig.GetComponentInChildren<MeshRenderer>().enabled);
            Assert.Less(Vector3.Angle(look.up, Vector3.up), 10f, "되살아나면 바로 선다");
        }

        [UnityTest]
        public IEnumerator Monsters_WanderAroundHome_WhenThePlayerIsFar()
        {
            yield return FieldHelper.Open("henesys");
            var stats = FieldHelper.Stats;
            stats.StartNew("warrior");
            var v = MonsterMotion.Values;
            float min = v.wanderPauseMin, max = v.wanderPauseMax;
            v.wanderPauseMin = v.wanderPauseMax = 0f;
            try
            {
                var pig = Spawn(MonsterDatabase.Load(), "pig", new Vector3(30f, 0f, 0f));
                var enemy = pig.GetComponent<Enemy>();
                enemy.speed = 2f; enemy.sightRange = 1f;
                var home = pig.transform.position;
                float farthest = 0f;
                for (float end = Time.time + 3f; Time.time < end;)
                {
                    yield return null;
                    farthest = Mathf.Max(farthest, Vector3.Distance(home, pig.transform.position));
                }
                Assert.Greater(farthest, 0.5f, "평소에도 돌아다녀야 한다");
                Assert.LessOrEqual(farthest, v.wanderRadius + 0.1f, "처음 자리에서 멀리 벗어나지 않는다");
            }
            finally { v.wanderPauseMin = min; v.wanderPauseMax = max; }
        }

        [UnityTest]
        public IEnumerator Monsters_CannotPassThroughObstacles()
        {
            yield return FieldHelper.Open("henesys");
            var stats = FieldHelper.Stats;
            stats.StartNew("warrior");
            foreach (var e in Enemy.All.ToArray()) Object.Destroy(e.gameObject);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(20f, 1f, -2f);
            wall.transform.localScale = new Vector3(1f, 2f, 3f);
            wall.AddComponent<Fantasy.World.Obstacle>();
            var pig = Spawn(MonsterDatabase.Load(), "pig", new Vector3(23f, 0f, -2f));
            pig.GetComponent<Enemy>().speed = 4f;
            yield return null;
            FieldHelper.Teleport(stats, new Vector3(16f, 1.1f, -2f));
            yield return new WaitForSeconds(2f);
            Assert.Greater(pig.transform.position.x, 20.5f, "벽을 뚫고 지나가면 안 된다");
            Assert.Less(pig.transform.position.x, 22f, "벽 앞까지는 다가온다");
            Object.Destroy(wall);
        }

        /// <summary>시작 위치, 몬스터, NPC, 포탈과 도착 지점이 지형지물 속에 있으면 안 된다.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator Obstacles_DoNotCoverSpawnsOrPortals()
        {
            var bad = new System.Collections.Generic.List<string>();
            foreach (var id in new[] { "lith", "henesys", "forest", "plateau", "kerning", "swamp", "sleepywood", "anthill", "temple", "s01", "s02", "s03", "s04", "s05", "s06", "s07", "s08", "s09", "s10", "s11", "s12", "e01", "e02", "e03", "e04", "e05", "e06", "e07", "e08", "e09", "e10", "e11", "e12", "e13", "e14", "e15", "e16", "n01", "n02", "n03", "n04", "n05", "n06", "n07", "n08", "n09", "n10", "n11", "n12", "n13", "n14", "n15", "n16", "n17", "n18", "n19", "w01", "w02", "w03", "w04", "w05", "w06", "w07", "w08", "w09", "w10", "w11", "w12", "w13", "w14", "w15", "w16", "w17", "r01", "r02", "r03", "r04", "r05", "r06", "r07", "r08", "r09", "r10", "r11", "m01", "m02", "m03", "m04", "m05", "m06", "m07", "m08", "m09", "m10", "m11", "m12", "m13", "m14", "m15", "m16" })
            {
                yield return FieldHelper.Open(id);
                var map = Fantasy.World.MapLoader.Instance.Current;
                var solids = Object.FindObjectsByType<Fantasy.World.Obstacle>(FindObjectsSortMode.None)
                                   .Select(o => o.GetComponent<Collider>().bounds).ToArray();
                void Check(string what, float x, float z)
                {
                    var area = new Bounds(new Vector3(x, 0.7f, z), new Vector3(0.8f, 0.7f, 0.8f));
                    if (solids.Any(b => b.Intersects(area))) bad.Add($"{id} {what} ({x}, {z})");
                }
                Check("spawn", map.spawnX, map.spawnZ);
                foreach (var m in map.monsters) Check("monster " + m.kind, m.x, m.z);
                foreach (var n in map.npcs) Check("npc " + n.name, n.x, n.z);
                foreach (var p in map.portals)
                {
                    Check("portal " + p.name, p.x, p.z);
                    yield return FieldHelper.Open(p.target);
                    var there = Object.FindObjectsByType<Fantasy.World.Obstacle>(FindObjectsSortMode.None)
                                      .Select(o => o.GetComponent<Collider>().bounds);
                    var arrive = new Bounds(new Vector3(p.arrivalX, 0.7f, p.arrivalZ), new Vector3(0.8f, 0.7f, 0.8f));
                    if (there.Any(b => b.Intersects(arrive))) bad.Add($"{id}->{p.target} arrival ({p.arrivalX}, {p.arrivalZ})");
                    yield return FieldHelper.Open(id);
                    solids = Object.FindObjectsByType<Fantasy.World.Obstacle>(FindObjectsSortMode.None)
                                   .Select(o => o.GetComponent<Collider>().bounds).ToArray();
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        static readonly string[] Unplaced = { "octopus", "green_mushroom", "bubbling", "ribbon_pig", "blue_mushroom",
                                              "dark_stump", "stirge", "axe_stump", "horny_mushroom", "zombie_mushroom",
                                              "wild_boar", "evil_eye", "jr_necki", "dark_axe_stump", "ligator",
                                              "fire_boar", "curse_eye", "lupin", "jr_wraith",
                                              "cold_eye", "iron_hog", "copper_drake", "drake", "zombie_lupin", "wraith", "croco",
                                              "stone_golem", "dark_stone_golem", "red_drake", "melody", "mushmom",
                                              "wild_cargo", "tauromacis", "taurospear", "jr_balrog" };

        /// <summary>아직 맵에 없는 종류를 만들어 세우고 화면을 남긴다(눈으로 확인용).</summary>
        [UnityTest]
        public IEnumerator NewMonsters_BuildAndScreenshot()
        {
            yield return FieldHelper.Open("henesys");
            var stats = FieldHelper.Stats;
            stats.StartNew("warrior");
            yield return null;
            FieldHelper.Teleport(stats, new Vector3(-20f, 1.1f, 0f));
            foreach (var e in Enemy.All.ToArray()) Object.Destroy(e.gameObject);
            yield return null;

            var db = MonsterDatabase.Load();
            var made = Unplaced.Select(kind =>
            {
                var m = db.Find(kind);
                var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                body.transform.position = new Vector3(100f, db.WorldHeight(m) * 0.5f, 0f);
                body.transform.localScale = Vector3.one * db.WorldHeight(m);
                Object.DestroyImmediate(body.GetComponent<SphereCollider>());
                var enemy = body.AddComponent<Enemy>();
                enemy.Apply(m, db, 6f);
                enemy.speed = 0f; enemy.touchDamage = 0;
                MonsterModel.Build(body, kind);
                Assert.Greater(body.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.vertexCount), 2000, kind);
                return body.transform;
            }).ToArray();

            var dir = Environment.GetEnvironmentVariable("FANTASY_HUD_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) yield break;
            Time.timeScale = 1f;
            var xs = new[] { -5.6f, -3.3f, -1.4f, 3f, 5.3f };
            int small = Array.IndexOf(Unplaced, "stone_golem");
            for (int page = 0; page * 5 < small; page++)
            {
                for (int i = 0; i < made.Length; i++)
                {
                    int slot = i - page * 5;
                    made[i].position = new Vector3(i < small && slot >= 0 && slot < 5 ? -20f + xs[slot] : 100f, made[i].localScale.y * 0.5f, 0f);
                }
                yield return new WaitForSeconds(1.5f);
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, $"newmonsters_{page}.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }

            // 큰 몬스터는 몇 마리씩 넓게 세워 따로 찍는다.
            var groups = new[]
            {
                new[] { ("stone_golem", -4.6f), ("dark_stone_golem", 4.6f) },
                new[] { ("tauromacis", -3.6f), ("taurospear", 4.8f) },
                new[] { ("red_drake", -5.2f), ("melody", -2.2f), ("wild_cargo", 4f) },
                new[] { ("mushmom", -4.2f), ("jr_balrog", 4.2f) },
            };
            for (int g = 0; g < groups.Length; g++)
            {
                for (int i = 0; i < made.Length; i++)
                {
                    int at = Array.FindIndex(groups[g], p => p.Item1 == Unplaced[i]);
                    made[i].position = new Vector3(at < 0 ? 100f : -20f + groups[g][at].Item2, made[i].localScale.y * 0.5f, at < 0 ? 0f : 5f);
                }
                yield return new WaitForSeconds(1.5f);
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, $"bigmonsters_{g}.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }
        }

        /// <summary>여덟 종류를 캐릭터 옆에 세워 화면을 남긴다(눈으로 확인용).</summary>
        [UnityTest]
        public IEnumerator Lineup_Screenshot()
        {
            var dir = Environment.GetEnvironmentVariable("FANTASY_HUD_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("캡처 폴더가 없다");
            yield return FieldHelper.Open("s08");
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

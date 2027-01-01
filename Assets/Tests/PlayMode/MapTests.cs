using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.Tests
{
    /// <summary>필드 장면을 열고 맵을 불러오는 도우미.</summary>
    public static class FieldHelper
    {
        public static PlayerStats Stats => UnityEngine.Object.FindFirstObjectByType<PlayerStats>();
        public static MapLoader Loader => MapLoader.Instance;

        /// <summary>SP 와 상관없이 모든 스킬을 1레벨로 배운다(스킬을 시전하는 테스트용).</summary>
        public static void Learn(PlayerStats s)
        {
            var field = typeof(PlayerStats).GetField("_skillLevels", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var levels = (System.Collections.Generic.Dictionary<string, int>)field.GetValue(s);
            // 공격 스킬만 배운다. 패시브는 능력치를 바꾸므로 따로 배우게 둔다.
            foreach (var sk in s.Skills)
                if (!sk.HasTable) levels[sk.id] = levels.TryGetValue(sk.id, out var lv) && lv > 0 ? lv : 1;
        }

        /// <summary>Field 장면을 열고(처음 맵 자동 로드 포함) 지정한 맵을 불러온다.</summary>
        public static IEnumerator Open(string mapId)
        {
            yield return SceneManager.LoadSceneAsync("Field");
            yield return null; yield return null;
            if (mapId != null) { Assert.IsTrue(Loader.Load(mapId), $"맵 {mapId} 를 불러와야 한다"); yield return null; yield return null; }
        }

        public static void Teleport(PlayerStats s, Vector3 pos)
        {
            var cc = s.GetComponent<CharacterController>();
            cc.enabled = false; s.transform.position = pos; cc.enabled = true;
        }

        public static Portal PortalIn(string name)
        {
            foreach (var p in UnityEngine.Object.FindObjectsByType<Portal>(FindObjectsSortMode.None))
                if (p.name == name) return p;
            return null;
        }

        public static float TopOf(string n) => GameObject.Find(n).GetComponent<Collider>().bounds.max.y;
    }

    /// <summary>JSON 맵 데이터로 지은 두 맵(숲, 고원)의 구조를 확인한다.</summary>
    public class MapTests
    {
        static readonly (string id, int monsters)[] Maps = { ("forest", 0), ("plateau", 0), ("henesys", 0), ("kerning", 0), ("lith", 0),
            ("swamp", 11), ("sleepywood", 0), ("anthill", 12), ("temple", 1),
            ("s01", 10), ("s02", 12), ("s03", 12), ("s04", 12), ("s05", 11), ("s06", 12),
            ("s07", 12), ("s08", 16), ("s09", 14), ("s10", 12), ("s11", 11), ("s12", 14),
            ("e01", 12), ("e02", 12), ("e03", 12), ("e04", 12), ("e05", 12), ("e06", 12), ("e07", 12), ("e08", 12),
            ("e09", 12), ("e10", 12), ("e11", 12), ("e12", 12), ("e13", 12), ("e14", 12), ("e15", 12), ("e16", 12),
            ("n01", 12), ("n02", 12), ("n03", 11), ("n04", 10), ("n05", 10), ("n06", 10), ("n07", 10), ("n08", 10), ("n09", 10), ("n10", 8), ("n11", 9), ("n12", 9), ("n13", 14), ("n14", 12), ("n15", 9), ("n16", 10), ("n17", 7), ("n18", 5), ("n19", 5),
            ("w01", 10), ("w02", 10), ("w03", 10), ("w04", 8), ("w05", 8), ("w06", 8), ("w07", 10), ("w08", 10), ("w09", 10), ("w10", 11), ("w11", 10), ("w12", 12), ("w13", 8), ("w14", 6), ("w15", 6), ("w16", 7), ("w17", 12),
            ("r01", 10), ("r02", 10), ("r03", 12), ("r04", 12), ("r05", 10), ("r06", 12), ("r07", 12), ("r08", 10), ("r09", 12), ("r10", 11), ("r11", 14),
            ("m01", 10), ("m02", 12), ("m03", 10), ("m04", 10), ("m05", 12), ("m06", 9), ("m07", 9), ("m08", 5), ("m09", 8), ("m10", 9), ("m11", 10), ("m12", 10), ("m13", 14), ("m14", 14), ("m15", 10), ("m16", 8) };

        [Test]
        public void EveryMap_GivesAColor_ToEveryPieceAndProp()
        {
            foreach (var (id, _) in Maps)
            {
                var data = JsonUtility.FromJson<MapData>(Resources.Load<TextAsset>("Maps/" + id).text);
                foreach (var p in data.pieces) Assert.IsNotEmpty(p.color, $"{id} {p.name}: 색이 없으면 분홍색으로 보인다");
                foreach (var r in data.props)
                    foreach (var color in r.colors ?? Array.Empty<string>()) Assert.IsNotEmpty(color, $"{id} {r.kind}");
            }
        }

        [UnityTest]
        public IEnumerator Field_StartsInForest_ByDefault()
        {
            yield return FieldHelper.Open(null);
            Assert.AreEqual("forest", FieldHelper.Loader.CurrentId, "게임은 숲에서 시작해야 한다");
            Assert.AreEqual("Field", GameBootstrap.GameScene);
        }

        [UnityTest]
        public IEnumerator EveryMap_HasOnePlayerCameraHud_AndItsMonsters()
        {
            foreach (var (id, monsters) in Maps)
            {
                yield return FieldHelper.Open(id);
                Assert.AreEqual(id, FieldHelper.Loader.CurrentId);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.None).Length, id);
                Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<FollowCamera>(), id);
                Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<Fantasy.UI.GameHUD>(), id);
                Assert.AreEqual(monsters, Enemy.All.Count, $"{id}: 슬라임 수");
            }
        }

        [UnityTest]
        public IEnumerator SwitchingMaps_LeavesNothingBehind()
        {
            yield return FieldHelper.Open("s06");
            int forestEnemies = Enemy.All.Count;
            FieldHelper.Loader.Load("swamp"); yield return null; yield return null;
            Assert.AreEqual(11, Enemy.All.Count, "이전 맵의 몬스터가 남으면 안 된다");
            Assert.IsNull(GameObject.Find("Map_forest"), "이전 맵 루트가 지워져야 한다");
            Assert.IsNull(GameObject.Find("Stump1"), "숲 지형이 남아 있으면 안 된다");
            FieldHelper.Loader.Load("s06"); yield return null; yield return null;
            Assert.AreEqual(forestEnemies, Enemy.All.Count);
            Assert.IsNull(GameObject.Find("PlatformL"), "고원 지형이 남아 있으면 안 된다");
        }

        [UnityTest]
        public IEnumerator UnknownMap_IsRefused_AndCurrentMapStays()
        {
            yield return FieldHelper.Open("plateau");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("맵 'nowhere'"));
            Assert.IsFalse(FieldHelper.Loader.Load("nowhere"));
            Assert.AreEqual("plateau", FieldHelper.Loader.CurrentId);
            Assert.IsFalse(MapLoader.Exists("nowhere"));
            Assert.IsTrue(MapLoader.Exists("forest") && MapLoader.Exists("plateau"));
        }

        [UnityTest]
        public IEnumerator EveryMap_EverythingStandsOnGround()
        {
            foreach (var (id, _) in Maps)
            {
                yield return FieldHelper.Open(id);
                var points = new System.Collections.Generic.List<Vector3> { FieldHelper.Stats.transform.position };
                foreach (var e in Enemy.All) points.Add(e.transform.position);
                foreach (var p in points)
                    Assert.IsTrue(Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out _, 4f), $"{id}: {p} 아래에 바닥이 있어야 한다");
            }
        }

        [UnityTest]
        public IEnumerator EveryMap_IsEnclosed_OnAllFourSides()
        {
            foreach (var (id, _) in Maps)
            {
                yield return FieldHelper.Open(id);
                var o = new Vector3(0, 1.5f, -2f);
                foreach (var dir in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                    Assert.IsTrue(Physics.Raycast(o, dir, out _, 80f), $"{id}: {dir} 방향이 막혀 있어야 한다");
            }
        }

        [UnityTest]
        public IEnumerator EveryMap_SpawnsAtLeftEnd()
        {
            foreach (var (id, _) in Maps)
            {
                yield return FieldHelper.Open(id);
                Assert.Less(FieldHelper.Stats.transform.position.x, -30f, $"{id}: 왼쪽 끝에서 시작해야 한다");
            }
        }

        [UnityTest]
        public IEnumerator Plateau_Steps_AreWithinJumpHeight_AndCairnIsSolid()
        {
            yield return FieldHelper.Open("plateau");
            float jump = FieldHelper.Stats.GetComponent<PlayerController>().jumpHeight - 0.3f;
            var T = (Func<string, float>)FieldHelper.TopOf;
            Assert.LessOrEqual(T("Step1"), jump);
            Assert.LessOrEqual(T("Step2") - T("Step1"), jump);
            Assert.LessOrEqual(T("PlatformL"), jump);
            Assert.LessOrEqual(T("PlatformR1"), jump);
            Assert.LessOrEqual(T("PlatformR2") - T("PlatformR1"), jump, "2단 고지의 높이 차도 점프 범위 안이어야 한다");
            Assert.IsTrue(Physics.Raycast(new Vector3(0, 2f, 3f), Vector3.forward, out var hit, 10f));
            StringAssert.Contains("Cairn", hit.collider.name);
        }

        [UnityTest]
        public IEnumerator Forest_Steps_AreWithinJumpHeight_AndHollowTrunkIsSolid()
        {
            yield return FieldHelper.Open("forest");
            float jump = FieldHelper.Stats.GetComponent<PlayerController>().jumpHeight - 0.3f;
            var T = (Func<string, float>)FieldHelper.TopOf;
            Assert.LessOrEqual(T("Stump1"), jump);
            Assert.LessOrEqual(T("Stump2") - T("Stump1"), jump);
            Assert.LessOrEqual(T("LogPlatform"), jump);
            Assert.LessOrEqual(T("StumpHill1"), jump);
            Assert.LessOrEqual(T("StumpHill2") - T("StumpHill1"), jump);
            Assert.LessOrEqual(T("MossLedge"), jump);
            Assert.IsTrue(Physics.Raycast(new Vector3(-1.6f, 2f, 3f), Vector3.forward, out var hit, 10f));
            StringAssert.Contains("HollowTrunk", hit.collider.name);
        }

        [UnityTest]
        public IEnumerator Atmosphere_FollowsTheMapTheme()
        {
            yield return FieldHelper.Open("forest");
            Assert.IsTrue(RenderSettings.fog, "숲은 안개가 있어야 한다");
            Assert.AreEqual(CameraClearFlags.SolidColor, Camera.main.clearFlags);
            var forestSky = (Color32)Camera.main.backgroundColor;
            FieldHelper.Loader.Load("plateau"); yield return null;
            Assert.IsTrue(RenderSettings.fog, "페리온은 옅은 흙먼지 안개가 있다");
            Assert.AreNotEqual(forestSky, (Color32)Camera.main.backgroundColor, "맵마다 하늘 색이 달라야 한다");
        }

        [UnityTest]
        public IEnumerator Screenshots_Maps()
        {
            string dir = Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("FANTASY_SHOT_DIR 이 없어 건너뜀");
            Directory.CreateDirectory(dir);
            foreach (var id in new[] { "forest", "plateau", "henesys", "kerning", "lith", "swamp", "sleepywood", "anthill", "temple", "s01", "s02", "s03", "s04", "s05", "s06", "s07", "s08", "s09", "s10", "s11", "s12", "e01", "e02", "e03", "e04", "e05", "e06", "e07", "e08", "e09", "e10", "e11", "e12", "e13", "e14", "e15", "e16", "n01", "n02", "n03", "n04", "n05", "n06", "n07", "n08", "n09", "n10", "n11", "n12", "n13", "n14", "n15", "n16", "n17", "n18", "n19", "w01", "w02", "w03", "w04", "w05", "w06", "w07", "w08", "w09", "w10", "w11", "w12", "w13", "w14", "w15", "w16", "w17", "r01", "r02", "r03", "r04", "r05", "r06", "r07", "r08", "r09", "r10", "r11", "m01", "m02", "m03", "m04", "m05", "m06", "m07", "m08", "m09", "m10", "m11", "m12", "m13", "m14", "m15", "m16" })
            {
                yield return FieldHelper.Open(id);
                var stats = FieldHelper.Stats; stats.StartNew("warrior");
                foreach (var (name, x, z) in new[] { ("spawn", -38f, 0f), ("middle", 0f, -1f), ("right", 38f, -2f) })
                {
                    FieldHelper.Teleport(stats, new Vector3(x, 1.2f, z));
                    for (int i = 0; i < 8; i++) yield return null;
                    var cam = Camera.main;
                    var rt = new RenderTexture(1920, 1024, 24);
                    cam.targetTexture = rt; cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                    cam.targetTexture = null; RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, $"{id}_{name}.png"), tex.EncodeToPNG());
                }
            }
            Assert.IsTrue(File.Exists(Path.Combine(dir, "forest_spawn.png")));
        }
    }
}

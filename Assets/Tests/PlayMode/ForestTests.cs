using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Player;

namespace Fantasy.Tests
{
    /// <summary>두 번째 맵 '숲'의 구조(바닥·경계·발판 높이·몬스터 배치)를 확인한다.</summary>
    public class ForestTests
    {
        PlayerStats _stats;

        IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Forest");
            yield return null; yield return null;
            _stats = UnityEngine.Object.FindFirstObjectByType<PlayerStats>();
        }

        [UnityTest]
        public IEnumerator Forest_LoadsWithOnePlayerCameraHud_AndMonsters()
        {
            yield return Load();
            Assert.IsNotNull(_stats);
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.None).Length);
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<FollowCamera>());
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<Fantasy.UI.GameHUD>());
            Assert.AreEqual(12, Enemy.All.Count, "슬라임 12마리(세 무리)가 있어야 한다");
        }

        [UnityTest]
        public IEnumerator Forest_EverythingStandsOnGround()
        {
            yield return Load();
            var points = new System.Collections.Generic.List<Vector3> { _stats.transform.position };
            foreach (var e in Enemy.All) points.Add(e.transform.position);
            foreach (var p in points)
                Assert.IsTrue(Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out _, 4f), $"{p} 아래에 바닥이 있어야 한다");
        }

        [UnityTest]
        public IEnumerator Forest_IsEnclosed_OnAllFourSides()
        {
            yield return Load();
            var o = new Vector3(0, 1.5f, -2f);
            foreach (var dir in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                Assert.IsTrue(Physics.Raycast(o, dir, out _, 80f), $"{dir} 방향이 막혀 있어야 한다");
        }

        [UnityTest]
        public IEnumerator Forest_PlatformSteps_AreWithinJumpHeight()
        {
            yield return Load();
            float jump = _stats.GetComponent<PlayerController>().jumpHeight;
            float TopOf(string n) => GameObject.Find(n).GetComponent<Collider>().bounds.max.y;

            Assert.LessOrEqual(TopOf("Stump1"), jump - 0.3f);
            Assert.LessOrEqual(TopOf("Stump2") - TopOf("Stump1"), jump - 0.3f);
            Assert.LessOrEqual(TopOf("LogPlatform"), jump - 0.3f);
            Assert.LessOrEqual(TopOf("StumpHill1"), jump - 0.3f);
            Assert.LessOrEqual(TopOf("StumpHill2") - TopOf("StumpHill1"), jump - 0.3f);
            Assert.LessOrEqual(TopOf("MossLedge"), jump - 0.3f);
        }

        [UnityTest]
        public IEnumerator Forest_SpawnsAtLeftEnd_AndHollowTrunkIsSolid()
        {
            yield return Load();
            Assert.Less(_stats.transform.position.x, -30f);
            Assert.IsTrue(Physics.Raycast(new Vector3(-1.6f, 2f, 3f), Vector3.forward, out var hit, 10f));
            StringAssert.Contains("HollowTrunk", hit.collider.name);
        }

        [UnityTest]
        public IEnumerator Screenshots_Forest()
        {
            string dir = Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("FANTASY_SHOT_DIR 이 없어 건너뜀");
            Directory.CreateDirectory(dir);
            yield return Load();
            _stats.StartNew("warrior");
            var cc = _stats.GetComponent<CharacterController>();

            foreach (var (name, x, z) in new[] { ("spawn", -38f, 0f), ("middle", 0f, -1f), ("right", 38f, -2f) })
            {
                cc.enabled = false; _stats.transform.position = new Vector3(x, 1.2f, z); cc.enabled = true;
                for (int i = 0; i < 8; i++) yield return null;
                var cam = Camera.main;
                var rt = new RenderTexture(1920, 1024, 24);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                cam.targetTexture = null; RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, $"forest_{name}.png"), tex.EncodeToPNG());
            }
            Assert.IsTrue(File.Exists(Path.Combine(dir, "forest_spawn.png")));
        }
    }
}

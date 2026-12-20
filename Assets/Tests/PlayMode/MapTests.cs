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
    /// <summary>첫 맵 '고원'의 구조(바닥·경계·발판 높이·몬스터 배치)를 확인한다.</summary>
    public class MapTests
    {
        PlayerStats _stats;

        IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Plateau");
            yield return null; yield return null;
            _stats = UnityEngine.Object.FindFirstObjectByType<PlayerStats>();
        }

        [UnityTest]
        public IEnumerator Plateau_LoadsWithOnePlayerCameraHud_AndMonsters()
        {
            yield return Load();
            Assert.IsNotNull(_stats, "플레이어가 있어야 한다");
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.None).Length);
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<FollowCamera>());
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<Fantasy.UI.GameHUD>());
            Assert.AreEqual(11, Enemy.All.Count, "슬라임 11마리(세 무리)가 있어야 한다");
        }

        [UnityTest]
        public IEnumerator Plateau_EverythingStandsOnGround()
        {
            yield return Load();
            var points = new System.Collections.Generic.List<Vector3> { _stats.transform.position };
            foreach (var e in Enemy.All) points.Add(e.transform.position);
            foreach (var p in points)
                Assert.IsTrue(Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 4f),
                    $"{p} 아래에 바닥이 있어야 한다");
        }

        [UnityTest]
        public IEnumerator Plateau_IsEnclosed_OnAllFourSides()
        {
            yield return Load();
            Vector3 o = new Vector3(0, 1.5f, 0);
            foreach (var dir in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                Assert.IsTrue(Physics.Raycast(o, dir, out var hit, 70f), $"{dir} 방향이 막혀 있어야 한다");
        }

        [UnityTest]
        public IEnumerator Plateau_PlatformSteps_AreWithinJumpHeight()
        {
            yield return Load();
            float jump = _stats.GetComponent<PlayerController>().jumpHeight;      // 1.6
            float TopOf(string n) { var c = GameObject.Find(n).GetComponent<Collider>(); return c.bounds.max.y; }

            Assert.LessOrEqual(TopOf("Step1"), jump - 0.3f, "첫 디딤돌은 점프로 올라갈 수 있어야 한다");
            Assert.LessOrEqual(TopOf("Step2") - TopOf("Step1"), jump - 0.3f);
            Assert.LessOrEqual(TopOf("PlatformL"), jump - 0.3f);
            Assert.LessOrEqual(TopOf("PlatformR1"), jump - 0.3f);
            Assert.LessOrEqual(TopOf("PlatformR2") - TopOf("PlatformR1"), jump - 0.3f, "2단 고지의 높이 차도 점프 범위 안이어야 한다");
        }

        [UnityTest]
        public IEnumerator Plateau_SpawnsAtLeftEnd_AndCairnIsSolid()
        {
            yield return Load();
            Assert.Less(_stats.transform.position.x, -30f, "왼쪽 끝에서 시작해야 한다");
            Assert.IsTrue(Physics.Raycast(new Vector3(0, 2f, 3f), Vector3.forward, out var hit, 10f), "돌무더기에 충돌체가 있어야 한다");
            StringAssert.Contains("Cairn", hit.collider.name);
        }

        [UnityTest]
        public IEnumerator Screenshots_Plateau()
        {
            string dir = Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("FANTASY_SHOT_DIR 이 없어 건너뜀");
            Directory.CreateDirectory(dir);
            yield return Load();
            _stats.StartNew("warrior");
            var cc = _stats.GetComponent<CharacterController>();

            foreach (var (name, x, z) in new[] { ("spawn", -38f, 0f), ("middle", 0f, 0f), ("right", 28f, -2f) })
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
                File.WriteAllBytes(Path.Combine(dir, $"plateau_{name}.png"), tex.EncodeToPNG());
            }
            Assert.IsTrue(File.Exists(Path.Combine(dir, "plateau_spawn.png")));
        }
    }
}

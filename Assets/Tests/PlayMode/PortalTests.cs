using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.Tests
{
    /// <summary>숲 → 고원 포탈과 되돌아오는 포탈, 이동 중 플레이어 데이터 유지를 확인한다.</summary>
    public class PortalTests
    {
        static PlayerStats Stats() => Object.FindFirstObjectByType<PlayerStats>();

        static Portal PortalIn(string name)
        {
            foreach (var p in Object.FindObjectsByType<Portal>(FindObjectsSortMode.None))
                if (p.name == name) return p;
            return null;
        }

        static void Teleport(PlayerStats s, Vector3 pos)
        {
            var cc = s.GetComponent<CharacterController>();
            cc.enabled = false; s.transform.position = pos; cc.enabled = true;
        }

        static IEnumerator WaitForScene(string scene)
        {
            float t = 0;
            while (SceneManager.GetActiveScene().name != scene && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name, $"{scene} 장면으로 넘어가야 한다");
            for (int i = 0; i < 4; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Forest_HasPortalToPlateau_OnRightSide_AndPlateauHasOneBack()
        {
            yield return SceneManager.LoadSceneAsync("Forest"); yield return null; yield return null;
            var toPlateau = PortalIn("Portal_ToPlateau");
            Assert.IsNotNull(toPlateau); Assert.AreEqual("Plateau", toPlateau.targetScene);
            Assert.Greater(toPlateau.transform.position.x, 35f, "숲의 포탈은 오른쪽 끝");
            Assert.IsFalse(toPlateau.Contains(Stats().transform.position), "시작 위치가 포탈 안이면 안 된다");

            yield return SceneManager.LoadSceneAsync("Plateau"); yield return null; yield return null;
            var back = PortalIn("Portal_ToForest");
            Assert.IsNotNull(back); Assert.AreEqual("Forest", back.targetScene);
            Assert.Less(back.transform.position.x, -35f, "고원의 포탈은 왼쪽 끝");
            Assert.IsFalse(back.Contains(Stats().transform.position), "고원 시작 위치가 포탈 안이면 안 된다");
        }

        [UnityTest]
        public IEnumerator Arrival_Points_AreOutsideTheDestinationPortal()
        {
            yield return SceneManager.LoadSceneAsync("Forest"); yield return null; yield return null;
            var toPlateau = PortalIn("Portal_ToPlateau");
            yield return SceneManager.LoadSceneAsync("Plateau"); yield return null; yield return null;
            var back = PortalIn("Portal_ToForest");
            Assert.IsFalse(back.Contains(toPlateau.arrival), "숲에서 온 도착 지점이 고원 포탈과 겹치면 바로 되돌아간다");
            yield return SceneManager.LoadSceneAsync("Forest"); yield return null; yield return null;
            Assert.IsFalse(PortalIn("Portal_ToPlateau").Contains(back.arrival), "고원에서 온 도착 지점이 숲 포탈과 겹치면 안 된다");
        }

        [UnityTest]
        public IEnumerator ForestToPlateau_KeepsClassLevelExpHpMp_AndDoesNotBounceBack()
        {
            yield return SceneManager.LoadSceneAsync("Forest"); yield return null; yield return null;
            var s = Stats();
            s.StartNew("mage");
            s.Level = 7; s.CurExp = 123; s.Hp = 11; s.Mp = 22;
            Teleport(s, PortalIn("Portal_ToPlateau").transform.position + Vector3.up * 1.1f);

            yield return WaitForScene("Plateau");
            var s2 = Stats();
            Assert.IsTrue(s2.Ready, "클래스 선택 없이 바로 플레이할 수 있어야 한다");
            Assert.AreEqual("mage", s2.Class.id);
            Assert.AreEqual(7, s2.Level); Assert.AreEqual(123, s2.CurExp);
            Assert.AreEqual(11, s2.Hp); Assert.GreaterOrEqual(s2.Mp, 22);
            Assert.Less(s2.transform.position.x, -30f, "고원 왼쪽 끝에 도착해야 한다");
            Assert.AreEqual(1, Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.None).Length);

            float t = 0;
            while (t < 2.5f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual("Plateau", SceneManager.GetActiveScene().name, "도착 후 다시 숲으로 튕기면 안 된다");
            Assert.AreEqual(0f, ScreenFader.Alpha, 0.01f, "새 맵에서는 검은 화면이 걷혀 있어야 한다");
        }

        [UnityTest]
        public IEnumerator Transition_FadesToBlackBeforeLeaving_ThenClears()
        {
            yield return SceneManager.LoadSceneAsync("Forest"); yield return null; yield return null;
            var s = Stats(); s.StartNew("warrior");
            Teleport(s, PortalIn("Portal_ToPlateau").transform.position + Vector3.up * 1.1f);
            float t = 0; bool sawDark = false;
            while (SceneManager.GetActiveScene().name != "Plateau" && t < 15f)
            {
                if (ScreenFader.Alpha > 0.3f) sawDark = true;
                t += Time.unscaledDeltaTime; yield return null;
            }
            Assert.IsTrue(sawDark, "맵을 떠나기 전에 화면이 어두워져야 한다");
            Assert.AreEqual("Plateau", SceneManager.GetActiveScene().name);
            t = 0; while (ScreenFader.Alpha > 0.01f && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(0f, ScreenFader.Alpha, 0.01f, "도착 후 화면이 밝아져야 한다");
        }

        [UnityTest]
        public IEnumerator Portal_HasFrame_AndAnimatedParts()
        {
            yield return SceneManager.LoadSceneAsync("Forest"); yield return null; yield return null;
            var p = PortalIn("Portal_ToPlateau");
            Assert.IsNotNull(p.swirl); Assert.IsNotNull(p.swirl2);
            Assert.AreEqual(8, p.sparks.Length);
            Assert.IsNotNull(p.transform.Find("PillarL")); Assert.IsNotNull(p.transform.Find("Lintel"));
            Assert.IsNull(p.GetComponentInChildren<Collider>(), "문틀과 장식은 충돌이 없어야 한다(걸리면 안 됨)");
            var before = p.sparks[0].localPosition;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreNotEqual(before, p.sparks[0].localPosition, "빛 알갱이가 움직여야 한다");
        }

        [UnityTest]
        public IEnumerator PlateauToForest_ReturnsToRightEnd_WithSameCharacter()
        {
            yield return SceneManager.LoadSceneAsync("Plateau"); yield return null; yield return null;
            var s = Stats();
            s.StartNew("archer"); s.Level = 3;
            Teleport(s, PortalIn("Portal_ToForest").transform.position + Vector3.up * 1.1f);

            yield return WaitForScene("Forest");
            var s2 = Stats();
            Assert.AreEqual("archer", s2.Class.id); Assert.AreEqual(3, s2.Level);
            Assert.Greater(s2.transform.position.x, 30f, "숲 오른쪽 끝에 도착해야 한다");
        }

        [UnityTest]
        public IEnumerator SavedMap_IsRestoredAcrossScenes_WithLoadSaved()
        {
            SaveSystem_UseTempFile();
            yield return SceneManager.LoadSceneAsync("Plateau"); yield return null; yield return null;
            var s = Stats();
            s.StartNew("thief"); s.Level = 4;
            s.Save();                                              // 고원에서 저장

            yield return SceneManager.LoadSceneAsync("Forest"); yield return null; yield return null;
            Assert.IsTrue(Stats().LoadSaved(), "저장 파일이 있어야 한다");   // 숲에서 불러오면 고원으로 이동
            yield return WaitForScene("Plateau");
            Assert.AreEqual("thief", Stats().Class.id); Assert.AreEqual(4, Stats().Level);
            Fantasy.Data.SaveSystem.PathOverride = null;
        }

        static void SaveSystem_UseTempFile()
            => Fantasy.Data.SaveSystem.PathOverride = System.IO.Path.Combine(Application.temporaryCachePath, "portal_test_save.json");

        [UnityTest]
        public IEnumerator GameStartsInForest_ByBootstrapSetting()
        {
            Assert.AreEqual("Forest", GameBootstrap.GameScene);
            yield return null;
        }
    }
}

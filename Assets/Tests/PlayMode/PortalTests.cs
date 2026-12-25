using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.Tests
{
    /// <summary>숲 ↔ 고원 포탈: 위치·연결, 이동 중 플레이어 데이터 유지, 화면 전환, 저장한 맵으로 불러오기.</summary>
    public class PortalTests
    {
        static PlayerStats Stats => FieldHelper.Stats;

        static IEnumerator WaitForMap(string id)
        {
            float t = 0;
            while (FieldHelper.Loader.CurrentId != id && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(id, FieldHelper.Loader.CurrentId, $"{id} 맵으로 넘어가야 한다");
            for (int i = 0; i < 4; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Forest_HasPortalToPlateau_OnRight_AndPlateauHasOneBack_OnLeft()
        {
            yield return FieldHelper.Open("forest");
            var toPlateau = FieldHelper.PortalIn("Portal_ToPlateau");
            Assert.IsNotNull(toPlateau); Assert.AreEqual("plateau", toPlateau.targetMap);
            Assert.Greater(toPlateau.transform.position.x, 35f);
            Assert.IsFalse(toPlateau.Contains(Stats.transform.position), "시작 위치가 포탈 안이면 안 된다");

            FieldHelper.Loader.Load("plateau"); yield return null; yield return null;
            var back = FieldHelper.PortalIn("Portal_ToForest");
            Assert.IsNotNull(back); Assert.AreEqual("forest", back.targetMap);
            Assert.Less(back.transform.position.x, -35f);
            Assert.IsFalse(back.Contains(Stats.transform.position));
        }

        [UnityTest]
        public IEnumerator Forest_LeftPortal_GoesToHenesys_AndBack()
        {
            yield return FieldHelper.Open("forest");
            var s = Stats; s.StartNew("warrior");
            var toHenesys = FieldHelper.PortalIn("Portal_ToHenesys");
            Assert.IsNotNull(toHenesys); Assert.AreEqual("henesys", toHenesys.targetMap);
            Assert.Less(toHenesys.transform.position.x, -35f, "숲의 왼쪽에 있어야 한다");
            Assert.IsFalse(toHenesys.Contains(s.transform.position), "숲 시작 위치가 포탈 안이면 안 된다");

            yield return new WaitForSeconds(1.1f);
            FieldHelper.Teleport(s, toHenesys.transform.position + Vector3.up * 1.1f);
            yield return WaitForMap("henesys");
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual("henesys", FieldHelper.Loader.CurrentId, "도착 후 다시 튕기면 안 된다");

            FieldHelper.Teleport(s, FieldHelper.PortalIn("Portal_ToForest").transform.position + Vector3.up * 1.1f);
            yield return WaitForMap("forest");
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual("forest", FieldHelper.Loader.CurrentId);
            Assert.Less(s.transform.position.x, -30f, "숲의 왼쪽으로 돌아온다");
        }

        /// <summary>헤네시스에서 엘리니아·페리온·커닝시티를 돌아 제자리로 오고, 거꾸로도 돌아온다.</summary>
        [UnityTest]
        public IEnumerator Towns_FormALoop_InBothDirections()
        {
            yield return FieldHelper.Open("henesys");
            var s = Stats; s.StartNew("warrior");
            foreach (var next in new[] { "forest", "plateau", "kerning", "henesys", "kerning", "plateau", "forest", "henesys" })
                yield return Walk(s, next);
        }

        /// <summary>리스항구에서 남부 초원을 걸어 헤네시스까지 갔다가, 갈림길까지 들르며 돌아온다.</summary>
        [UnityTest]
        public IEnumerator SouthFields_ConnectLithAndHenesys()
        {
            yield return FieldHelper.Open("lith");
            var s = Stats; s.StartNew("warrior"); s.Level = 90;
            foreach (var next in new[] { "s01", "s02", "s03", "s09", "s03", "s04", "s05", "s10", "s05", "s06", "s07", "s11", "s12", "s11", "s07", "s08", "henesys",
                                         "s08", "s07", "s06", "s05", "s04", "s03", "s02", "s01", "lith" })
                yield return Walk(s, next);
        }

        /// <summary>to 로 가는 포탈을 타고, 도착한 자리에서 다시 튕기지 않는지 본다.</summary>
        static IEnumerator Walk(PlayerStats s, string to)
        {
            foreach (var e in Fantasy.Combat.Enemy.All) { e.speed = 0f; e.touchDamage = 0; }
            yield return new WaitForSeconds(1.1f);
            string from = FieldHelper.Loader.CurrentId;
            Portal door = null;
            foreach (var p in Object.FindObjectsByType<Portal>(FindObjectsSortMode.None))
                if (p.isActiveAndEnabled && p.targetMap == to) door = p;
            Assert.IsNotNull(door, $"{from} 에 {to} 로 가는 포탈");
            FieldHelper.Teleport(s, door.transform.position + Vector3.up * 1.1f);
            yield return WaitForMap(to);
            foreach (var e in Fantasy.Combat.Enemy.All) { e.speed = 0f; e.touchDamage = 0; }
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(to, FieldHelper.Loader.CurrentId, "도착하자마자 되돌아가면 안 된다");
        }

        /// <summary>커닝시티에서 늪지대·슬리피우드·개미굴·저주받은 신전까지 갔다가 되돌아온다.</summary>
        [UnityTest]
        public IEnumerator Kerning_LeadsToTheCursedTemple_AndBack()
        {
            yield return FieldHelper.Open("kerning");
            var s = Stats; s.StartNew("warrior"); s.Level = 90;
            foreach (var next in new[] { "swamp", "sleepywood", "anthill", "temple", "anthill", "sleepywood", "swamp", "kerning" })
            {
                foreach (var e in Fantasy.Combat.Enemy.All) { e.speed = 0f; e.touchDamage = 0; }
                yield return new WaitForSeconds(1.1f);
                string from = FieldHelper.Loader.CurrentId;
                Portal door = null;
                foreach (var p in Object.FindObjectsByType<Portal>(FindObjectsSortMode.None))
                    if (p.isActiveAndEnabled && p.targetMap == next) door = p;
                Assert.IsNotNull(door, $"{from} 에 {next} 로 가는 포탈");
                FieldHelper.Teleport(s, door.transform.position + Vector3.up * 1.1f);
                yield return WaitForMap(next);
                yield return new WaitForSeconds(1.2f);
                Assert.AreEqual(next, FieldHelper.Loader.CurrentId, "도착하자마자 되돌아가면 안 된다");
            }
        }

        [UnityTest]
        public IEnumerator Arrival_Points_AreOutsideTheDestinationPortal_AndTargetsExist()
        {
            yield return FieldHelper.Open("forest");
            var toPlateau = FieldHelper.PortalIn("Portal_ToPlateau");
            Assert.IsTrue(MapLoader.Exists(toPlateau.targetMap));
            FieldHelper.Loader.Load("plateau"); yield return null; yield return null;
            var back = FieldHelper.PortalIn("Portal_ToForest");
            Assert.IsTrue(MapLoader.Exists(back.targetMap));
            Assert.IsFalse(back.Contains(toPlateau.arrival), "숲에서 온 도착 지점이 고원 포탈과 겹치면 바로 되돌아간다");
            FieldHelper.Loader.Load("forest"); yield return null; yield return null;
            Assert.IsFalse(FieldHelper.PortalIn("Portal_ToPlateau").Contains(back.arrival), "고원에서 온 도착 지점이 숲 포탈과 겹치면 안 된다");
        }

        [UnityTest]
        public IEnumerator ForestToPlateau_KeepsClassLevelExpHpMp_AndDoesNotBounceBack()
        {
            yield return FieldHelper.Open("forest");
            var s = Stats; s.StartNew("mage");
            s.Level = 7; s.CurExp = 123; s.Hp = 11; s.Mp = 22;
            FieldHelper.Teleport(s, FieldHelper.PortalIn("Portal_ToPlateau").transform.position + Vector3.up * 1.1f);

            yield return WaitForMap("plateau");
            Assert.AreSame(s, Stats, "플레이어는 그대로여야 한다");
            Assert.IsTrue(s.Ready, "클래스 선택 없이 바로 플레이할 수 있어야 한다");
            Assert.AreEqual("mage", s.Class.id); Assert.AreEqual(7, s.Level); Assert.AreEqual(123, s.CurExp);
            Assert.AreEqual(11, s.Hp); Assert.GreaterOrEqual(s.Mp, 22);
            Assert.Less(s.transform.position.x, -30f, "고원 왼쪽 끝에 도착해야 한다");

            float t = 0;
            while (t < 2.5f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual("plateau", FieldHelper.Loader.CurrentId, "도착 후 다시 숲으로 튕기면 안 된다");
            Assert.AreEqual(0f, ScreenFader.Alpha, 0.01f, "새 맵에서는 검은 화면이 걷혀 있어야 한다");
        }

        [UnityTest]
        public IEnumerator PlateauToForest_ReturnsToRightEnd_WithSameCharacter()
        {
            yield return FieldHelper.Open("plateau");
            var s = Stats; s.StartNew("archer"); s.Level = 3;
            FieldHelper.Teleport(s, FieldHelper.PortalIn("Portal_ToForest").transform.position + Vector3.up * 1.1f);

            yield return WaitForMap("forest");
            Assert.AreEqual("archer", s.Class.id); Assert.AreEqual(3, s.Level);
            Assert.Greater(s.transform.position.x, 30f, "숲 오른쪽 끝에 도착해야 한다");
        }

        [UnityTest]
        public IEnumerator Transition_FadesToBlackBeforeLeaving_ThenClears()
        {
            yield return FieldHelper.Open("forest");
            var s = Stats; s.StartNew("warrior");
            FieldHelper.Teleport(s, FieldHelper.PortalIn("Portal_ToPlateau").transform.position + Vector3.up * 1.1f);
            float t = 0; bool sawDark = false;
            while (FieldHelper.Loader.CurrentId != "plateau" && t < 15f)
            {
                if (ScreenFader.Alpha > 0.3f) sawDark = true;
                t += Time.unscaledDeltaTime; yield return null;
            }
            Assert.IsTrue(sawDark, "맵을 바꾸기 전에 화면이 어두워져야 한다");
            Assert.AreEqual("plateau", FieldHelper.Loader.CurrentId);
            t = 0; while (ScreenFader.Alpha > 0.01f && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(0f, ScreenFader.Alpha, 0.01f, "도착 후 화면이 밝아져야 한다");
        }

        [UnityTest]
        public IEnumerator Portal_HasFrame_AndAnimatedParts_WithoutColliders()
        {
            yield return FieldHelper.Open("forest");
            var p = FieldHelper.PortalIn("Portal_ToPlateau");
            Assert.IsNotNull(p.swirl); Assert.IsNotNull(p.swirl2);
            Assert.AreEqual(8, p.sparks.Length);
            Assert.IsNotNull(p.transform.Find("PillarL")); Assert.IsNotNull(p.transform.Find("Lintel"));
            Assert.IsNull(p.GetComponentInChildren<Collider>(), "문틀과 장식은 충돌이 없어야 한다");
            var before = p.sparks[0].localPosition;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreNotEqual(before, p.sparks[0].localPosition, "빛 알갱이가 움직여야 한다");
        }

        [UnityTest]
        public IEnumerator SavedMap_IsRestored_WithLoadSaved()
        {
            Fantasy.Data.SaveSystem.PathOverride = System.IO.Path.Combine(Application.temporaryCachePath, "portal_test_save.json");
            yield return FieldHelper.Open("plateau");
            var s = Stats; s.StartNew("thief"); s.Level = 4;
            s.Save();                                              // 고원에서 저장
            Assert.AreEqual("plateau", Fantasy.Data.SaveSystem.Load().mapId);

            FieldHelper.Loader.Load("forest"); yield return null; yield return null;
            s.Level = 1;
            Assert.IsTrue(s.LoadSaved(), "저장 파일이 있어야 한다");   // 숲에서 불러오면 고원으로 이동
            yield return WaitForMap("plateau");
            Assert.AreEqual("thief", s.Class.id); Assert.AreEqual(4, s.Level);
            Fantasy.Data.SaveSystem.PathOverride = null;
        }
    }
}

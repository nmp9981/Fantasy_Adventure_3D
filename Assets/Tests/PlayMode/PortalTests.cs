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
        public IEnumerator Kerning_HasPortalToHenesys_OnRight_AndHenesysHasOneBack_OnLeft()
        {
            yield return FieldHelper.Open("kerning");
            var toPlateau = FieldHelper.PortalIn("Portal_ToHenesys");
            Assert.IsNotNull(toPlateau); Assert.AreEqual("henesys", toPlateau.targetMap);
            Assert.Greater(toPlateau.transform.position.x, 35f);
            Assert.IsFalse(toPlateau.Contains(Stats.transform.position), "시작 위치가 포탈 안이면 안 된다");

            FieldHelper.Loader.Load("henesys"); yield return null; yield return null;
            var back = FieldHelper.PortalIn("Portal_ToKerning");
            Assert.IsNotNull(back); Assert.AreEqual("kerning", back.targetMap);
            Assert.Less(back.transform.position.x, -35f);
            Assert.IsFalse(back.Contains(Stats.transform.position));
        }

        /// <summary>커닝시티-헤네시스는 직통 포탈이다(나머지 마을 사이는 사냥터).</summary>
        [UnityTest]
        public IEnumerator Towns_AreLinked_InBothDirections()
        {
            yield return FieldHelper.Open("kerning");
            var s = Stats; s.StartNew("warrior"); s.Level = 90;
            foreach (var next in new[] { "henesys", "kerning" })
                yield return Walk(s, next);
        }

        /// <summary>커닝시티에서 서부 길을 지나 리스항구까지 갔다가, 갈림길까지 들르며 돌아온다.</summary>
        [UnityTest]
        public IEnumerator WestRoad_ConnectsKerningAndLith()
        {
            yield return FieldHelper.Open("kerning");
            var s = Stats; s.StartNew("warrior"); s.Level = 90;
            foreach (var next in new[] { "r01", "r02", "r09", "r02", "r03", "r10", "r03", "r04", "r05", "r06", "r11", "r06", "r07", "r08", "lith",
                                         "r08", "r07", "r06", "r05", "r04", "r03", "r02", "r01", "kerning" })
            {
                s.Hp = s.MaxHp;
                yield return Walk(s, next);
            }
        }

        /// <summary>페리온에서 북서 고원을 지나 커닝시티까지 갔다가, 갈림길까지 들르며 돌아온다.</summary>
        [UnityTest]
        public IEnumerator NorthwestFields_ConnectPerionAndKerning()
        {
            yield return FieldHelper.Open("plateau");
            var s = Stats; s.StartNew("warrior"); s.Level = 90;
            foreach (var next in new[] { "w01", "w02", "w12", "w02", "w03", "w04", "w05", "w13", "w14", "w15", "w14", "w13", "w05", "w06", "w16", "w06",
                                         "w07", "w08", "w09", "w10", "w17", "w10", "w11", "kerning",
                                         "w11", "w10", "w09", "w08", "w07", "w06", "w05", "w04", "w03", "w02", "w01", "plateau" })
            {
                s.Hp = s.MaxHp;
                yield return Walk(s, next);
            }
        }

        /// <summary>엘리니아에서 동북 산길을 지나 페리온까지 갔다가, 갈림길까지 들르며 돌아온다.</summary>
        [UnityTest]
        public IEnumerator NortheastFields_ConnectElliniaAndPerion()
        {
            yield return FieldHelper.Open("forest");
            var s = Stats; s.StartNew("warrior"); s.Level = 90;
            foreach (var next in new[] { "n01", "n02", "n13", "n02", "n03", "n04", "n05", "n14", "n15", "n14", "n05", "n06", "n07", "n08", "n16", "n08",
                                         "n09", "n10", "n11", "n17", "n18", "n19", "n18", "n17", "n11", "n12", "plateau",
                                         "n12", "n11", "n10", "n09", "n08", "n07", "n06", "n05", "n04", "n03", "n02", "n01", "forest" })
            {
                s.Hp = s.MaxHp;
                yield return Walk(s, next);
            }
        }

        /// <summary>헤네시스에서 동남 숲을 지나 엘리니아까지 갔다가, 갈림길까지 들르며 돌아온다.</summary>
        [UnityTest]
        public IEnumerator SoutheastFields_ConnectHenesysAndEllinia()
        {
            yield return FieldHelper.Open("henesys");
            var s = Stats; s.StartNew("warrior"); s.Level = 90;
            foreach (var next in new[] { "e01", "e02", "e10", "e02", "e03", "e04", "e11", "e12", "e11", "e04", "e05", "e06", "e13", "e06",
                                         "e07", "e08", "e14", "e15", "e14", "e08", "e09", "e16", "e09", "forest",
                                         "e09", "e08", "e07", "e06", "e05", "e04", "e03", "e02", "e01", "henesys" })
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

        /// <summary>커닝시티에서 늪·던전을 지나 저주받은 신전까지 갈림길을 들르며 갔다가 되돌아온다.</summary>
        [UnityTest]
        public IEnumerator Kerning_LeadsToTheCursedTemple_AndBack()
        {
            yield return FieldHelper.Open("kerning");
            var s = Stats; s.StartNew("warrior"); s.Level = 90;
            foreach (var next in new[] { "swamp", "m01", "m10", "m01", "m02", "m11", "m12", "m11", "m02", "m03", "sleepywood", "m04", "m13", "m04", "anthill",
                                         "m05", "m14", "m05", "m06", "m15", "m06", "m07", "m08", "m09", "m16", "m09", "temple",
                                         "m09", "m08", "m07", "m06", "m05", "anthill", "m04", "sleepywood", "m03", "m02", "m01", "swamp", "kerning" })
            {
                s.Hp = s.MaxHp;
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
            yield return FieldHelper.Open("kerning");
            var toPlateau = FieldHelper.PortalIn("Portal_ToHenesys");
            Assert.IsTrue(MapLoader.Exists(toPlateau.targetMap));
            FieldHelper.Loader.Load("henesys"); yield return null; yield return null;
            var back = FieldHelper.PortalIn("Portal_ToKerning");
            Assert.IsTrue(MapLoader.Exists(back.targetMap));
            Assert.IsFalse(back.Contains(toPlateau.arrival), "커닝시티에서 온 도착 지점이 헤네시스 포탈과 겹치면 바로 되돌아간다");
            FieldHelper.Loader.Load("kerning"); yield return null; yield return null;
            Assert.IsFalse(FieldHelper.PortalIn("Portal_ToHenesys").Contains(back.arrival), "헤네시스에서 온 도착 지점이 커닝시티 포탈과 겹치면 안 된다");
        }

        [UnityTest]
        public IEnumerator KerningToHenesys_KeepsClassLevelExpHpMp_AndDoesNotBounceBack()
        {
            yield return FieldHelper.Open("kerning");
            var s = Stats; s.StartNew("mage");
            s.Level = 7; s.CurExp = 123; s.Hp = 11; s.Mp = 22;
            FieldHelper.Teleport(s, FieldHelper.PortalIn("Portal_ToHenesys").transform.position + Vector3.up * 1.1f);

            yield return WaitForMap("henesys");
            Assert.AreSame(s, Stats, "플레이어는 그대로여야 한다");
            Assert.IsTrue(s.Ready, "클래스 선택 없이 바로 플레이할 수 있어야 한다");
            Assert.AreEqual("mage", s.Class.id); Assert.AreEqual(7, s.Level); Assert.AreEqual(123, s.CurExp);
            Assert.AreEqual(11, s.Hp); Assert.GreaterOrEqual(s.Mp, 22);
            Assert.Less(s.transform.position.x, -30f, "헤네시스 왼쪽 끝에 도착해야 한다");

            float t = 0;
            while (t < 2.5f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual("henesys", FieldHelper.Loader.CurrentId, "도착 후 다시 커닝시티로 튕기면 안 된다");
            Assert.AreEqual(0f, ScreenFader.Alpha, 0.01f, "새 맵에서는 검은 화면이 걷혀 있어야 한다");
        }

        [UnityTest]
        public IEnumerator HenesysToKerning_ReturnsToRightEnd_WithSameCharacter()
        {
            yield return FieldHelper.Open("henesys");
            var s = Stats; s.StartNew("archer"); s.Level = 3;
            FieldHelper.Teleport(s, FieldHelper.PortalIn("Portal_ToKerning").transform.position + Vector3.up * 1.1f);

            yield return WaitForMap("kerning");
            Assert.AreEqual("archer", s.Class.id); Assert.AreEqual(3, s.Level);
            Assert.Greater(s.transform.position.x, 30f, "커닝시티 오른쪽 끝에 도착해야 한다");
        }

        [UnityTest]
        public IEnumerator Transition_FadesToBlackBeforeLeaving_ThenClears()
        {
            yield return FieldHelper.Open("kerning");
            var s = Stats; s.StartNew("warrior");
            FieldHelper.Teleport(s, FieldHelper.PortalIn("Portal_ToHenesys").transform.position + Vector3.up * 1.1f);
            float t = 0; bool sawDark = false;
            while (FieldHelper.Loader.CurrentId != "henesys" && t < 15f)
            {
                if (ScreenFader.Alpha > 0.3f) sawDark = true;
                t += Time.unscaledDeltaTime; yield return null;
            }
            Assert.IsTrue(sawDark, "맵을 바꾸기 전에 화면이 어두워져야 한다");
            Assert.AreEqual("henesys", FieldHelper.Loader.CurrentId);
            t = 0; while (ScreenFader.Alpha > 0.01f && t < 3f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(0f, ScreenFader.Alpha, 0.01f, "도착 후 화면이 밝아져야 한다");
        }

        [UnityTest]
        public IEnumerator Portal_HasFrame_AndAnimatedParts_WithoutColliders()
        {
            yield return FieldHelper.Open("kerning");
            var p = FieldHelper.PortalIn("Portal_ToHenesys");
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
            System.IO.File.Delete(Fantasy.Data.SaveSystem.PathOverride);
            Fantasy.Data.SaveSystem.Current = -1;
            yield return FieldHelper.Open("henesys");
            var s = Stats; s.StartNew("thief"); s.Level = 4;
            s.Save();                                              // 고원에서 저장
            Assert.AreEqual("henesys", Fantasy.Data.SaveSystem.Load().mapId);

            FieldHelper.Loader.Load("kerning"); yield return null; yield return null;
            s.Level = 1;
            Assert.IsTrue(s.LoadSaved(), "저장 파일이 있어야 한다");   // 숲에서 불러오면 고원으로 이동
            yield return WaitForMap("henesys");
            Assert.AreEqual("thief", s.Class.id); Assert.AreEqual(4, s.Level);
            Fantasy.Data.SaveSystem.PathOverride = null;
        }
    }
}

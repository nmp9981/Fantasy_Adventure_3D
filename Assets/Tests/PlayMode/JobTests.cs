using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.UI;
using Fantasy.World;

namespace Fantasy.Tests
{
    public class JobTests
    {
        GameObject _go, _loader, _map;
        PlayerStats _s;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("JobPlayer");
            _go.AddComponent<CharacterController>();
            _go.AddComponent<HumanoidModel>();
            _s = _go.AddComponent<PlayerStats>();
            yield return null;
            _s.StartNew(_s.Db.startClass);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            if (_map != null) Object.DestroyImmediate(_map);
            if (_loader != null) Object.DestroyImmediate(_loader);
        }

        [Test]
        public void Beginner_HasNoSkills_AndCannotAdvanceBeforeItsLevel()
        {
            Assert.AreEqual("초보자", _s.JobName);
            Assert.AreEqual(0, _s.Class.skills.Count);
            Assert.AreEqual("sword1h", _s.WeaponKind);
            _s.Level = 7;
            Assert.IsFalse(_s.CanAdvance);
            Assert.IsFalse(_s.AdvanceFirst("mage"));
            _s.Level = 9;
            foreach (var id in new[] { "warrior", "archer", "thief" }) Assert.IsFalse(_s.AdvanceFirst(id), id);
        }

        [Test]
        public void FirstAndSecondJob_ChangeNameWeaponAndSave()
        {
            _s.Level = 8;
            Assert.IsTrue(_s.AddStat("STR"));
            Assert.IsFalse(_s.AdvanceSecond("fighter"), "1차 전직이 먼저");
            Assert.IsTrue(_s.AdvanceFirst("mage"));
            Assert.AreEqual("매지션", _s.JobName);
            Assert.AreEqual("wand", _s.WeaponKind);
            Assert.AreEqual(2, _s.Skills.Count);
            Assert.AreEqual(0, _s.AbilityPoints, "남는 포인트는 모두 주스탯에 들어간다");
            // Lv.8: 시작 합 25 + 포인트 35 = 60. 주 INT 44, 부 LUK 8, 나머지 4.
            CollectionAssert.AreEqual(new[] { 4, 4, 44, 8 }, new[] { _s.Stats.str, _s.Stats.dex, _s.Stats.intel, _s.Stats.luk });
            Assert.IsFalse(_s.Bag.Count > 0 && _s.Bag[0].classId == "beginner");
            Assert.IsFalse(_s.AdvanceFirst("thief"), "1차 직업은 바꿀 수 없다");

            _s.Level = 29;
            Assert.IsFalse(_s.AdvanceSecond("cleric"));
            _s.Level = 30;
            Assert.IsFalse(_s.AdvanceSecond("fighter"), "다른 직업의 세부 직업은 고를 수 없다");
            Assert.IsTrue(_s.AdvanceSecond("cleric"));
            Assert.AreEqual("클레릭", _s.JobName);
            Assert.IsFalse(_s.CanAdvance);

            var save = _s.ToSave();
            _s.StartNew("warrior");
            Assert.AreEqual("검사", _s.JobName);
            _s.ApplySave(save);
            Assert.AreEqual("클레릭", _s.JobName);
            Assert.AreEqual(2, _s.Tier);
        }

        [Test]
        public void StartStats_AndFirstJobStats_ForEveryClass()
        {
            int[] Stats() => new[] { _s.Stats.str, _s.Stats.dex, _s.Stats.intel, _s.Stats.luk };
            CollectionAssert.AreEqual(new[] { 12, 5, 4, 4 }, Stats(), "시작 STR, DEX, INT, LUK");
            foreach (var (id, expected) in new[]
            {
                ("warrior", new[] { 54, 8, 4, 4 }), ("mage", new[] { 4, 4, 54, 8 }),
                ("archer", new[] { 8, 54, 4, 4 }), ("thief", new[] { 4, 8, 4, 54 }),
            })
            {
                _s.StartNew(_s.Db.startClass);
                _s.Level = 10;
                Assert.IsTrue(_s.AdvanceFirst(id));
                CollectionAssert.AreEqual(expected, Stats(), id);
            }
        }

        [Test]
        public void JobNames_MatchTheDesign()
        {
            string Jobs(string id) => string.Join("/", _s.Db.Find(id).jobs.ConvertAll(j => j.name));
            Assert.AreEqual("파이터/페이지/스피어맨", Jobs("warrior"));
            Assert.AreEqual("위자드(불,독)/위자드(냉기,번개)/클레릭", Jobs("mage"));
            CollectionAssert.AreEquivalent(new[] { "헌터", "사수" }, _s.Db.Find("archer").jobs.ConvertAll(j => j.name));
            CollectionAssert.AreEquivalent(new[] { "시프", "어쌔신" }, _s.Db.Find("thief").jobs.ConvertAll(j => j.name));
        }

        [UnityTest]
        public IEnumerator NewCharacter_StartsInLithHarbor_AndJobMasterTeaches()
        {
            _loader = new GameObject("JobLoader");
            var loader = _loader.AddComponent<MapLoader>();
            loader.startMap = "henesys";
            yield return null;
            _s.CreateCharacter("새싹");
            _map = loader.Root.gameObject;
            yield return null;
            Assert.AreEqual("lith", loader.CurrentId);
            Assert.AreEqual("초보자", _s.JobName);
            var master = QuestNpc.All.Find(n => n.jobMaster);
            Assert.IsNotNull(master, "리스항구에 전직관이 있다");

            Assert.AreEqual(8, _s.Level, "새 캐릭터는 Lv.8 로 시작한다");
            Assert.AreEqual(35, _s.AbilityPoints, "Lv.8 까지의 능력치 포인트");
            Assert.AreEqual(_s.MaxHp, _s.Hp);

            // 전직관은 몸을 한 번 클릭하면 대화창이 열린다.
            var camera = new GameObject("JobCamera", typeof(Camera)) { tag = "MainCamera" };
            camera.transform.position = master.transform.position + new Vector3(0f, 1f, -8f);
            var hud = camera.AddComponent<GameHUD>();
            yield return null;
            var cam = Camera.main;
            Assert.IsFalse(hud.JobMasterAt(Vector2.zero), "전직관이 없는 곳");
            Assert.IsTrue(hud.JobMasterAt(cam.WorldToScreenPoint(master.transform.position)));
            Assert.IsInstanceOf<JobDialog>(hud.Talk);
            hud.CloseTalk();
            Object.DestroyImmediate(camera);

            _s.Level = 7;
            var early = new JobDialog(master, _s);
            Assert.AreEqual(0, early.Choices.Count);
            StringAssert.Contains("Lv.10", early.Words);
            StringAssert.Contains("Lv.8", early.Words);
            early.Close();

            _s.Level = 8;
            var magicOnly = new JobDialog(master, _s);
            Assert.AreEqual(1, magicOnly.Choices.Count);
            Assert.AreEqual("mage", magicOnly.Choices[0].Id);
            magicOnly.Close();

            _s.Level = 10;
            var talk = new JobDialog(master, _s);
            Assert.AreEqual(4, talk.Choices.Count);
            Assert.IsFalse(talk.Confirm(), "고르기 전에는 전직하지 않는다");
            talk.Pick(0);
            StringAssert.Contains("검사", talk.Words);
            Assert.IsTrue(talk.Confirm());
            talk.Close();
            Assert.AreEqual("검사", _s.JobName);

            _s.Level = 30;
            var second = new JobDialog(master, _s);
            Assert.AreEqual(3, second.Choices.Count);
            second.Close();
        }
    }
}

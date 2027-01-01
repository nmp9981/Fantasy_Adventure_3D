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
            Assert.AreEqual(2, _s.Skills.FindAll(k => !k.HasTable).Count);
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

        // 레벨을 하나 올리고 늘어난 (HP, MP) 를 돌려준다.
        (int hp, int mp) Gain(System.Action action)
        {
            int hp = _s.MaxHp, mp = _s.MaxMp;
            action();
            return (_s.MaxHp - hp, _s.MaxMp - mp);
        }

        [TestCase("warrior", "fighter", 0f, 200, 0, 24, 4, true, 300, 0)]
        [TestCase("warrior", "fighter", 0.9999f, 250, 0, 28, 6, true, 360, 0)]
        [TestCase("warrior", "page", 0f, 200, 0, 24, 4, true, 110, 100)]
        [TestCase("warrior", "spearman", 0.9999f, 250, 0, 28, 6, true, 150, 0)]
        [TestCase("mage", "cleric", 0f, 0, 110, 10, 22, true, 0, 300)]
        [TestCase("mage", "cleric", 0.9999f, 0, 150, 14, 24, true, 0, 340)]
        [TestCase("archer", "hunter", 0f, 100, 30, 20, 14, true, 300, 150)]
        [TestCase("thief", "assassin", 0.9999f, 150, 50, 24, 16, true, 340, 200)]
        public void HpAndMp_GrowByTheJobRules(string job, string second, float roll, int firstHp, int firstMp,
            int levelHp, int levelMp, bool intBonus, int secondHp, int secondMp)
        {
            var keep = Fantasy.Combat.CombatRules.Roll;
            try
            {
                Fantasy.Combat.CombatRules.Roll = () => roll;
                int low = roll < 0.5f ? 1 : 0;
                _s.StartNew(_s.Db.startClass);
                int level = _s.Db.FirstJobLevel(_s.Db.Find(job));
                var beginner = Gain(() => { _s.Level = level - 1; _s.AddExp(_s.Exp.NeedFor(level - 1)); });
                Assert.AreEqual((level - 1) * (low == 1 ? 12 : 16), beginner.hp, "초보자 HP");
                Assert.AreEqual((level - 1) * (low == 1 ? 10 : 12), beginner.mp, "초보자 MP");

                Assert.AreEqual((firstHp, firstMp), Gain(() => Assert.IsTrue(_s.AdvanceFirst(job))), "1차 전직");
                var up = Gain(() => _s.AddExp(_s.Exp.NeedFor(_s.Level)));
                Assert.AreEqual(levelHp, up.hp, "레벨업 HP");
                Assert.AreEqual(levelMp + (intBonus ? _s.Stats.intel / 10 : 0), up.mp, "레벨업 MP");

                _s.Level = _s.Db.secondJobLevel - 1;
                _s.AddExp(_s.Exp.NeedFor(_s.Level));
                Assert.AreEqual((secondHp, secondMp), Gain(() => Assert.IsTrue(_s.AdvanceSecond(second))), "2차 전직");

                int hp = _s.MaxHp, mp = _s.MaxMp;
                var save = _s.ToSave();
                _s.StartNew(_s.Db.startClass);
                _s.ApplySave(save);
                Assert.AreEqual((hp, mp), (_s.MaxHp, _s.MaxMp), "저장한 HP·MP 는 다시 뽑지 않는다");
                save.grownLevel = 0; save.hpGain = 0; save.mpGain = 0;          // 예전 저장
                _s.ApplySave(save);
                Assert.Greater(_s.MaxHp, _s.Db.Find(_s.Db.startClass).baseStats.hp + 29 * 10, "예전 저장은 지나온 레벨만큼 다시 채운다");
            }
            finally { Fantasy.Combat.CombatRules.Roll = keep; }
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

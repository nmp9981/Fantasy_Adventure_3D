using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Data;
using Fantasy.Player;
using Fantasy.UI;

namespace Fantasy.Tests
{
    public class CharacterSelectTests
    {
        static string Path_ => Path.Combine(Application.temporaryCachePath, "select_test_save.json");
        GameObject _go;
        PlayerStats _s;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SaveSystem.PathOverride = Path_;
            SaveSystem.Current = -1;
            foreach (var f in new[] { Path_, Path_ + ".v1.bak", Path_ + ".broken" }) File.Delete(f);
            _go = new GameObject("SelectPlayer");
            _go.AddComponent<CharacterController>();
            _go.AddComponent<HumanoidModel>();
            _s = _go.AddComponent<PlayerStats>();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            SaveSystem.PathOverride = null;
            SaveSystem.Current = -1;
        }

        void Make(string job, string name)
        {
            SaveSystem.Current = -1;
            _s.StartNew(job, name);
            Assert.IsTrue(_s.Save());
        }

        [Test]
        public void Characters_AreKeptSeparately_AndCanBeDeleted()
        {
            Make("warrior", "가"); Make("mage", "나"); Make("thief", "다");
            CollectionAssert.AreEqual(new[] { "가", "나", "다" }, SaveSystem.LoadAll().ConvertAll(c => c.name));

            var select = new CharacterSelect(_s);
            select.Select(1);
            Assert.IsTrue(select.Enter());
            Assert.AreEqual(("나", "매지션"), (_s.CharacterName, _s.JobName));
            _s.AddMeso(500);
            _s.Save();
            Assert.AreEqual(3, SaveSystem.LoadAll().Count, "저장은 고른 캐릭터의 자리에 한다");
            Assert.AreEqual(500, SaveSystem.LoadAll()[1].meso);
            Assert.AreEqual(0, SaveSystem.LoadAll()[0].meso);

            select = new CharacterSelect(_s);
            select.Select(1);
            select.Delete();
            Assert.AreEqual(3, select.Count, "묻기 전에는 지우지 않는다");
            Assert.IsTrue(select.AskDelete());
            select.Delete();
            CollectionAssert.AreEqual(new[] { "가", "다" }, SaveSystem.LoadAll().ConvertAll(c => c.name));
            Assert.AreEqual(1, select.Selected);
        }

        [Test]
        public void Slots_AreLimited_AndCreateStartsANewCharacter()
        {
            var select = new CharacterSelect(_s);
            Assert.AreEqual(-1, select.Selected);
            Assert.IsFalse(select.Enter());
            Assert.IsFalse(select.AskDelete());
            Assert.IsTrue(select.AskCreate());
            select.Create("새싹");
            Assert.AreEqual((8, "초보자"), (_s.Level, _s.JobName));
            Assert.AreEqual("새싹", SaveSystem.LoadAll()[0].name);

            for (int i = 1; i < SaveSystem.MaxCharacters; i++) Make("warrior", "c" + i);
            Assert.IsFalse(new CharacterSelect(_s).AskCreate());
            SaveSystem.Current = -1;
            Assert.IsFalse(_s.Save(), "자리가 없으면 덮어쓰지 않는다");
            Assert.AreEqual("새싹", SaveSystem.LoadAll()[0].name);
        }

        [UnityTest]
        public IEnumerator LeaveButton_Saves_AndReturnsToSelect_WithThatCharacter()
        {
            Make("warrior", "먼저");
            yield return FieldHelper.Open("lith");
            var hud = Object.FindFirstObjectByType<GameHUD>();
            SaveSystem.Current = -1;
            FieldHelper.Stats.StartNew("mage", "나중");
            Assert.IsTrue(FieldHelper.Stats.Save());
            FieldHelper.Stats.AddMeso(700);
            yield return null; yield return null;

            hud.AskLeave();
            hud.CancelLeave();
            Assert.IsFalse(hud.LeaveAsking);
            Assert.AreEqual(0, SaveSystem.LoadAll()[1].meso, "취소하면 저장하지 않는다");
            hud.AskLeave();
            Assert.IsTrue(hud.LeaveToSelect());
            yield return null; yield return null; yield return null;

            Assert.AreEqual(700, SaveSystem.LoadAll()[1].meso);
            var after = Object.FindFirstObjectByType<GameHUD>();
            Assert.IsNotNull(after.Select, "선택창이 떠야 한다");
            Assert.AreEqual(1, after.Select.Selected);
            Assert.IsTrue(after.Select.Enter());
            Assert.AreEqual("나중", FieldHelper.Stats.CharacterName);
        }

        [Test]
        public void PureStats_IgnoreEquipmentAndSkills()
        {
            _s.StartNew("warrior", "순수");
            _s.Level = 3;
            Assert.IsTrue(_s.AddStat("STR"));
            var save = _s.ToSave();
            var pure = CharacterSelect.PureStats(_s.Db, save);
            var start = _s.Db.Find("warrior").Base();
            Assert.AreEqual((start.str + 1, start.dex, start.intel, start.luk), (pure.str, pure.dex, pure.intel, pure.luk));
            Assert.AreEqual("검사", CharacterSelect.JobName(_s.Db, save));
        }

        [Test]
        public void OldSingleSave_BecomesTheFirstCharacter_AndIsBackedUp()
        {
            _s.StartNew("archer", "예전");
            var old = JsonUtility.ToJson(_s.ToSave(), true);
            File.WriteAllText(Path_, old);
            Assert.AreEqual("예전", SaveSystem.LoadAll()[0].name);
            Make("warrior", "새로");
            CollectionAssert.AreEqual(new[] { "예전", "새로" }, SaveSystem.LoadAll().ConvertAll(c => c.name));
            Assert.AreEqual(old, File.ReadAllText(Path_ + ".v1.bak"));
        }
    }
}

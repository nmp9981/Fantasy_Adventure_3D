using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.Tests
{
    public class QuestTests
    {
        GameObject _go;
        PlayerStats _s;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("QuestPlayer");
            _go.AddComponent<CharacterController>();
            _go.AddComponent<HumanoidModel>();
            _s = _go.AddComponent<PlayerStats>();
            yield return null;
            _s.StartNew("warrior");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void Quest_Accept_Kill_Reward_AndUnlockNext()
        {
            var log = _s.Quests;
            var first = log.Db.Find("training_1");
            var second = log.Db.Find("training_2");
            Assert.AreEqual(QuestState.Available, log.StateOf(first));
            Assert.AreEqual(QuestState.Locked, log.StateOf(second));

            log.CountKill("snail");
            Assert.IsTrue(log.Accept(first));
            Assert.AreEqual(0, log.Count(first, 0), "받기 전에 잡은 것은 세지 않는다");
            Assert.IsFalse(log.Accept(first));
            Assert.IsFalse(log.Complete(first), "목표를 채우기 전에는 끝낼 수 없다");

            for (int i = 0; i < 12; i++) log.CountKill("snail");
            log.CountKill("spore");
            Assert.AreEqual(10, log.Count(first, 0));
            Assert.AreEqual(QuestState.Ready, log.StateOf(first));

            Assert.IsTrue(log.Complete(first));
            Assert.AreEqual(1000, _s.Meso);
            Assert.Greater(_s.Level, 1);
            Assert.AreEqual(QuestState.Done, log.StateOf(first));
            Assert.IsFalse(log.Complete(first), "보상은 한 번만 받는다");

            _s.Level = 5;
            Assert.AreEqual(QuestState.Available, log.StateOf(second));
        }

        [Test]
        public void Mark_FollowsQuestState_AndLevel()
        {
            var log = _s.Quests;
            var first = log.Db.Find("training_1");
            Assert.AreEqual("quest_mark_new", log.Mark());
            log.Accept(first);
            Assert.AreEqual("quest_mark_doing", log.Mark());
            for (int i = 0; i < 10; i++) log.CountKill("snail");
            Assert.AreEqual("quest_mark_ready", log.Mark());
            log.Complete(first);
            _s.Level = 4;
            Assert.IsNull(log.Mark(), "제한 레벨보다 낮으면 전구를 띄우지 않는다");
            _s.Level = 5;
            Assert.AreEqual("quest_mark_new", log.Mark());
            foreach (var name in new[] { "quest_mark_ready", "quest_mark_new", "quest_mark_doing" })
                Assert.IsNotNull(Fantasy.UI.ItemUi.Icon(name), name);
        }

        [Test]
        public void Quest_IsSaved_AndClearedOnNewCharacter()
        {
            var first = _s.Quests.Db.Find("training_1");
            _s.Quests.Accept(first);
            _s.Quests.CountKill("snail");
            var json = JsonUtility.ToJson(_s.ToSave());

            _s.StartNew("warrior");
            Assert.AreEqual(QuestState.Available, _s.Quests.StateOf(first));
            _s.ApplySave(JsonUtility.FromJson<Fantasy.Data.PlayerSave>(json));
            Assert.AreEqual(QuestState.Active, _s.Quests.StateOf(first));
            Assert.AreEqual(1, _s.Quests.Count(first, 0));
        }

        [UnityTest]
        public IEnumerator Death_PlacesTombstone_AndMakesGhost_UntilRespawn()
        {
            var ghost = _go.GetComponent<PlayerGhost>();
            var model = _go.transform.Find("Model");
            var normal = model.GetComponentInChildren<Renderer>().sharedMaterial;
            yield return null;
            Assert.IsNull(ghost.Tombstone);

            _s.Hp = 0;
            yield return null;
            yield return null;
            Assert.IsNotNull(ghost.Tombstone);
            Assert.Greater(ghost.Tombstone.GetComponentsInChildren<MeshRenderer>().Length, 5, "3D 묘비");
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                Assert.AreEqual("Fantasy/Ghost", r.sharedMaterial.shader.name);
            Assert.Less(model.position.x, _go.transform.position.x - 0.5f, "묘비 옆에 뜬다");

            _s.Respawn();
            yield return null;
            yield return null;
            Assert.IsNull(ghost.Tombstone);
            Assert.AreEqual(Vector3.zero, model.localPosition);
            Assert.AreSame(normal, model.GetComponentInChildren<Renderer>().sharedMaterial);
        }

        [Test]
        public void EveryGoal_HasAMonsterOnSomeMap()
        {
            var db = _s.Quests.Db;
            foreach (var q in db.quests)
                foreach (var goal in q.goals)
                {
                    bool found = false;
                    foreach (var id in new[] { "s01", "s02", "s03", "s04", "s05", "s06", "s07", "s08", "s09", "s10", "s11", "s12" })
                        foreach (var spawn in JsonUtility.FromJson<MapData>(Resources.Load<TextAsset>("Maps/" + id).text).monsters)
                            found |= spawn.kind == goal.kind;
                    Assert.IsTrue(found, q.id + " " + goal.kind);
                    Assert.AreNotEqual(goal.kind, db.NameOf(goal.kind));
                }
        }
    }
}

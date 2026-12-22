using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Player;

namespace Fantasy.Tests
{
    public class MesoTests
    {
        [TestCase(1, MesoKind.Bronze)]
        [TestCase(49, MesoKind.Bronze)]
        [TestCase(50, MesoKind.Gold)]
        [TestCase(99, MesoKind.Gold)]
        [TestCase(100, MesoKind.Bills)]
        [TestCase(999, MesoKind.Bills)]
        [TestCase(1000, MesoKind.Bag)]
        public void Kind_FollowsAmount(int amount, MesoKind kind) => Assert.AreEqual(kind, MesoModel.KindFor(amount));

        [UnityTest]
        public IEnumerator Monster_Drops_Meso_AndTouchPicksItUp()
        {
            var go = new GameObject("MesoPlayer");
            go.AddComponent<CharacterController>();
            var stats = go.AddComponent<PlayerStats>();
            yield return null;
            stats.StartNew("warrior");
            go.transform.position = new Vector3(200f, 1.1f, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.transform.position = new Vector3(206f, 0.5f, 0f);
            var enemy = body.AddComponent<Enemy>();
            enemy.speed = 0f; enemy.mesoMin = enemy.mesoMax = 77;
            yield return null;

            int before = MesoDrop.All.Count;
            enemy.TakeDamage(9999, stats);
            Assert.AreEqual(before + 1, MesoDrop.All.Count);
            var drop = MesoDrop.All[MesoDrop.All.Count - 1];
            Assert.AreEqual(77, drop.Amount);
            Assert.IsNotNull(drop.transform.Find("MesoModel_Gold"));

            yield return new WaitForSeconds(MesoDrop.PickupDelay + 0.2f);
            Assert.AreEqual(0, stats.Meso, "멀리 있으면 줍지 않는다");

            var cc = go.GetComponent<CharacterController>();
            cc.enabled = false; go.transform.position = new Vector3(drop.transform.position.x - 0.5f, 1.1f, 0f);
            yield return null; yield return null;
            Assert.AreEqual(77, stats.Meso);
            Assert.AreEqual(before, MesoDrop.All.Count);

            var save = stats.ToSave();
            stats.StartNew("warrior");
            Assert.AreEqual(0, stats.Meso);
            cc.enabled = true;
            stats.ApplySave(save);
            Assert.AreEqual(77, stats.Meso);

            Object.Destroy(body);
            Object.Destroy(go);
        }
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Player;

namespace Fantasy.Tests
{
    public class SfxTests
    {
        GameObject _go;

        [TearDown]
        public void Cleanup() { if (_go != null) Object.DestroyImmediate(_go); }

        [Test]
        public void EverySkill_HasItsOwnSound()
        {
            _go = new GameObject("Stats");
            var s = _go.AddComponent<PlayerStats>();
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var cls in new[] { "warrior", "mage", "archer", "thief" })
            {
                s.StartNew(cls);
                FieldHelper.Learn(s);
                foreach (var sk in s.Skills) if (!sk.Passive) ids.Add(sk.id);
                foreach (var job in Fantasy.Data.ClassDatabase.Load().Find(cls).jobs) foreach (var sk in job.skills) ids.Add(sk.id);
                foreach (var job in Fantasy.Data.ClassDatabase.Load().Find(cls).jobs) foreach (var sk in job.extras) if (!sk.Passive) ids.Add(sk.id);
            }
            Assert.AreEqual(41, ids.Count);
            foreach (var id in ids) Assert.IsNotNull(Sfx.Clip(id), id + " 효과음이 없다");
            Assert.AreEqual(ids.Count, ids.Select(id => Sfx.Clip(id)).Distinct().Count());
        }

        [UnityTest]
        public IEnumerator CastingASkill_PlaysItsSound()
        {
            _go = new GameObject("Player");
            _go.AddComponent<CharacterController>();
            var s = _go.AddComponent<PlayerStats>();
            var skills = _go.AddComponent<PlayerSkills>();
            s.StartNew("warrior");
            FieldHelper.Learn(s);
            yield return null;
            Assert.IsTrue(skills.TryCast(0));
            Assert.AreEqual("power_strike", Sfx.Last);
        }
    }
}

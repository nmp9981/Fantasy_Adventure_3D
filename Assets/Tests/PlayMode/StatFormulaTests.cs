using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.UI;

namespace Fantasy.Tests
{
    public class StatFormulaTests
    {
        GameObject _go;
        PlayerStats _s;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("FormulaPlayer");
            _go.AddComponent<CharacterController>();
            _go.AddComponent<HumanoidModel>();
            _s = _go.AddComponent<PlayerStats>();
            yield return null;
            _s.StartNew("thief");           // STR 6, DEX 8, INT 4, LUK 13, 가니어 공격력 10
            _s.Level = 10;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void Claw_StatAttack_AndLuckySeven()
        {
            Assert.AreEqual(25, _s.TotalAttack, "가니어 10 + 표창 15");
            Assert.AreEqual((13 * 3.6f + 8 + 6) * 25 / 100f, _s.ClawStatAttack, 0.001f);
            _s.LuckyRange(1.5f, out float min, out float max);
            Assert.AreEqual(2.5f * 13 * 25 * 1.5f / 100f, min, 0.001f);
            Assert.AreEqual(5.0f * 13 * 25 * 1.5f / 100f, max, 0.001f);
            for (int i = 0; i < 50; i++)
                Assert.That(_s.LuckyDamage(1.5f), Is.InRange(Mathf.RoundToInt(min), Mathf.RoundToInt(max)));
        }

        [Test]
        public void DetailValues_FollowTheFormulas()
        {
            var detail = StatWindow.DetailRows(_s);
            Assert.AreEqual(((3 * 6 + 8) / 9).ToString(), detail[1].Value, "물리방어력");
            Assert.AreEqual("4", detail[2].Value, "마력");
            Assert.AreEqual("4", detail[3].Value, "마법방어력");
            Assert.AreEqual("12.9", detail[4].Value, "명중률 (8×8 + 5×13) / 10");
            Assert.AreEqual("6.5", detail[5].Value, "회피율");
            Assert.AreEqual(((6 + 8 + 4 + 13) / 4).ToString(), detail[6].Value, "손재주");
        }
    }
}

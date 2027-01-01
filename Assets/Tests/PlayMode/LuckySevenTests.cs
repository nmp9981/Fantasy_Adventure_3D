using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.Combat;
using Fantasy.UI;

namespace Fantasy.Tests
{
    public class LuckySevenTests
    {
        [UnityTest]
        public IEnumerator ThrowsTwoShuriken_ForFourMp_AndShowsTwoLinesOfDamage()
        {
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            stats.StartNew("thief");
            FieldHelper.Learn(stats);
            yield return null;
            var skills = stats.GetComponent<PlayerSkills>();
            var sk = skills.Get(0);
            Assert.AreEqual("럭키세븐", sk.name);
            Assert.AreEqual("Z", sk.key);
            Assert.AreEqual(1.5f, stats.SkillPower(0), 0.001f);
            Assert.IsNotNull(SkillWindow.Icon(sk.id));

            foreach (var other in Enemy.All.ToArray()) Object.DestroyImmediate(other.gameObject);
            foreach (var old in Object.FindObjectsByType<DamageText>(FindObjectsSortMode.None)) Object.DestroyImmediate(old.gameObject);
            var roll = CombatRules.Roll;
            CombatRules.Roll = () => 0.99f;                 // 빗나감·치명타 없음
            var go = new GameObject("LuckyTarget");
            var e = go.AddComponent<Enemy>(); e.speed = 0f; e.touchDamage = 0; e.maxHp = 100000;
            go.transform.position = stats.transform.position + stats.transform.forward * 4f;
            yield return null;

            int mp = stats.Mp, hp = e.Hp;
            Assert.IsTrue(skills.TryCast(0));
            Assert.AreEqual(mp - 4, stats.Mp);
            var shots = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            Assert.AreEqual(2, shots.Length, "표창 두 개");
            Assert.IsTrue(shots.All(p => p.transform.Find("Blade_Up") != null), "표창 모양");
            // 방어 0, 같은 레벨 이하: 굴림값 0.99 로 최소~최대 사이를 고른다.
            int total = shots.Sum(p => Mathf.RoundToInt(Mathf.Lerp(p.Damage.min, p.Damage.max, 0.99f) * p.Damage.percent));

            yield return new WaitForSeconds(0.45f);
            CombatRules.Roll = roll;
            var texts = Object.FindObjectsByType<DamageText>(FindObjectsSortMode.None);
            Assert.AreEqual(2, texts.Length, "피해 숫자 두 줄");
            Assert.Greater(Mathf.Abs(texts[0].transform.position.y - texts[1].transform.position.y), 0.6f, "위아래로 겹치지 않는다");
            Assert.AreEqual(total, hp - e.Hp);

            // 첫 표창에 쓰러져도 남은 표창은 뒤의 몬스터를 맞히지 않는다.
            var behind = new GameObject("LuckyBehind").AddComponent<Enemy>();
            behind.speed = 0f; behind.touchDamage = 0; behind.maxHp = 100000;
            behind.transform.position = stats.transform.position + stats.transform.forward * 7f;
            e.transform.position = stats.transform.position + stats.transform.forward * 4f;
            yield return new WaitForSeconds(0.6f);
            e.TakeDamage(e.Hp - 1, stats);
            e.transform.position = stats.transform.position + stats.transform.forward * 4f;
            CombatRules.Roll = () => 0.99f;
            Assert.IsTrue(skills.TryCast(0));
            yield return new WaitForSeconds(0.7f);
            CombatRules.Roll = roll;
            Assert.IsTrue(e.Dead);
            Assert.AreEqual(behind.maxHp, behind.Hp, "한 마리만 공격한다");
            Object.DestroyImmediate(behind.gameObject);
            Object.DestroyImmediate(go);
        }
    }
}

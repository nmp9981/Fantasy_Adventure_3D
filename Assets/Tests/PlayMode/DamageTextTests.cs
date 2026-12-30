using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Player;

namespace Fantasy.Tests
{
    public class DamageTextTests
    {
        [TearDown]
        public void Cleanup()
        {
            CombatRules.Roll = CombatRules.DefaultRoll;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go != null) Object.DestroyImmediate(go);
        }

        static PlayerStats MakePlayer()
        {
            var go = new GameObject("TestPlayer");
            go.AddComponent<CharacterController>();
            var s = go.AddComponent<PlayerStats>();
            s.StartNew("warrior");
            return s;
        }

        static Enemy MakeEnemy()
        {
            var go = new GameObject("TestEnemy");
            go.transform.position = new Vector3(0, 0, 2f);
            var e = go.AddComponent<Enemy>();
            e.maxHp = 1000; e.speed = 0f; e.touchDamage = 0;
            return e;
        }

        static DamageText Only()
        {
            var all = Object.FindObjectsByType<DamageText>(FindObjectsSortMode.None);
            Assert.AreEqual(1, all.Length, "숫자가 정확히 하나 떠야 한다");
            return all[0];
        }

        static string Glyphs(DamageText t)
        {
            var s = "";
            foreach (var r in t.GetComponentsInChildren<SpriteRenderer>())
                s += r.sprite.name.Substring(r.sprite.name.LastIndexOf('_') + 1);
            return s;
        }

        [UnityTest]
        public IEnumerator Attack_ShowsDamageDigits_InOrder()
        {
            var player = MakePlayer();
            var e = MakeEnemy();
            yield return null;
            CombatRules.Roll = () => 0.99f;
            e.Hit(123, player);
            var t = Only();
            Assert.AreEqual(DamageKind.Normal, t.Kind);
            Assert.AreEqual("123", Glyphs(t));
            Assert.AreEqual(e.maxHp - 123, e.Hp);
        }

        [UnityTest]
        public IEnumerator Critical_UsesCritFont_AndMultiplies()
        {
            var player = MakePlayer();
            var e = MakeEnemy();
            yield return null;
            int n = 0;
            CombatRules.Roll = () => n++ == 0 ? 0.99f : 0f;     // 명중, 치명타
            e.Hit(100, player);
            var t = Only();
            int expected = Mathf.RoundToInt(100 * CombatRules.Values.critMultiplier);
            Assert.AreEqual(DamageKind.Crit, t.Kind);
            Assert.AreEqual(expected.ToString(), Glyphs(t));
            Assert.AreEqual(e.maxHp - expected, e.Hp);
        }

        [UnityTest]
        public IEnumerator Miss_ShowsMiss_AndKeepsEnemyHp()
        {
            var player = MakePlayer();
            var e = MakeEnemy();
            yield return null;
            e.evasion = 100f;                               // 명중률이 모자라게
            CombatRules.Roll = () => 0f;
            e.Hit(100, player);
            Assert.AreEqual(DamageKind.MissAttack, Only().Kind);
            Assert.AreEqual(e.maxHp, e.Hp);
        }

        [UnityTest]
        public IEnumerator PlayerHit_ShowsReducedDamage_Once()
        {
            var player = MakePlayer();
            yield return null;
            CombatRules.Roll = () => 0.99f;
            player.ReceiveAttack(20);
            player.ReceiveAttack(20);                           // 무적 중
            var t = Only();
            Assert.AreEqual(DamageKind.Hurt, t.Kind);
            Assert.AreEqual((player.MaxHp - player.Hp).ToString(), Glyphs(t));
        }

        [UnityTest]
        public IEnumerator PlayerDodge_ShowsMiss_AndKeepsHp()
        {
            var player = MakePlayer();
            yield return null;
            CombatRules.Roll = () => 0f;
            player.ReceiveAttack(20);
            Assert.AreEqual(DamageKind.MissHurt, Only().Kind);
            Assert.AreEqual(player.MaxHp, player.Hp);
        }

        [UnityTest]
        public IEnumerator Text_DisappearsAfterAWhile()
        {
            DamageText.Show(Vector3.zero, 7, DamageKind.Normal);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0, Object.FindObjectsByType<DamageText>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator HurtTexts_AreLoweredByHalfTheirHeight()
        {
            yield return null;
            Assert.AreEqual(5f - 0.75f * 0.5f, DamageText.Show(new Vector3(0, 5f, 0), 1, DamageKind.Hurt).transform.position.y, 0.001f);
            Assert.AreEqual(5f - 0.6f * 0.5f, DamageText.ShowMiss(new Vector3(0, 5f, 0), DamageKind.MissHurt).transform.position.y, 0.001f);
            Assert.AreEqual(5f, DamageText.Show(new Vector3(0, 5f, 0), 1, DamageKind.Normal).transform.position.y, 0.001f);
        }

        [UnityTest]
        public IEnumerator HpBar_AppearsOnHit_AndShowsRemainingRatio()
        {
            var player = MakePlayer();
            var e = MakeEnemy();
            yield return null;
            Assert.IsNull(e.HpBar, "맞기 전에는 HP 바가 없어야 한다");
            e.TakeDamage(250, player);
            Assert.IsTrue(e.HpBar.Visible);
            Assert.AreEqual(0.75f, e.HpBar.Ratio, 0.001f);
            e.TakeDamage(5000, player);
            Assert.IsFalse(e.HpBar.Visible, "쓰러지면 숨겨야 한다");
        }

        [UnityTest]
        public IEnumerator Hit_KnocksBack_AndStunsForAWhile()
        {
            var player = MakePlayer();
            var e = MakeEnemy();
            e.speed = 3f;
            yield return null;
            e.TakeDamage(10, player);
            float z = e.transform.position.z;
            Assert.IsTrue(e.Stunned);
            yield return new WaitForSeconds(CombatRules.Values.knockbackSeconds + 0.05f);
            Assert.Greater(e.transform.position.z, z + 0.2f, "플레이어 반대쪽으로 밀려야 한다");
            yield return new WaitForSeconds(CombatRules.Values.hitStunSeconds);
            Assert.IsFalse(e.Stunned);
        }

        [UnityTest]
        public IEnumerator Death_Shrinks_ThenRespawnRestoresSize()
        {
            var player = MakePlayer();
            var e = MakeEnemy();
            e.respawnDelay = 0.8f;
            yield return null;
            Vector3 scale = e.transform.localScale;
            e.TakeDamage(5000, player);
            yield return new WaitForSeconds(0.4f);
            Assert.Less(e.transform.localScale.magnitude, 0.01f);
            yield return new WaitForSeconds(0.7f);
            Assert.IsFalse(e.Dead);
            Assert.AreEqual(scale, e.transform.localScale);
        }

        [UnityTest]
        public IEnumerator Screenshot_DamageTexts()
        {
            var dir = System.Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("FANTASY_SHOT_DIR 이 없으면 건너뜀");
            yield return FieldHelper.Open("s06");
            yield return new WaitForSeconds(0.5f);
            var p = FieldHelper.Stats.transform.position;
            DamageText.Show(p + new Vector3(2f, 1.3f, 0f), 1234567890, DamageKind.Normal);
            DamageText.Show(p + new Vector3(2f, 2.5f, 0f), 1234567890, DamageKind.Crit);
            DamageText.Show(p + new Vector3(2f, 3.6f, 0f), 1234567890, DamageKind.Hurt);
            DamageText.ShowMiss(p + new Vector3(-3f, 2.5f, 0f), DamageKind.MissAttack);
            DamageText.ShowMiss(p + new Vector3(-3f, 1.3f, 0f), DamageKind.MissHurt);
            int hurt = 0;
            foreach (var enemy in Enemy.All.ToArray())
            {
                if (hurt == 3) break;
                enemy.transform.position = p + new Vector3(-1f + 2.5f * hurt, -0.4f, 1f);
                enemy.speed = 0f;
                enemy.TakeDamage(enemy.maxHp * (hurt + 1) / 4, FieldHelper.Stats);
                hurt++;
            }
            yield return new WaitForSeconds(0.3f);
            var cam = Camera.main;
            var rt = new RenderTexture(1920, 1024, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1024, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1024), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "damage.png"), tex.EncodeToPNG());
        }
    }
}



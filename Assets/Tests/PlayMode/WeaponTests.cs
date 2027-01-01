using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.Combat;

namespace Fantasy.Tests
{
    /// <summary>직업별 무기 장착을 확인한다.</summary>
    public class WeaponTests
    {
        static readonly (string id, string kind, string name)[] Cases =
        {
            ("warrior", "sword1h", "카알 대검"), ("mage", "wand", "우드 완드"),
            ("archer", "bow", "워 보우"), ("thief", "claw", "가니어"),
        };

        [UnityTest]
        public IEnumerator EachClass_HoldsItsWeapon_InRightHand()
        {
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            foreach (var (id, kind, name) in Cases)
            {
                stats.StartNew(id);
                FieldHelper.Learn(stats);
                yield return null;
                var model = stats.GetComponent<HumanoidModel>();
                Assert.AreEqual(name, stats.Class.weapon.name);
                Assert.AreEqual(kind, model.WeaponKind);
                Assert.AreEqual("Arm_R", model.Weapon.parent.name);
                Assert.Greater(model.Weapon.GetComponentsInChildren<Renderer>().Length, 0);
                Assert.AreEqual(1, CountWeapons(stats.transform), "직업을 바꾸면 이전 무기는 없어야 한다");
            }
        }

        [UnityTest]
        public IEnumerator BowBasicAttack_ShootsOneArrow()
        {
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            stats.StartNew("archer");
            FieldHelper.Learn(stats);
            yield return null;
            Assert.IsTrue(stats.GetComponent<PlayerCombat>().TryAttack());
            var shots = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            Assert.AreEqual(1, shots.Length, "한 번 공격에 한 발");
            Assert.IsNotNull(shots[0].transform.Find("Shaft"), "화살 모양이어야 한다");
            Assert.IsNotNull(shots[0].transform.Find("Head"));
        }

        [UnityTest]
        public IEnumerator Claw_ThrowsOneShuriken_WhenEnemyIsNotClose()
        {
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            stats.StartNew("thief");
            FieldHelper.Learn(stats);
            yield return null;
            Assert.IsTrue(stats.GetComponent<PlayerCombat>().TryAttack());
            var shots = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            Assert.AreEqual(1, shots.Length, "한 번 공격에 표창 한 개");
            Assert.IsNotNull(shots[0].transform.Find("Blade_Up"), "표창 모양이어야 한다");
        }

        [UnityTest]
        public IEnumerator Claw_SwingsWithoutThrowing_WhenGapIsSmall()
        {
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            stats.StartNew("thief");
            FieldHelper.Learn(stats);
            foreach (var other in Enemy.All.ToArray()) Object.DestroyImmediate(other.gameObject);
            var roll = CombatRules.Roll;
            CombatRules.Roll = () => 0.99f;                 // 빗나감·치명타 없음
            var go = new GameObject("CloseEnemy");
            var e = go.AddComponent<Enemy>(); e.speed = 0f; e.touchDamage = 0;
            yield return null;
            yield return new WaitForSeconds(0.3f);
            // 틈 0.3m = 중심 거리 0.3 + 플레이어 반지름 + 몬스터 반지름
            float radius = stats.GetComponent<CharacterController>().radius + e.Radius;
            go.transform.position = stats.transform.position + stats.transform.forward * (radius + 0.3f);
            int hp = e.Hp;
            Assert.IsTrue(stats.GetComponent<PlayerCombat>().TryAttack());
            CombatRules.Roll = roll;
            Assert.AreEqual(0, Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).Length, "표창을 던지지 않는다");
            Assert.AreEqual(hp - 1, e.Hp, "피해 = Max(1, 공격력 × 0.05)");
        }

        [UnityTest]
        public IEnumerator Projectile_AimsAtEnemy_OnlyWithin30Degrees()
        {
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            stats.StartNew("archer");
            FieldHelper.Learn(stats);
            foreach (var other in Enemy.All.ToArray()) Object.DestroyImmediate(other.gameObject);
            var go = new GameObject("AimTarget");
            var e = go.AddComponent<Enemy>(); e.speed = 0f; e.touchDamage = 0;
            yield return new WaitForSeconds(0.3f);

            var player = stats.transform;
            Vector3 muzzle = player.position + player.forward * 0.9f;
            foreach (var (angle, aimed) in new[] { (25f, true), (40f, false) })
            {
                go.transform.position = player.position + Quaternion.Euler(0, angle, 0) * player.forward * 8f;
                var shot = Projectile.Spawn(muzzle, player.forward, 16f, 1, stats, Color.white, false, Projectile.Shape.Arrow);
                Vector3 want = aimed ? go.transform.position + Vector3.up * 0.3f - muzzle : player.forward;
                Assert.Less(Vector3.Angle(shot.transform.forward, want), 0.5f, $"{angle}도");
                Object.DestroyImmediate(shot.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator FourteenWeaponTypes_HaveAnItem_Model_AndIcon()
        {
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            stats.StartNew("warrior");
            FieldHelper.Learn(stats);
            yield return null;
            Assert.AreEqual(14, WeaponModel.Kinds.Count);
            var model = stats.GetComponent<HumanoidModel>();
            foreach (var kind in WeaponModel.Kinds)
            {
                Assert.IsTrue(stats.Items.items.Exists(i => i.slot == "WEAPON" && i.weaponKind == kind), kind);
                model.Equip(kind);
                Assert.AreEqual(kind, model.WeaponKind);
                Assert.Greater(model.Weapon.GetComponentsInChildren<Renderer>().Length, 0, kind);
                Assert.IsNotNull(Fantasy.UI.ItemUi.Icon("weapon_" + kind), kind);
            }
        }

        [UnityTest]
        public IEnumerator BoughtWeapon_ChangesShape_DaggerCuts_CrossbowShoots()
        {
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            foreach (var (cls, id, kind, shots) in new[] { ("thief", "dagger_short", "dagger", 0), ("archer", "crossbow_oak", "crossbow", 1) })
            {
                stats.StartNew(cls);
                FieldHelper.Learn(stats);
                stats.AddMeso(10000);
                Assert.IsTrue(stats.Buy(id, out var why), why);
                int index = 0;
                while (stats.Bag[index].id != id) index++;
                Assert.IsTrue(stats.Equip(index));
                Assert.AreEqual(kind, stats.GetComponent<HumanoidModel>().WeaponKind);
                foreach (var old in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Object.DestroyImmediate(old.gameObject);
                yield return new WaitForSeconds(0.6f);
                Assert.IsTrue(stats.GetComponent<PlayerCombat>().TryAttack());
                Assert.AreEqual(shots, Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).Length, id);
                if (cls == "thief") Assert.IsFalse(stats.GetComponent<PlayerSkills>().TryCast(0), "럭키세븐은 아대가 있어야 한다");
            }
        }

        [UnityTest]
        public IEnumerator Screenshot_AllTypes()
        {
            var dir = System.Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("FANTASY_SHOT_DIR 이 없으면 건너뜀");
            Directory.CreateDirectory(dir);
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            stats.StartNew("warrior");
            FieldHelper.Learn(stats);
            stats.transform.rotation = Quaternion.Euler(0, 90f, 0);
            var model = stats.GetComponent<HumanoidModel>();
            foreach (var kind in WeaponModel.Kinds)
            {
                model.Equip(kind);
                for (int i = 0; i < 20; i++) yield return null;
                Shoot(Camera.main, stats.transform, Path.Combine(dir, "type_" + kind + ".png"));
            }
        }

        static int CountWeapons(Transform root)
        {
            int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Weapon_")) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator Screenshot_Weapons()
        {
            var dir = System.Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("FANTASY_SHOT_DIR 이 없으면 건너뜀");
            Directory.CreateDirectory(dir);
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            var cam = Camera.main;
            foreach (var (id, _, _) in Cases)
            {
                stats.StartNew(id);
                FieldHelper.Learn(stats);
                stats.transform.rotation = Quaternion.Euler(0, 90f, 0);
                for (int i = 0; i < 30; i++) yield return null;
                Shoot(cam, stats.transform, Path.Combine(dir, id + "_stand.png"));
                if (id == "archer" || id == "thief") stats.GetComponent<PlayerCombat>().TryAttack();
                else stats.GetComponent<HumanoidModel>().PlayAttack();
                yield return new WaitForSeconds(0.1f);
                Shoot(cam, stats.transform, Path.Combine(dir, id + "_attack.png"));
                yield return new WaitForSeconds(0.3f);
            }
        }

        // 게임 카메라의 방향 그대로, 캐릭터 가까이에서 찍는다.
        static void Shoot(Camera cam, Transform target, string path)
        {
            var follow = cam.GetComponent<FollowCamera>();
            if (follow != null) follow.enabled = false;
            var oldPos = cam.transform.position;
            cam.transform.position = target.position - cam.transform.forward * 5f;
            var rt = new RenderTexture(600, 500, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(600, 500, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 600, 500), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.transform.position = oldPos;
            if (follow != null) follow.enabled = true;
        }
    }
}

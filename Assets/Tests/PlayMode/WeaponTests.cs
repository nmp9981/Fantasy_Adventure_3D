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
            ("warrior", "sword", "카알 대검"), ("mage", "wand", "우드 완드"),
            ("archer", "bow", "워 보우"), ("thief", "dagger", "후루츠 대거"),
        };

        [UnityTest]
        public IEnumerator EachClass_HoldsItsWeapon_InRightHand()
        {
            yield return FieldHelper.Open("forest");
            var stats = FieldHelper.Stats;
            foreach (var (id, kind, name) in Cases)
            {
                stats.StartNew(id);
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
            yield return null;
            Assert.IsTrue(stats.GetComponent<PlayerCombat>().TryAttack());
            var shots = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            Assert.AreEqual(1, shots.Length, "한 번 공격에 한 발");
            Assert.IsNotNull(shots[0].transform.Find("Shaft"), "화살 모양이어야 한다");
            Assert.IsNotNull(shots[0].transform.Find("Head"));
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
                stats.transform.rotation = Quaternion.Euler(0, 90f, 0);
                for (int i = 0; i < 30; i++) yield return null;
                Shoot(cam, stats.transform, Path.Combine(dir, id + "_stand.png"));
                if (id == "archer") stats.GetComponent<PlayerCombat>().TryAttack();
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

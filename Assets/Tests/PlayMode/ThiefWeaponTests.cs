using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.UI;

namespace Fantasy.Tests
{
    /// <summary>아대 10종과 단검 11종.</summary>
    public class ThiefWeaponTests
    {
        static readonly (string id, string name, string kind, int level, int attack)[] Weapons =
        {
            ("claw_garnier", "가니어", "claw", 10, 10),
            ("claw_titans", "스틸 티탄즈", "claw", 15, 12),
            ("claw_igor", "브론즈 이고르", "claw", 20, 14),
            ("claw_meba", "메바", "claw", 25, 16),
            ("claw_mithril", "미스릴 가즈", "claw", 30, 18),
            ("claw_guardian", "다크 가디언", "claw", 35, 20),
            ("claw_bonin", "아다만티움 보닌", "claw", 40, 22),
            ("claw_slain", "다크 슬레인", "claw", 50, 26),
            ("claw_gigantic", "다크 기간틱", "claw", 60, 30),
            ("claw_beetle", "황갑충", "claw", 70, 34),
            ("dagger_doruko", "도루코 대거", "dagger", 5, 20),
            ("dagger_fruit", "후르츠 대거", "dagger", 8, 22),
            ("dagger_tri_jamadhar", "삼각 자마다르", "dagger", 12, 27),
            ("dagger_field", "필드 대거", "dagger", 15, 30),
            ("dagger_fork_jamadhar", "삼지 자마다르", "dagger", 17, 32),
            ("dagger_leafclaw", "리프 크로", "dagger", 30, 45),
            ("dagger_gephart", "게파트", "dagger", 35, 50),
            ("dagger_singita", "신기타", "dagger", 50, 62),
            ("dagger_geta", "게타", "dagger", 60, 72),
            ("dagger_kandine", "칸디네", "dagger", 70, 77),
            ("dagger_dragontoe", "드래곤 토네일", "dagger", 40, 55)
        };

        [UnityTest]
        public IEnumerator EveryThiefWeapon_HasData_Icon_Model_AndIsSold()
        {
            yield return FieldHelper.Open("forest");
            var s = FieldHelper.Stats; s.StartNew("thief");
            Assert.AreEqual("claw_garnier", s.Equipped("WEAPON").id, "도적의 시작 무기");
            var model = s.GetComponent<HumanoidModel>();
            var stock = s.ShopStock();
            foreach (var (id, name, kind, level, attack) in Weapons)
            {
                var item = s.Items.Find(id);
                Assert.IsNotNull(item, name);
                Assert.AreEqual(name, item.name);
                Assert.AreEqual(kind, item.weaponKind, name);
                Assert.AreEqual(kind == "claw" ? "아대" : "단검", item.category, name);
                Assert.AreEqual(level, item.reqLevel, name);
                Assert.AreEqual(attack, item.attack, name);
                Assert.IsNotNull(ItemUi.Icon(item.icon), name);
                Assert.IsTrue(stock.Exists(g => g.id == id), name);
                model.Equip(item.weaponKind, item);
                Assert.AreEqual(kind, model.WeaponKind, name);
                Assert.Greater(model.Weapon.GetComponentsInChildren<Renderer>().Length, 3, name);
            }

            var dir = System.Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (!string.IsNullOrEmpty(dir)) Shoot(s, dir);
        }

        /// <summary>윗줄 아대(비스듬히 앞), 아랫줄 단검(옆).</summary>
        static void Shoot(PlayerStats s, string dir)
        {
            var mat = new Material(Shader.Find("Fantasy/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit"));
            var root = new GameObject("ThiefRack").transform;
            root.position = new Vector3(0, 100, 0);
            int claws = 0, daggers = 0;
            foreach (var (id, _, kind, _, _) in Weapons)
            {
                var item = s.Items.Find(id);
                var w = WeaponModel.Build(kind, root, mat, item);
                bool claw = kind == "claw";
                w.localRotation = claw ? Quaternion.Euler(0, 140f, 0) : Quaternion.LookRotation(Vector3.up, Vector3.right);
                int n = claw ? claws++ : daggers++;
                w.localPosition = new Vector3(n * 0.55f, claw ? 0.35f : -0.55f, 0f);
            }
            var cam = new GameObject("RackCamera").AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 1.0f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.62f, 0.7f);
            cam.transform.position = root.position + new Vector3(2.75f, 0f, -5f);
            cam.transform.rotation = Quaternion.identity;
            var rt = new RenderTexture(1400, 440, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1400, 440, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1400, 440), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "thief_weapons.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(root.gameObject);
        }
    }
}

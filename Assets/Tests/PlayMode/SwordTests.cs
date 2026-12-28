using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.UI;

namespace Fantasy.Tests
{
    /// <summary>한손검 13자루와 두손검 10자루.</summary>
    public class SwordTests
    {
        static readonly (string id, string name, bool two, int level)[] Swords = { ("sword_basic", "검", false, 0), ("sword_kaal", "카알 대검", false, 10), ("sword_saber", "사브르", false, 15), ("sword_viking", "바이킹 소드", false, 20), ("sword_kukri", "쿠크리", false, 20), ("sword_gladius", "글라디우스", false, 30), ("sword_cutlass", "커틀러스", false, 35), ("sword_traus", "트라우스", false, 40), ("sword_hero", "영웅의 글라디우스", false, 45), ("sword_jewel", "쥬얼 쿠아다라", false, 50), ("sword_neocora", "네오 코라", false, 60), ("sword_redkatana", "레드 카타나", false, 70), ("sword_redwhip", "붉은 채찍", false, 35), ("great_wood", "목검", true, 10), ("great_roundwood", "환목검", true, 15), ("great_basic", "양손검", true, 20), ("great_wangfu", "왕푸", true, 30), ("great_cloody", "클러디", true, 25), ("great_highlander", "하이랜더", true, 35), ("great_jade", "쟈드", true, 40), ("great_hogeom", "호검", true, 50), ("great_grees", "그리스", true, 60), ("great_gerun", "그륜힐", true, 70) };

        [UnityTest]
        public IEnumerator EverySword_HasData_Icon_Model_AndIsSold()
        {
            yield return FieldHelper.Open("forest");
            var s = FieldHelper.Stats; s.StartNew("warrior");
            var model = s.GetComponent<HumanoidModel>();
            var stock = s.ShopStock();
            foreach (var (id, name, two, level) in Swords)
            {
                var item = s.Items.Find(id);
                Assert.IsNotNull(item, name);
                Assert.AreEqual(name, item.name);
                Assert.AreEqual(two ? "두손검" : "한손검", item.category, name);
                Assert.AreEqual(two, item.twoHanded, name);
                Assert.AreEqual(level, item.reqLevel, name);
                Assert.IsNotNull(ItemUi.Icon(item.icon), name);
                Assert.IsTrue(stock.Exists(g => g.id == id), name);
                model.Equip(item.weaponKind, item);
                Assert.IsNotNull(model.Weapon.Find("Grip"), name);
                Assert.Greater(model.Weapon.GetComponentsInChildren<Renderer>().Length, 3, name);
            }

            var dir = System.Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (!string.IsNullOrEmpty(dir)) Shoot(s, dir);
        }

        [UnityTest]
        public IEnumerator HighLevelSword_NeedsTheLevel()
        {
            yield return FieldHelper.Open("forest");
            var s = FieldHelper.Stats; s.StartNew("warrior");
            s.AddMeso(100000);
            Assert.IsTrue(s.Buy("sword_redwhip", out var why), why);
            int index = 0;
            while (s.Bag[index].id != "sword_redwhip") index++;
            Assert.IsFalse(s.Equip(index), "Lv 35 무기는 새 캐릭터가 못 든다");
            Assert.AreEqual("sword_kaal", s.Equipped("WEAPON").id);
        }

        /// <summary>검만 줄지어 세워 옆에서 찍는다. 윗줄 한손검, 아랫줄 두손검.</summary>
        static void Shoot(PlayerStats s, string dir)
        {
            var mat = new Material(Shader.Find("Fantasy/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit"));
            var root = new GameObject("SwordRack").transform;
            root.position = new Vector3(0, 100, 0);
            int one = 0, two = 0;
            foreach (var (id, _, isTwo, _) in Swords)
            {
                var item = s.Items.Find(id);
                var w = WeaponModel.Build(item.weaponKind, root, mat, item);
                int n = isTwo ? two++ : one++;
                w.localPosition = new Vector3(n * 0.55f, isTwo ? -0.9f : 0.7f, 0f);
            }
            var cam = new GameObject("RackCamera").AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 1.6f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.62f, 0.7f);
            // 납작한 면(로컬 X)이 보이도록 옆에서 본다.
            var center = root.position + new Vector3(3.3f, 0.1f, 0f);
            foreach (Transform w in root) w.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
            cam.transform.position = center + Vector3.back * 5f;
            cam.transform.rotation = Quaternion.identity;
            var rt = new RenderTexture(1400, 640, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1400, 640, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1400, 640), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "swords.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(root.gameObject);
        }
    }
}

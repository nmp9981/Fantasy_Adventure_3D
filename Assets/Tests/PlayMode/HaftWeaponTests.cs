using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.UI;

namespace Fantasy.Tests
{
    /// <summary>도감에서 가져온 도끼·둔기·창·폴암 66자루(레벨 10~70, 요구 STR 있음).</summary>
    public class HaftWeaponTests
    {
        static readonly (string id, string name, string kind, int level, int attack, int str)[] Weapons =
        {
            ("axe1h_1312001", "전투 도끼", "axe1h", 15, 32, 40),
            ("axe1h_1312016", "콘트라 엑스", "axe1h", 20, 37, 65),
            ("axe1h_1312003", "미스릴 도끼", "axe1h", 25, 42, 80),
            ("axe1h_1312005", "파이어 잭", "axe1h", 30, 47, 95),
            ("axe1h_1312013", "붓", "axe1h", 30, 48, 5),
            ("axe1h_1312006", "당커", "axe1h", 35, 52, 110),
            ("axe1h_1312007", "블루 카운터", "axe1h", 40, 57, 125),
            ("axe1h_1312008", "벅", "axe1h", 50, 67, 155),
            ("axe1h_1312014", "그림붓", "axe1h", 55, 75, 5),
            ("axe1h_1312009", "호크헤드", "axe1h", 60, 77, 180),
            ("axe1h_1312010", "미하일", "axe1h", 70, 83, 200),
            ("mace1h_1322032", "철근 해머", "mace1h", 10, 32, 35),
            ("mace1h_1322000", "메이스", "mace1h", 15, 34, 20),
            ("mace1h_1322001", "망치", "mace1h", 15, 34, 20),
            ("mace1h_1322007", "가죽 핸드백", "mace1h", 15, 34, 20),
            ("mace1h_1322010", "사각 강철 야삽", "mace1h", 15, 34, 20),
            ("mace1h_1322012", "빨간 벽돌", "mace1h", 15, 34, 20),
            ("mace1h_1322002", "강철 메이스", "mace1h", 20, 39, 25),
            ("mace1h_1322008", "007 가방", "mace1h", 20, 39, 25),
            ("mace1h_1322011", "삼각 강철 야삽", "mace1h", 20, 39, 25),
            ("mace1h_1322004", "퓨전 메이스", "mace1h", 25, 44, 25),
            ("mace1h_1322009", "뚜러", "mace1h", 25, 44, 30),
            ("mace1h_1322014", "워해머", "mace1h", 30, 49, 95),
            ("mace1h_1322015", "호스맨즈", "mace1h", 35, 54, 110),
            ("mace1h_1322016", "젝커", "mace1h", 40, 59, 125),
            ("mace1h_1322017", "너클메이스", "mace1h", 50, 69, 155),
            ("mace1h_1322018", "타무스", "mace1h", 60, 77, 180),
            ("mace1h_1322019", "스튬", "mace1h", 70, 83, 200),
            ("axe2h_1412012", "철제 도끼", "axe2h", 15, 37, 45),
            ("axe2h_1412002", "강철 도끼", "axe2h", 20, 42, 70),
            ("axe2h_1412000", "양손 도끼", "axe2h", 25, 47, 85),
            ("axe2h_1412006", "버크", "axe2h", 30, 52, 100),
            ("axe2h_1412004", "니암", "axe2h", 35, 57, 115),
            ("axe2h_1412005", "버드빌", "axe2h", 40, 62, 130),
            ("axe2h_1412003", "라이징", "axe2h", 50, 72, 160),
            ("axe2h_1412007", "샤이닝", "axe2h", 60, 82, 190),
            ("axe2h_1412008", "크로노", "axe2h", 70, 87, 220),
            ("mace2h_1422002", "강철구 망치", "mace2h", 15, 37, 45),
            ("mace2h_1422003", "사각 망치", "mace2h", 20, 42, 70),
            ("mace2h_1422006", "곡괭이", "mace2h", 20, 42, 20),
            ("mace2h_1422004", "몽키 스페너", "mace2h", 25, 47, 25),
            ("mace2h_1422001", "미스릴 모울", "mace2h", 30, 52, 100),
            ("mace2h_1422011", "사케(일본주)", "mace2h", 30, 100, 110),
            ("mace2h_1422008", "빅해머", "mace2h", 35, 57, 115),
            ("mace2h_1422007", "타이탄", "mace2h", 40, 62, 130),
            ("mace2h_1422005", "골든 모울", "mace2h", 50, 72, 160),
            ("mace2h_1422009", "플루튬", "mace2h", 60, 82, 190),
            ("mace2h_1422010", "호프만", "mace2h", 70, 87, 220),
            ("spear_1432001", "포크 창", "spear", 15, 37, 15),
            ("spear_1432002", "삼지창", "spear", 30, 52, 100),
            ("spear_1432003", "나카마키", "spear", 35, 57, 115),
            ("spear_1432005", "제코", "spear", 40, 62, 130),
            ("spear_1432004", "장팔사모", "spear", 50, 72, 160),
            ("spear_1432006", "십자창", "spear", 60, 82, 190),
            ("spear_1432007", "스페판", "spear", 70, 87, 220),
            ("polearm_1442006", "아이언 볼", "polearm", 15, 37, 15),
            ("polearm_1442007", "팬텀", "polearm", 20, 42, 20),
            ("polearm_1442004", "지저분한 대걸레", "polearm", 25, 47, 25),
            ("polearm_1442001", "미스릴 폴암", "polearm", 30, 52, 100),
            ("polearm_1442003", "도끼 폴암", "polearm", 35, 57, 115),
            ("polearm_1442009", "크레센트", "polearm", 40, 62, 130),
            ("polearm_1442025", "청룡언월도", "polearm", 48, 71, 4),
            ("polearm_1442005", "구룡도", "polearm", 50, 72, 160),
            ("polearm_1442010", "방천극", "polearm", 60, 82, 190),
            ("polearm_1442022", "흰색 대걸레", "polearm", 65, 84, 230),
            ("polearm_1442008", "황룡도", "polearm", 70, 87, 220)
        };

        [UnityTest]
        public IEnumerator EveryHaftWeapon_HasData_Icon_Model_AndIsSold()
        {
            yield return FieldHelper.Open("forest");
            var s = FieldHelper.Stats; s.StartNew("warrior");
            var model = s.GetComponent<HumanoidModel>();
            var stock = s.ShopStock();
            var category = new System.Collections.Generic.Dictionary<string, string>
            { { "axe1h", "한손도끼" }, { "mace1h", "한손둔기" }, { "axe2h", "두손도끼" }, { "mace2h", "두손둔기" }, { "spear", "창" }, { "polearm", "폴암" } };
            Assert.AreEqual(66, Weapons.Length);
            foreach (var (id, name, kind, level, attack, str) in Weapons)
            {
                var item = s.Items.Find(id);
                Assert.IsNotNull(item, name);
                Assert.AreEqual(name, item.name);
                Assert.AreEqual(kind, item.weaponKind, name);
                Assert.AreEqual(category[kind], item.category, name);
                Assert.AreEqual(kind != "axe1h" && kind != "mace1h", item.twoHanded, name);
                Assert.AreEqual(level, item.reqLevel, name);
                Assert.That(item.reqLevel, Is.InRange(10, 70), name);
                Assert.AreEqual(str, item.reqStr, name);
                Assert.Greater(item.reqStr, 0, name);
                Assert.AreEqual(attack, item.attack, name);
                Assert.IsNotNull(ItemUi.Icon(item.icon), name);
                Assert.IsTrue(stock.Exists(g => g.id == id), name);
                model.Equip(item.weaponKind, item);
                Assert.AreEqual(kind, model.WeaponKind, name);
                Assert.Greater(model.Weapon.GetComponentsInChildren<Renderer>().Length, 2, name);
            }

            var dir = System.Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (!string.IsNullOrEmpty(dir)) Shoot(s, dir);
        }

        /// <summary>종류마다 한 줄씩 옆에서 찍는다(위에서부터 한손도끼·한손둔기·두손도끼·두손둔기·창·폴암).</summary>
        static void Shoot(PlayerStats s, string dir)
        {
            var mat = new Material(Shader.Find("Fantasy/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit"));
            var root = new GameObject("HaftRack").transform;
            root.position = new Vector3(0, 100, 0);
            var kinds = Weapons.Select(w => w.kind).Distinct().ToList();
            var used = new int[kinds.Count];
            var top = new[] { 0f, -1.05f, -2.3f, -3.9f, -5.7f, -7.9f };
            foreach (var (id, _, kind, _, _, _) in Weapons)
            {
                var item = s.Items.Find(id);
                var w = WeaponModel.Build(kind, root, mat, item);
                w.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
                int row = kinds.IndexOf(kind);
                w.localPosition = new Vector3(used[row]++ * 0.75f, top[row], 0f);
            }
            var cam = new GameObject("RackCamera").AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.62f, 0.7f);
            cam.transform.position = root.position + new Vector3(6f, -3.4f, -8f);
            cam.transform.rotation = Quaternion.identity;
            var rt = new RenderTexture(1600, 1300, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1600, 1300, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 1300), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "haft_weapons.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(root.gameObject);
        }
    }
}

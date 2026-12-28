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
    /// <summary>도감에서 가져온 활 12, 석궁 9, 완드 12, 스태프 13자루. 우드 완드는 기존 항목을 쓴다.</summary>
    public class RangedWeaponTests
    {
        static readonly (string id, string name, string kind, int level, int attack, int magic, int dex, int intel)[] Weapons =
        {
            ("bow_1452003", "합금 활", "bow", 15, 30, 0, 40, 0),
            ("bow_1452001", "사냥꾼의 활", "bow", 20, 35, 0, 65, 0),
            ("bow_1452000", "배틀 보우", "bow", 25, 40, 0, 80, 0),
            ("bow_1452005", "라이덴", "bow", 30, 45, 0, 95, 0),
            ("bow_1452006", "레드 바이퍼", "bow", 35, 50, 0, 110, 0),
            ("bow_1452007", "발터2000", "bow", 40, 55, 0, 125, 0),
            ("bow_1452008", "올림푸스", "bow", 50, 65, 0, 160, 0),
            ("bow_1452023", "조가지궁", "bow", 54, 72, 0, 165, 0),
            ("bow_1452004", "봉황위궁", "bow", 60, 75, 0, 185, 0),
            ("bow_1452009", "레드 힌켈", "bow", 70, 80, 0, 205, 0),
            ("bow_1452010", "블루 힌켈", "bow", 70, 80, 0, 205, 0),
            ("bow_1452011", "골든 힌켈", "bow", 70, 80, 0, 205, 0),
            ("crossbow_1462002", "전투 석궁", "crossbow", 18, 34, 0, 55, 0),
            ("crossbow_1462003", "발란쉐", "crossbow", 22, 39, 0, 70, 0),
            ("crossbow_1462000", "산양 석궁", "crossbow", 28, 44, 0, 80, 0),
            ("crossbow_1462004", "이글크로", "crossbow", 32, 49, 0, 100, 0),
            ("crossbow_1462005", "헤클러", "crossbow", 38, 54, 0, 115, 0),
            ("crossbow_1462006", "실버 크로우", "crossbow", 42, 59, 0, 130, 0),
            ("crossbow_1462007", "로우어", "crossbow", 50, 68, 0, 160, 0),
            ("crossbow_1462008", "골든 크로우", "crossbow", 60, 78, 0, 190, 0),
            ("crossbow_1462009", "그로스야거", "crossbow", 70, 83, 0, 210, 0),
            ("wand_1372006", "하드우드 완드", "wand", 13, 18, 28, 0, 40),
            ("wand_1372002", "메탈 완드", "wand", 18, 21, 33, 0, 55),
            ("wand_1372004", "아이스 완드", "wand", 23, 24, 38, 0, 70),
            ("wand_1372003", "미스릴 완드", "wand", 28, 27, 43, 0, 85),
            ("wand_1372001", "위저드 완드", "wand", 33, 30, 48, 0, 100),
            ("wand_1372000", "페어리 완드", "wand", 38, 33, 53, 0, 115),
            ("wand_1372012", "크리스탈 완드", "wand", 38, 33, 53, 0, 115),
            ("wand_1372017", "가로등", "wand", 41, 38, 56, 0, 0),
            ("wand_1372007", "크로미", "wand", 48, 39, 63, 0, 145),
            ("wand_1372011", "우선", "wand", 50, 41, 66, 0, 150),
            ("wand_1372014", "이블테일러", "wand", 58, 45, 73, 0, 175),
            ("wand_1372015", "엔젤윙즈", "wand", 68, 51, 83, 0, 205),
            ("staff_1382000", "나무 스태프", "staff", 10, 20, 25, 0, 32),
            ("staff_1382003", "사파이어 스태프", "staff", 15, 23, 30, 0, 48),
            ("staff_1382005", "에메랄드 스태프", "staff", 15, 23, 30, 0, 48),
            ("staff_1382004", "고목나무 스태프", "staff", 20, 26, 35, 0, 62),
            ("staff_1382002", "위저드 스태프", "staff", 25, 29, 40, 0, 78),
            ("staff_1382017", "써클윈드 스태프", "staff", 30, 30, 44, 0, 92),
            ("staff_1382018", "페탈 스태프", "staff", 35, 35, 50, 0, 108),
            ("staff_1382019", "홀 스태프", "staff", 40, 38, 55, 0, 123),
            ("staff_1382001", "아크 스태프", "staff", 45, 41, 60, 0, 138),
            ("staff_1382011", "황금석장", "staff", 51, 42, 67, 0, 140),
            ("staff_1382014", "손가지장", "staff", 52, 41, 70, 0, 155),
            ("staff_1382006", "쏜즈", "staff", 55, 47, 70, 0, 168),
            ("staff_1382007", "이블윙즈", "staff", 65, 53, 80, 0, 198)
        };

        [UnityTest]
        public IEnumerator EveryRangedAndMagicWeapon_HasData_Icon_Model_AndIsSold()
        {
            var category = new System.Collections.Generic.Dictionary<string, string>
            { { "bow", "활" }, { "crossbow", "석궁" }, { "wand", "완드" }, { "staff", "스태프" } };
            yield return FieldHelper.Open("forest");
            var s = FieldHelper.Stats;
            Assert.AreEqual(46, Weapons.Length);
            foreach (var cls in new[] { "archer", "mage" })
            {
                s.StartNew(cls);
                var model = s.GetComponent<HumanoidModel>();
                var stock = s.ShopStock();
                bool archer = cls == "archer";
                foreach (var (id, name, kind, level, attack, magic, dex, intel) in Weapons.Where(w => (w.kind == "bow" || w.kind == "crossbow") == archer))
                {
                    var item = s.Items.Find(id);
                    Assert.IsNotNull(item, name);
                    Assert.AreEqual(name, item.name);
                    Assert.AreEqual(kind, item.weaponKind, name);
                    Assert.AreEqual(category[kind], item.category, name);
                    Assert.AreEqual(level, item.reqLevel, name);
                    Assert.AreEqual(attack, item.attack, name);
                    Assert.AreEqual(magic, item.magicAttack, name);
                    Assert.AreEqual(dex, item.reqDex, name);
                    Assert.AreEqual(intel, item.reqInt, name);
                    if (archer) { Assert.That(level, Is.InRange(10, 70), name); Assert.Greater(item.reqDex, 0, name); }
                    else
                    {
                        Assert.That(level, Is.InRange(8, 70), name);
                        if (level > 10) Assert.Greater(item.reqStr + item.reqDex + item.reqInt + item.reqLuk, 0, name);
                    }
                    Assert.IsNotNull(ItemUi.Icon(item.icon), name);
                    Assert.IsTrue(stock.Exists(g => g.id == id), name);
                    model.Equip(item.weaponKind, item);
                    Assert.AreEqual(kind, model.WeaponKind, name);
                    Assert.Greater(model.Weapon.GetComponentsInChildren<Renderer>().Length, 2, name);
                }
            }
            var wood = s.Items.Find("wand_wood");
            Assert.AreEqual((8, 15, 23), (wood.reqLevel, wood.attack, wood.magicAttack));
            Assert.AreEqual("wand_wood", s.Equipped("WEAPON").id, "마법사의 시작 무기");

            var dir = System.Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (!string.IsNullOrEmpty(dir)) Shoot(s, dir);
        }

        /// <summary>위에서부터 활(옆), 석궁(정면), 완드(옆), 스태프(옆).</summary>
        static void Shoot(PlayerStats s, string dir)
        {
            var mat = new Material(Shader.Find("Fantasy/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit"));
            var root = new GameObject("RangedRack").transform;
            root.position = new Vector3(0, 100, 0);
            var used = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var (id, _, kind, _, _, _, _, _) in Weapons)
            {
                var item = s.Items.Find(id);
                var w = WeaponModel.Build(kind, root, mat, item);
                used.TryGetValue(kind, out int n); used[kind] = n + 1;
                // 활은 날개(Z)가 세로가 되게, 석궁은 날개(X)가 가로가 되게 세운다.
                w.localRotation = kind == "bow" ? Quaternion.LookRotation(Vector3.up, Vector3.right)
                    : kind == "crossbow" ? Quaternion.Euler(0, 180f, 0) : Quaternion.LookRotation(Vector3.up, Vector3.right);
                float y = kind == "bow" ? 2.4f : kind == "crossbow" ? 1.45f : kind == "wand" ? -0.35f : -1.7f;
                w.localPosition = new Vector3(n * 0.85f, y, 0f);
            }
            var cam = new GameObject("RackCamera").AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 3.3f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.62f, 0.7f);
            cam.transform.position = root.position + new Vector3(5.1f, 0.35f, -8f);
            cam.transform.rotation = Quaternion.identity;
            var rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "ranged_weapons.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(root.gameObject);
        }
    }
}

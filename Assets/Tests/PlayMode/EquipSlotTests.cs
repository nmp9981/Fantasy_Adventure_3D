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
    /// <summary>장비 부위 10종과 함께 입을 수 없는 조합.</summary>
    public class EquipSlotTests
    {
        static readonly string[] Parts = { "CAP", "CLOTHES", "PANTS", "OVERALL", "GLOVES", "SHOES", "WEAPON", "EARRING", "SHIELD", "CAPE" };

        static void Wear(PlayerStats s, string id)
        {
            if (!s.Bag.Any(i => i.id == id)) Assert.IsTrue(s.Buy(id, out var why), id + " " + why);
            int index = 0;
            while (s.Bag[index].id != id) index++;
            Assert.IsTrue(s.Equip(index), id);
        }

        static IEnumerator Start()
        {
            yield return FieldHelper.Open("forest");
            var s = FieldHelper.Stats; s.StartNew("warrior");
            s.AddMeso(1000000);
            while (s.Level < 10) s.AddExp(s.Exp.NeedFor(s.Level));     // 검·아대의 착용 레벨
        }

        [UnityTest]
        public IEnumerator EveryPart_HasAnItem_ASlot_AndShowsOnTheBody()
        {
            yield return Start();
            var s = FieldHelper.Stats;
            foreach (var part in Parts)
            {
                Assert.IsTrue(s.Items.items.Exists(i => i.slot == part), part);
                if (part != "OVERALL") Assert.IsTrue(EquipWindow.Slots.Any(k => k.label == part), part);
            }
            var model = s.GetComponent<HumanoidModel>();
            foreach (var id in new[] { "armor_overall", "armor_earring", "armor_cape", "sword_iron", "armor_shield" }) Wear(s, id);
            foreach (var part in new[] { "OVERALL", "EARRING", "CAPE", "SHIELD" })
            {
                Assert.IsTrue(model.Worn.ContainsKey(part), part);
                Assert.IsNotNull(ItemUi.Icon(s.Equipped(part).icon), part);
            }

            var dir = System.Environment.GetEnvironmentVariable("FANTASY_SHOT_DIR");
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
                var cam = Camera.main;
                var follow = cam.GetComponent<FollowCamera>();
                if (follow != null) follow.enabled = false;
                foreach (var (name, yaw) in new[] { ("armor_right", 90f), ("armor_left", -90f) })
                {
                    s.transform.rotation = Quaternion.Euler(0, yaw, 0);
                    for (int i = 0; i < 30; i++) yield return null;
                    cam.transform.position = s.transform.position - cam.transform.forward * 5f;
                    var rt = new RenderTexture(600, 500, 24);
                    cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                    var tex = new Texture2D(600, 500, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 600, 500), 0, 0); tex.Apply();
                    cam.targetTexture = null; RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                }
            }
        }

        [UnityTest]
        public IEnumerator Overall_ReplacesTopAndBottom_AndBack()
        {
            yield return Start();
            var s = FieldHelper.Stats;
            Wear(s, "clothes_leather"); Wear(s, "pants_leather");
            int defense = s.Defense, bag = s.Bag.Count;
            Wear(s, "armor_overall");
            Assert.IsNull(s.Equipped("CLOTHES")); Assert.IsNull(s.Equipped("PANTS"));
            Assert.AreEqual(defense - 18 + 16, s.Defense);
            Assert.AreEqual(bag + 2, s.Bag.Count, "상·하의가 가방으로 돌아온다");
            Wear(s, "pants_leather");
            Assert.IsNull(s.Equipped("OVERALL"));
            Assert.IsNotNull(s.Equipped("PANTS"));
        }

        [UnityTest]
        public IEnumerator Shield_AndTwoHandedWeapon_CannotBeWornTogether()
        {
            yield return Start();
            var s = FieldHelper.Stats;
            Wear(s, "great_wood");
            Assert.IsTrue(s.Equipped("WEAPON").twoHanded);
            Wear(s, "armor_shield");
            Assert.IsNull(s.Equipped("WEAPON"), "방패를 들면 두손 무기를 내려놓는다");
            Wear(s, "sword_iron");
            Assert.IsNotNull(s.Equipped("SHIELD"), "한손 무기는 방패와 함께 든다");
            Wear(s, "spear_long");
            Assert.IsNull(s.Equipped("SHIELD"));
            Assert.IsTrue(s.Bag.Any(i => i.id == "armor_shield"));
        }

        [UnityTest]
        public IEnumerator Conflict_WithFullBag_ChangesNothing()
        {
            yield return Start();
            var s = FieldHelper.Stats;
            Wear(s, "clothes_leather"); Wear(s, "pants_leather");
            Assert.IsTrue(s.Buy("armor_overall", out _));
            while (s.Bag.Count < s.Items.bagSize) Assert.IsTrue(s.Buy("cap_leather", out _));
            int index = 0;
            while (s.Bag[index].id != "armor_overall") index++;
            Assert.IsFalse(s.Equip(index), "벗은 옷 두 벌을 넣을 자리가 없다");
            Assert.IsNotNull(s.Equipped("CLOTHES"));
            Assert.AreEqual(s.Items.bagSize, s.Bag.Count);
        }
    }
}

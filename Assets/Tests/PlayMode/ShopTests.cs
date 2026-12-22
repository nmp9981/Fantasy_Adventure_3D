using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.Tests
{
    public class ShopTests
    {
        GameObject _go;
        PlayerStats _s;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("ShopPlayer");
            _go.AddComponent<CharacterController>();
            _go.AddComponent<HumanoidModel>();
            _s = _go.AddComponent<PlayerStats>();
            yield return null;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void Stock_HasOnlyMyClassWeapon_AndEveryGoodsHasPrice()
        {
            foreach (var c in _s.Db.classes)
            {
                _s.StartNew(c.id);
                var stock = _s.ShopStock();
                Assert.AreEqual(11, stock.Count, c.id);
                Assert.IsTrue(stock.TrueForAll(g => g.price > 0 && !string.IsNullOrEmpty(g.icon)), c.id);
                Assert.AreEqual(1, stock.FindAll(g => _s.Items.Find(g.id)?.slot == "WEAPON").Count, c.id);
            }
        }

        [Test]
        public void Buy_TakesMeso_AndNeedsEnough()
        {
            _s.StartNew("warrior");
            Assert.IsFalse(_s.Buy("potion_red", out var reason));
            Assert.AreEqual("메소가 부족합니다", reason);

            _s.AddMeso(1000);
            int red = _s.Potions[0].count, bag = _s.Bag.Count;
            Assert.IsTrue(_s.Buy("potion_red", out _));
            Assert.AreEqual(950, _s.Meso);
            Assert.AreEqual(red + 1, _s.Potions[0].count);
            Assert.IsTrue(_s.Buy("cap_leather", out _));
            Assert.AreEqual(450, _s.Meso);
            Assert.AreEqual(bag + 1, _s.Bag.Count);
            Assert.IsFalse(_s.Buy("wand_wood", out _), "다른 직업 무기는 팔지 않는다");
        }

        [Test]
        public void Sell_GivesHalf_AndRemovesOne()
        {
            _s.StartNew("warrior");
            int bag = _s.Bag.Count, red = _s.Potions[0].count;
            Assert.IsTrue(_s.SellItem(0));   // 가죽 모자 500 → 250
            Assert.AreEqual(250, _s.Meso);
            Assert.AreEqual(bag - 1, _s.Bag.Count);
            Assert.IsTrue(_s.SellPotion(0)); // 빨간 물약 50 → 25
            Assert.AreEqual(275, _s.Meso);
            Assert.AreEqual(red - 1, _s.Potions[0].count);
            Assert.IsFalse(_s.SellItem(99));
        }

        [Test]
        public void Etc_Stacks_Sells_AndIsSaved()
        {
            _s.StartNew("warrior");
            Assert.IsTrue(_s.AddEtc("etc_jelly_forest"));
            Assert.IsTrue(_s.AddEtc("etc_jelly_forest"));
            Assert.IsFalse(_s.AddEtc("없는 것"));
            Assert.AreEqual(2, _s.Etcs[0].count);
            var save = _s.ToSave();

            Assert.IsTrue(_s.SellEtc(0));   // 20 → 10
            Assert.IsTrue(_s.SellEtc(0));
            Assert.AreEqual(20, _s.Meso);
            Assert.AreEqual(0, _s.Etcs.Count);
            Assert.IsFalse(_s.SellEtc(0));

            _s.ApplySave(save);
            Assert.AreEqual(2, _s.Etcs[0].count);
            _s.StartNew("warrior");
            Assert.AreEqual(0, _s.Etcs.Count);
            foreach (var e in _s.Items.etcs) Assert.IsNotNull(Fantasy.UI.ItemUi.Icon(e.icon), e.id);
        }

        [UnityTest]
        public IEnumerator EtcDrop_TouchAddsIt()
        {
            _s.StartNew("warrior");
            var drop = Fantasy.Combat.EtcDrop.Spawn(new Vector3(200f, 0f, 0f), "etc_jelly_kerning");
            Assert.IsNotNull(drop.transform.Find("EtcModel_etc_jelly_kerning"));
            _go.GetComponent<CharacterController>().enabled = false;
            _go.transform.position = new Vector3(200f, 1f, 0f);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1, _s.Etcs.Count);
            Assert.AreEqual(0, Fantasy.Combat.EtcDrop.All.Count);
        }

        [Test]
        public void HuntingMaps_DropTheirEtc()
        {
            var items = Fantasy.Data.ItemDatabase.Load();
            foreach (var id in new[] { "forest", "plateau", "kerning" })
            {
                var map = JsonUtility.FromJson<MapData>(Resources.Load<TextAsset>("Maps/" + id).text);
                Assert.IsNotNull(items.FindEtc(map.etc), id);
                Assert.Greater(map.etcChance, 0f, id);
            }
        }

        [UnityTest]
        public IEnumerator Npc_IsHitByRayThroughBody()
        {
            var root = new GameObject("NpcRoot").transform;
            var npc = ShopNpc.Create(root, "상인", 100f, 0f);
            yield return null;
            Assert.IsTrue(npc.Hit(new Ray(new Vector3(100f, 1f, -10f), Vector3.forward)));
            Assert.IsFalse(npc.Hit(new Ray(new Vector3(103f, 1f, -10f), Vector3.forward)));
            Object.DestroyImmediate(root.gameObject);
            Assert.AreEqual(0, ShopNpc.All.FindAll(n => n == null).Count);
        }
    }
}

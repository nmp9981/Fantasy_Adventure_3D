using System.Linq;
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
                if (c.id == _s.Db.startClass) continue;      // 초보자용 무기는 팔지 않는다
                _s.StartNew(c.id);
                var stock = _s.ShopStock();
                // 검사: 검 23 + 도감 66 + 기본 7, 도적: 아대 10 + 단검 12, 궁수: 활 13 + 석궁 10, 마법사: 완드 13 + 스태프 14
                int weapons = c.id == "warrior" ? 96 : c.id == "thief" ? 22 : c.id == "archer" ? 23 : 27;
                // 도감 방어구·귀고리(공용 + 직업 전용)
                int armors = c.id == "warrior" ? 126 : c.id == "thief" ? 109 : c.id == "archer" ? 106 : 102;
                // 100% 주문서는 ScrollTests 에서 확인한다.
                Assert.AreEqual(30 + weapons + armors, stock.FindAll(g => Fantasy.Data.ScrollDatabase.Values.Find(g.id) == null).Count, c.id);
                Assert.IsTrue(stock.TrueForAll(g => g.price > 0 && !string.IsNullOrEmpty(g.icon)), c.id);
                Assert.AreEqual(weapons, stock.FindAll(g => _s.Items.Find(g.id)?.slot == "WEAPON").Count, c.id);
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

        [Test]
        public void BuyAndSell_InQuantity()
        {
            _s.StartNew("warrior");
            _s.AddMeso(500);
            int red = _s.Potions[0].count;
            Assert.IsFalse(_s.Buy("potion_red", 11, out var reason), "값이 모자라면 하나도 사지 않는다");
            Assert.AreEqual(500, _s.Meso);
            Assert.IsTrue(_s.Buy("potion_red", 10, out reason));
            Assert.AreEqual(0, _s.Meso);
            Assert.AreEqual(red + 10, _s.Potions[0].count);
            Assert.IsFalse(_s.SellPotion(0, red + 11), "가진 수보다 많이 팔 수 없다");
            Assert.IsTrue(_s.SellPotion(0, 4));
            Assert.AreEqual(100, _s.Meso);
            Assert.AreEqual(red + 6, _s.Potions[0].count);
        }

        [UnityTest]
        public IEnumerator Window_AsksBeforeTrading()
        {
            _s.StartNew("warrior");
            _s.AddMeso(1000);
            var root = new GameObject("NpcRoot").transform;
            var window = new Fantasy.UI.ShopWindow(ShopNpc.Create(root, "상인", 100f, 0f), _s);
            int red = _s.Potions[0].count, bag = _s.Bag.Count;
            var stock = _s.ShopStock();

            window.SelectBuy(stock.FindIndex(g => g.id == "potion_red"));
            window.RequestBuy(_s);
            Assert.AreEqual(Fantasy.UI.ShopWindow.Dialog.BuyCount, window.Asking);
            window.TypeDigit('1'); window.TypeDigit('0');
            Assert.AreEqual("10", window.CountText, "처음의 1 은 지워진다");
            Assert.AreEqual(1000, _s.Meso, "확인하기 전에는 거래하지 않는다");
            Assert.IsTrue(window.Confirm(_s));
            Assert.AreEqual(500, _s.Meso);
            Assert.AreEqual(red + 10, _s.Potions[0].count);

            window.SelectBuy(stock.FindIndex(g => g.id == "cap_leather"));
            window.RequestBuy(_s);
            Assert.AreEqual(Fantasy.UI.ShopWindow.Dialog.Buy, window.Asking);
            window.Cancel();
            Assert.AreEqual(500, _s.Meso);
            Assert.AreEqual(bag, _s.Bag.Count);

            window.SelectSell(0);
            window.RequestSell(_s);
            Assert.AreEqual(Fantasy.UI.ShopWindow.Dialog.Sell, window.Asking);
            Assert.IsTrue(window.Confirm(_s));
            Assert.AreEqual(bag - 1, _s.Bag.Count);

            window.SelectTab(1); window.SelectSell(0);
            window.RequestSell(_s);
            Assert.AreEqual(Fantasy.UI.ShopWindow.Dialog.SellCount, window.Asking);
            window.Backspace();
            Assert.IsFalse(window.Confirm(_s), "수량이 비면 창을 둔다");
            Assert.AreEqual(Fantasy.UI.ShopWindow.Dialog.SellCount, window.Asking);
            foreach (var c in "9999") window.TypeDigit(c);
            Assert.AreEqual((red + 10).ToString(), window.CountText, "가진 수를 넘지 않는다");
            Assert.IsTrue(window.Confirm(_s));
            foreach (var stack in _s.Potions) Assert.AreNotEqual("potion_red", stack.data.id);

            window.Close();
            Object.DestroyImmediate(root.gameObject);
            yield return null;
        }

        [Test]
        public void Tooltips_DescribeItemsAndSkillLevels()
        {
            _s.StartNew("warrior");
            Assert.AreEqual("HP를 150 회복시킨다.", Fantasy.UI.Tooltip.Of(_s.Items.FindPotion("potion_orange")).Body);
            foreach (var goods in _s.ShopStock())
            {
                var tip = Fantasy.UI.Tooltip.Of(_s, goods.id);
                if (tip.Reqs == null) Assert.IsNotEmpty(tip.Body, goods.id);
                else Assert.IsNotEmpty(_s.Items.Find(goods.id).category, goods.id);
            }
            foreach (var c in _s.Db.classes)
                foreach (var sk in c.skills.Concat(c.jobs?.SelectMany(j => j.skills) ?? Enumerable.Empty<Fantasy.Data.SkillData>())) Assert.IsNotEmpty(sk.desc, sk.id);

            CollectionAssert.AreEqual(new[] { "[레벨 0 -> 1]", "MP -8, 데미지 135%" }, Fantasy.UI.Tooltip.OfSkill(_s, 0).Levels);
            FieldHelper.Learn(_s);
            CollectionAssert.AreEqual(new[] { "[레벨 1 -> 2]", "MP -8, 데미지 135%", "MP -8, 데미지 142%" },
                Fantasy.UI.Tooltip.OfSkill(_s, 0).Levels);
            Assert.AreEqual("[레벨 2에 해금]", Fantasy.UI.Tooltip.OfSkill(_s, 1).Levels[0]);
        }

        [Test]
        public void UnmetRequirement_IsRed_AndBlocksEquip()
        {
            _s.StartNew("warrior");
            int index = 0;
            var item = _s.Bag[index];
            item.reqDex = _s.Stats.dex + 1;
            var tip = Fantasy.UI.Tooltip.Of(item, _s);
            Assert.IsFalse(tip.Reqs[2].met);
            Assert.IsTrue(tip.Reqs[0].met);
            Assert.IsNull(_s.Refused);
            Assert.IsFalse(_s.Equip(index));
            Assert.AreSame(item, _s.Bag[index]);
            Assert.AreSame(item, _s.Refused, "안내창을 띄운다");
            _s.DismissRefusal();
            Assert.IsNull(_s.Refused);
            item.reqDex = _s.Stats.dex;
            Assert.IsTrue(_s.Equip(index));
        }

        [Test]
        public void Feed_ShowsGains_OldestFirst_ForOneSecond()
        {
            var feed = new LootFeed();
            feed.Add("가", 10f);
            feed.Add("나", 10.5f);
            CollectionAssert.AreEqual(new[] { "가", "나" }, feed.At(10.9f));
            CollectionAssert.AreEqual(new[] { "나" }, feed.At(11f));
            CollectionAssert.IsEmpty(feed.At(11.5f));

            _s.StartNew("warrior");
            _s.AddExp(105);
            _s.AddMeso(1000);
            _s.AddPotion("potion_elixir");
            Assert.IsTrue(_s.Buy("potion_red", out _));
            CollectionAssert.AreEqual(new[]
            {
                "경험치를 얻었습니다 (+105)", "메소를 얻었습니다 (+1000)", "아이템을 얻었습니다 (마나 엘릭서)"
            }, _s.Feed.At(Time.time), "산 물건은 알리지 않는다");
        }

        [Test]
        public void Feed_ShowsExp_AtMaxLevel_WithoutGaining()
        {
            _s.StartNew("warrior");
            _s.Level = _s.Db.maxLevel;
            _s.AddExp(105);
            Assert.AreEqual(0, _s.CurExp);
            Assert.AreEqual(_s.Db.maxLevel, _s.Level);
            CollectionAssert.AreEqual(new[] { "경험치를 얻었습니다 (+105)" }, _s.Feed.At(Time.time));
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

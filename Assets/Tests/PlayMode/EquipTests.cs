using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.UI;

namespace Fantasy.Tests
{
    public class EquipTests
    {
        GameObject _go;
        PlayerStats _s;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _go = new GameObject("EquipPlayer");
            _go.AddComponent<CharacterController>();
            _go.AddComponent<HumanoidModel>();
            _s = _go.AddComponent<PlayerStats>();
            yield return null;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        int Index(string id)
        {
            for (int i = 0; i < _s.Bag.Count; i++) if (_s.Bag[i].id == id) return i;
            return -1;
        }

        [Test]
        public void EveryClass_StartsWithWeaponOn_AndArmorInBag()
        {
            foreach (var c in _s.Db.classes)
            {
                _s.StartNew(c.id);
                FieldHelper.Learn(_s);
                Assert.AreEqual(c.weapon.name, _s.Equipped("WEAPON").name, c.id);
                Assert.AreEqual(5, _s.Bag.Count, c.id);
                foreach (var item in _s.Items.items) Assert.IsNotNull(ItemUi.Icon(item.icon), item.id);
            }
        }

        [Test]
        public void WearingAndTakingOff_ChangesStats()
        {
            _s.StartNew("warrior");
            FieldHelper.Learn(_s);
            int dex = _s.Stats.dex;
            Assert.AreEqual(3, _s.Defense, "(3×STR 9 + DEX 8) / 9");

            Assert.IsTrue(_s.Equip(Index("clothes_leather")));
            Assert.IsTrue(_s.Equip(Index("shoes_leather")));
            Assert.AreEqual(4 + 13, _s.Defense);
            Assert.AreEqual(4 + 5, _s.MagicDefense, "INT + 장비");
            Assert.AreEqual(dex + 2, _s.Stats.dex);
            Assert.AreEqual(3, _s.Bag.Count);

            Assert.IsTrue(_s.Unequip("SHOES"));
            Assert.AreEqual(3 + 10, _s.Defense);
            Assert.AreEqual(dex, _s.Stats.dex);
            Assert.AreEqual(4, _s.Bag.Count);
            Assert.IsFalse(_s.Unequip("SHOES"), "이미 벗었다");
        }

        [Test]
        public void Weapon_RaisesAttack_AndLeavesTheHand()
        {
            _s.StartNew("warrior");
            FieldHelper.Learn(_s);
            var model = _go.GetComponent<HumanoidModel>();
            _s.AttackRange(out _, out int armed);
            Assert.AreEqual("sword1h", model.WeaponKind);

            Assert.IsTrue(_s.Unequip("WEAPON"));
            _s.AttackRange(out _, out int bare);
            Assert.Less(bare, armed);
            Assert.IsNull(_s.WeaponKind);
            Assert.IsNull(model.Weapon);

            var skills = _go.AddComponent<PlayerSkills>();
            Assert.IsFalse(skills.TryCast(0), "무기 없이는 스킬을 쓸 수 없다");

            while (_s.Level < 10) _s.AddExp(_s.Exp.NeedFor(_s.Level));   // 카알 대검은 Lv 10
            Assert.IsTrue(_s.Equip(Index("sword_kaal")));
            Assert.AreEqual("sword1h", model.WeaponKind);
            Assert.IsTrue(skills.TryCast(0));
        }

        [Test]
        public void Defense_ReducesDamage()
        {
            _s.StartNew("warrior");
            FieldHelper.Learn(_s);
            _s.InvincibleSeconds = 0f;
            int hp = _s.Hp;
            _s.TakeDamage(20);
            int bare = hp - _s.Hp;

            _s.Equip(Index("cap_leather"));
            _s.Equip(Index("clothes_leather"));
            _s.Equip(Index("pants_leather"));
            hp = _s.Hp;
            _s.TakeDamage(20);
            Assert.Less(hp - _s.Hp, bare);
        }

        [Test]
        public void Armor_ShowsOnBody_AndComesOff()
        {
            _s.StartNew("warrior");
            FieldHelper.Learn(_s);
            var model = _go.GetComponent<HumanoidModel>();
            Assert.AreEqual(0, model.Worn.Count);
            int bare = model.GetComponentsInChildren<Renderer>().Length;

            foreach (var id in new[] { "cap_leather", "clothes_leather", "pants_leather", "shoes_leather", "gloves_work" })
                Assert.IsTrue(_s.Equip(Index(id)), id);
            Assert.AreEqual(5, model.Worn.Count);
            Assert.Greater(model.GetComponentsInChildren<Renderer>().Length, bare);

            var save = _s.ToSave();
            foreach (var slot in new[] { "CAP", "CLOTHES", "PANTS", "SHOES", "GLOVES" }) Assert.IsTrue(_s.Unequip(slot), slot);
            Assert.AreEqual(0, model.Worn.Count);
            Assert.AreEqual(bare, model.GetComponentsInChildren<Renderer>().Length);

            _s.ApplySave(save);
            Assert.AreEqual(5, model.Worn.Count, "불러오면 입은 모습도 돌아온다");
            _s.StartNew("warrior");
            FieldHelper.Learn(_s);
            Assert.AreEqual(0, model.Worn.Count);
        }

        [Test]
        public void Potion_Restores_AndRunsOut()
        {
            _s.StartNew("warrior");
            FieldHelper.Learn(_s);
            _s.InvincibleSeconds = 0f;
            Assert.AreEqual(2, _s.Potions.Count);
            Assert.AreEqual(30, _s.Potions[0].count);
            foreach (var k in _s.Potions) Assert.IsNotNull(ItemUi.Icon(k.data.icon), k.data.id);

            Assert.IsFalse(_s.UsePotion(0), "HP 가 가득이면 마시지 않는다");
            _s.TakeDamage(40);
            int hp = _s.Hp;
            Assert.IsTrue(_s.UsePotion(0));
            Assert.AreEqual(Mathf.Min(_s.MaxHp, hp + 50), _s.Hp);
            Assert.AreEqual(29, _s.Potions[0].count);

            _s.SpendMp(10);
            Assert.IsTrue(_s.UsePotion(1));
            Assert.AreEqual(_s.MaxMp, _s.Mp);

            var save = _s.ToSave();
            _s.StartNew("warrior");
            FieldHelper.Learn(_s);
            _s.ApplySave(save);
            Assert.AreEqual(29, _s.Potions[0].count);

            save.potionCounts = new[] { 1, 0 };
            _s.ApplySave(save);
            Assert.AreEqual(1, _s.Potions.Count);
            _s.TakeDamage(20);
            Assert.IsTrue(_s.UsePotion(0));
            Assert.AreEqual(0, _s.Potions.Count, "다 마시면 칸이 빈다");

            save.hasPotions = false;                      // 물약이 없던 예전 저장
            _s.ApplySave(save);
            Assert.AreEqual(2, _s.Potions.Count);
        }

        [Test]
        public void Save_KeepsEquipment_AndOldSaveGetsStartItems()
        {
            _s.StartNew("warrior");
            FieldHelper.Learn(_s);
            _s.Equip(Index("cap_leather"));
            _s.Unequip("WEAPON");
            var save = _s.ToSave();

            _s.StartNew("warrior");
            FieldHelper.Learn(_s);
            _s.ApplySave(save);
            Assert.AreEqual("cap_leather", _s.Equipped("CAP").id);
            Assert.IsNull(_s.Equipped("WEAPON"));
            Assert.AreEqual(5, _s.Bag.Count);

            save.hasItems = false;                        // 장비가 없던 예전 저장
            _s.ApplySave(save);
            Assert.IsNotNull(_s.Equipped("WEAPON"));
            Assert.IsNull(_s.Equipped("CAP"));
        }
    }
}

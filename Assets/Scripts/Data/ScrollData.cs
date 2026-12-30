using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>장비를 강화하는 주문서 한 종류.</summary>
    [Serializable]
    public class ScrollData
    {
        public string id, name, icon;
        /// <summary>성공 확률(%). 10, 60, 100.</summary>
        public int rate;
        /// <summary>바를 수 있는 부위. 무기면 weaponKind 까지 맞아야 한다.</summary>
        public string slot, weaponKind = "";
        /// <summary>상점에서 살 때의 값(메소).</summary>
        public int price;
        /// <summary>성공하면 장비에 더하는 능력치.</summary>
        public int attack, magicAttack, defense, magicDefense, str, dex, intel, luk, accuracy, evasion, speed, jump, hp, mp;

        public bool Fits(ItemData item) =>
            item != null && item.slot == slot && (slot != "WEAPON" || item.weaponKind == weaponKind);

        /// <summary>item 의 능력치에 이 주문서의 값을 더한다.</summary>
        public void AddTo(ItemData item)
        {
            item.attack += attack; item.magicAttack += magicAttack; item.defense += defense; item.magicDefense += magicDefense;
            item.str += str; item.dex += dex; item.intel += intel; item.luk += luk;
            item.accuracy += accuracy; item.evasion += evasion; item.speed += speed; item.jump += jump; item.hp += hp; item.mp += mp;
        }

        /// <summary>성공할 때 오르는 능력의 (이름, 값).</summary>
        public IEnumerable<(string stat, int value)> Bonuses()
        {
            var all = new[]
            {
                ("MaxHP", hp), ("MaxMP", mp), ("STR", str), ("DEX", dex), ("INT", intel), ("LUK", luk), ("공격력", attack), ("마력", magicAttack),
                ("물리방어력", defense), ("마법방어력", magicDefense), ("명중률", accuracy), ("회피율", evasion), ("이동속도", speed), ("점프력", jump)
            };
            foreach (var (stat, value) in all)
                if (value != 0) yield return (stat, value);
        }
    }

    /// <summary>부위별 강화 가능 횟수.</summary>
    [Serializable]
    public class SlotUpgrades
    {
        public string slot;
        public int count;
    }

    /// <summary>Resources/Game/scrolls.json.</summary>
    [Serializable]
    public class ScrollDatabase
    {
        public List<SlotUpgrades> slots = new List<SlotUpgrades>();
        public List<ScrollData> scrolls = new List<ScrollData>();

        static ScrollDatabase _values;

        public static ScrollDatabase Values
        {
            get
            {
                if (_values != null) return _values;
                var asset = Resources.Load<TextAsset>("Game/scrolls");
                return _values = asset != null ? JsonUtility.FromJson<ScrollDatabase>(asset.text) : new ScrollDatabase();
            }
        }

        public ScrollData Find(string id) => scrolls.Find(s => s.id == id);

        /// <summary>slot 장비를 강화할 수 있는 횟수. 강화할 수 없는 부위는 0.</summary>
        public int MaxUpgrades(string slot) => slots.Find(s => s.slot == slot)?.count ?? 0;
    }
}

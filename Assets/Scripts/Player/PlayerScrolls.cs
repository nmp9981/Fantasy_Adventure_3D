using System.Collections.Generic;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>가방의 주문서 한 칸.</summary>
    public class ScrollStack
    {
        public ScrollData data;
        public int count;
    }

    // 주문서: 가방에 쌓이고, 장비에 바르면 성공 여부와 관계없이 한 장이 사라지고 강화 횟수가 하나 준다.
    public partial class PlayerStats
    {
        readonly List<ScrollStack> _scrolls = new List<ScrollStack>();
        /// <summary>가방의 주문서. 다 쓴 칸은 없어진다.</summary>
        public IReadOnlyList<ScrollStack> Scrolls => _scrolls;

        public int ScrollCount(string id) => _scrolls.Find(k => k.data.id == id)?.count ?? 0;

        /// <summary>주문서 하나를 얻고 알림을 띄운다. 모르는 id 면 false.</summary>
        public bool AddScroll(string id)
        {
            if (!PutScroll(id)) return false;
            Feed.Add($"아이템을 얻었습니다 ({ScrollDatabase.Values.Find(id).name})", UnityEngine.Time.time);
            return true;
        }

        bool PutScroll(string id, int count = 1)
        {
            var data = ScrollDatabase.Values.Find(id);
            if (data == null || count < 1) return false;
            var stack = _scrolls.Find(k => k.data.id == id);
            if (stack != null) stack.count += count;
            else _scrolls.Add(new ScrollStack { data = data, count = count });
            return true;
        }

        /// <summary>item 에 남은 강화 횟수.</summary>
        public int UpgradesLeft(ItemData item) =>
            item == null ? 0 : System.Math.Max(0, ScrollDatabase.Values.MaxUpgrades(item.slot) - item.upgrades);

        /// <summary>주문서를 바를 수 있는 내 장비. 착용 중인 것이 앞에 온다.</summary>
        public List<ItemData> ScrollTargets(ScrollData scroll)
        {
            var list = new List<ItemData>();
            foreach (var item in _equipped.Values) if (scroll.Fits(item)) list.Add(item);
            foreach (var item in _bag) if (scroll.Fits(item)) list.Add(item);
            return list;
        }

        /// <summary>
        /// id 주문서를 target 에 바른다. 바를 수 없으면 주문서를 쓰지 않고 false.
        /// 바르면 true 이고 result 에 성공했는지와 알릴 말을 담는다.
        /// </summary>
        public bool UseScroll(string id, ItemData target, out bool success, out string result)
        {
            success = false; result = "";
            var stack = _scrolls.Find(k => k.data.id == id);
            if (!Ready || Dead || stack == null || target == null) return false;
            int at = _bag.IndexOf(target);
            bool worn = Equipped(target.slot) == target;
            if (at < 0 && !worn) return false;
            if (!stack.data.Fits(target)) { result = "이 장비에는 바를 수 없습니다"; return false; }
            if (UpgradesLeft(target) <= 0) { result = "강화할 수 있는 횟수가 남지 않았습니다"; return false; }

            // 같은 장비를 여럿이 함께 쓰므로, 처음 강화할 때 이 장비만의 사본을 만든다.
            var item = target.upgrades > 0 ? target : target.Copy();
            item.upgrades++;
            success = Fantasy.Combat.CombatRules.Chance(stack.data.rate / 100f);
            if (success) { item.successes++; stack.data.AddTo(item); }
            if (worn) _equipped[item.slot] = item;
            else _bag[at] = item;
            result = success ? $"{stack.data.name} 성공" : $"{stack.data.name} 실패";
            if (--stack.count <= 0) _scrolls.Remove(stack);
            if (worn) OnEquipmentChanged();
            return true;
        }

        /// <summary>index 번째 주문서를 count 장 판다.</summary>
        public bool SellScroll(int index, int count = 1)
        {
            if (!Ready || Dead || index < 0 || index >= _scrolls.Count) return false;
            var stack = _scrolls[index];
            if (count < 1 || count > stack.count) return false;
            Meso += (long)SellPrice(stack.data.price) * count;
            if ((stack.count -= count) <= 0) _scrolls.RemoveAt(index);
            return true;
        }

        // 내 직업이 쓸 수 없는 무기의 주문서는 상점에 내놓지 않는다.
        bool SellsToMe(ScrollData scroll) =>
            scroll.slot != "WEAPON" || Items.items.Exists(i => i.weaponKind == scroll.weaponKind && i.Fits(Class.id));

        void LoadScrolls(PlayerSave s)
        {
            _scrolls.Clear();
            for (int i = 0; s.scrolls != null && s.scrollCounts != null && i < s.scrolls.Length && i < s.scrollCounts.Length; i++)
                PutScroll(s.scrolls[i], s.scrollCounts[i]);
        }

        // 저장해 둔 강화 내용을 장비 사본에 되살린다.
        static ItemData Restore(ItemData item, ItemUpgrade[] saved, int i)
        {
            if (item == null || saved == null || i >= saved.Length || saved[i] == null || saved[i].upgrades <= 0) return item;
            var copy = item.Copy();
            saved[i].ApplyTo(copy);
            return copy;
        }

        // 강화한 장비가 원래 값보다 얼마나 늘었는지 저장한다.
        ItemUpgrade Record(ItemData item) =>
            item.upgrades > 0 ? ItemUpgrade.Of(item, Items.Find(item.id)) : new ItemUpgrade();
    }
}

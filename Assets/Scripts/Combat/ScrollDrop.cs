using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>몬스터가 떨어뜨린 주문서. 주우면 아이템창 "소비" 탭에 하나 더해진다.</summary>
    public class ScrollDrop : Drop
    {
        public static readonly List<ScrollDrop> All = new List<ScrollDrop>();

        public ScrollData Scroll { get; private set; }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>ground(바닥 위치)에 id 주문서를 떨어뜨린다. 모르는 id 면 null.</summary>
        public static ScrollDrop Spawn(Vector3 ground, string id)
        {
            var data = ScrollDatabase.Values.Find(id);
            if (data == null) return null;
            var drop = Create<ScrollDrop>("Scroll_" + id, ground);
            drop.Scroll = data;
            drop.ShowIcon(Fantasy.UI.ItemUi.Icon(data.icon), 0.6f);
            return drop;
        }

        protected override Color PickupColor => new Color(1f, 0.92f, 0.7f);

        protected override void Collect(PlayerStats player) => player.AddScroll(Scroll.id);
    }
}

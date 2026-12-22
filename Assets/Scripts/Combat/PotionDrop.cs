using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>몬스터가 떨어뜨린 물약. 주우면 아이템창 "소비" 탭에 하나 더해진다.</summary>
    public class PotionDrop : Drop
    {
        public static readonly List<PotionDrop> All = new List<PotionDrop>();
        static ItemDatabase _items;

        public PotionData Potion { get; private set; }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>ground(바닥 위치)에 id 물약을 떨어뜨린다. 모르는 id 면 null.</summary>
        public static PotionDrop Spawn(Vector3 ground, string id)
        {
            _items ??= ItemDatabase.Load();
            var data = _items.FindPotion(id);
            if (data == null) return null;
            var drop = Create<PotionDrop>("Potion_" + id, ground);
            drop.Potion = data;
            PotionModel.Build(data, drop.transform);
            return drop;
        }

        protected override Color PickupColor => new Color(0.75f, 0.9f, 1f);

        protected override void Collect(PlayerStats player) => player.AddPotion(Potion.id);
    }
}

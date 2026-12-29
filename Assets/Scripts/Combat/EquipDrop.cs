using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>몬스터가 떨어뜨린 장비. 아이콘이 화면을 향한 채 떠 있고, 주우면 아이템창 "장비" 탭에 들어간다. 가방이 가득 차면 바닥에 남는다.</summary>
    public class EquipDrop : Drop
    {
        public static readonly List<EquipDrop> All = new List<EquipDrop>();
        static ItemDatabase _items;
        /// <summary>바닥에 보이는 아이콘의 한 변(m).</summary>
        const float Size = 0.7f;

        public ItemData Item { get; private set; }
        Sprite _sprite;
        Transform _picture;
        bool _warned;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void OnDestroy() { if (_sprite != null) Destroy(_sprite); }

        /// <summary>ground(바닥 위치)에 id 장비를 떨어뜨린다. 모르는 id 면 null.</summary>
        public static EquipDrop Spawn(Vector3 ground, string id)
        {
            _items ??= ItemDatabase.Load();
            var data = _items.Find(id);
            if (data == null) return null;
            var drop = Create<EquipDrop>("Equip_" + id, ground);
            drop.Item = data;
            var icon = Fantasy.UI.ItemUi.Icon(data.icon);
            if (icon != null)
            {
                var picture = new GameObject("Icon").AddComponent<SpriteRenderer>();
                picture.transform.SetParent(drop.transform, false);
                drop._sprite = Sprite.Create(icon, new Rect(0, 0, icon.width, icon.height), new Vector2(0.5f, 0.5f), icon.width / Size);
                picture.sprite = drop._sprite;
                drop._picture = picture.transform;
            }
            return drop;
        }

        // 다른 드롭처럼 물체가 돌아도, 납작한 아이콘은 늘 화면을 향하게 한다.
        void LateUpdate()
        {
            var cam = Camera.main;
            if (_picture != null && cam != null) _picture.rotation = cam.transform.rotation;
        }

        protected override Color PickupColor => new Color(1f, 0.8f, 1f);

        protected override bool CanCollect(PlayerStats player)
        {
            if (player.HasBagRoom) return true;
            if (!_warned) player.Feed.Add("장비 아이템창이 가득 찼습니다", Time.time);
            _warned = true;
            return false;
        }

        protected override void Collect(PlayerStats player) => player.AddEquip(Item.id);
    }
}

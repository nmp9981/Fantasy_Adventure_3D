using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>몬스터가 떨어뜨린 전리품. 주우면 아이템창 "기타" 탭에 하나 더해진다.</summary>
    public class EtcDrop : Drop
    {
        public static readonly List<EtcDrop> All = new List<EtcDrop>();
        static ItemDatabase _items;

        public EtcData Etc { get; private set; }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>ground(바닥 위치)에 id 전리품을 떨어뜨린다. 모르는 id 면 null.</summary>
        public static EtcDrop Spawn(Vector3 ground, string id)
        {
            _items ??= ItemDatabase.Load();
            var data = _items.FindEtc(id);
            if (data == null) return null;
            var drop = Create<EtcDrop>("Etc_" + id, ground);
            drop.Etc = data;
            // 젤리는 입체 모양, 몬스터 전리품은 아이템창과 같은 아이콘으로 보인다.
            if (id.StartsWith("etc_jelly_")) BuildModel(data, drop.transform);
            else drop.ShowIcon(Fantasy.UI.ItemUi.Icon(data.icon), 0.6f);
            return drop;
        }

        // 눈이 없는 말랑한 젤리 조각: 둥근 아래, 뾰족한 위, 반짝임
        static void BuildModel(EtcData data, Transform parent)
        {
            var t = new GameObject("EtcModel_" + data.id).transform;
            t.SetParent(parent, false);
            MesoModel.Part(t, PrimitiveType.Sphere, "Body", new Vector3(0f, -0.08f, 0f), new Vector3(0.5f, 0.34f, 0.5f), data.color);
            MesoModel.Part(t, PrimitiveType.Sphere, "Top", new Vector3(0f, 0.06f, 0f), new Vector3(0.3f, 0.24f, 0.3f), data.color);
            MesoModel.Part(t, PrimitiveType.Sphere, "Tip", new Vector3(0.04f, 0.18f, 0f), new Vector3(0.13f, 0.14f, 0.13f), data.color);
            MesoModel.Part(t, PrimitiveType.Sphere, "Shine", new Vector3(-0.11f, -0.02f, -0.22f), new Vector3(0.08f, 0.11f, 0.06f), "#ffffff");
        }

        protected override Color PickupColor => new Color(0.85f, 1f, 0.85f);

        protected override void Collect(PlayerStats player) => player.AddEtc(Etc.id);
    }
}

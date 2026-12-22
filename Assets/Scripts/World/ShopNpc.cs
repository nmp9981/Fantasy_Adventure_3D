using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.World
{
    /// <summary>마을의 상점 주인. 더블클릭하면 상점 창이 열린다(창은 HUD 가 띄운다).</summary>
    public class ShopNpc : MonoBehaviour
    {
        /// <summary>지금 맵에 있는 상점 주인들.</summary>
        public static readonly List<ShopNpc> All = new List<ShopNpc>();
        /// <summary>머리 위에 보이는 이름.</summary>
        public string displayName = "상인";

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>root 아래 바닥의 (x, z)에 앞(-Z, 카메라 쪽)을 보고 선 상점 주인을 만든다.</summary>
        public static ShopNpc Create(Transform root, string displayName, float x, float z)
        {
            var go = new GameObject("ShopNpc");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(x, 1f, z);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Dress(go);
            var npc = go.AddComponent<ShopNpc>();
            npc.displayName = displayName;
            return npc;
        }

        /// <summary>상점 주인의 모습(청록색 옷, 앞치마, 빨간 머릿수건)을 입힌다. 상점 창의 초상화도 이것을 쓴다.</summary>
        public static void Dress(GameObject go)
        {
            var model = go.AddComponent<HumanoidModel>();
            model.Apply(new Color(0.16f, 0.62f, 0.6f));
            var material = model.GetComponentInChildren<Renderer>().sharedMaterial;
            var body = go.transform.Find("Model");
            var cream = new Color(0.98f, 0.93f, 0.78f);
            var red = new Color(0.82f, 0.2f, 0.22f);

            void Add(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
            {
                var part = GameObject.CreatePrimitive(type);
                part.name = "NpcDress";
                DestroyImmediate(part.GetComponent<Collider>());
                part.transform.SetParent(parent, false);
                part.transform.localPosition = pos; part.transform.localScale = scale;
                var r = part.GetComponent<MeshRenderer>();
                r.sharedMaterial = material;
                var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", color); r.SetPropertyBlock(block);
            }

            Add(body, PrimitiveType.Cube, new Vector3(0f, -0.3f, 0.215f), new Vector3(0.34f, 0.32f, 0.04f), cream);
            Add(body, PrimitiveType.Sphere, new Vector3(0f, -0.32f, 0.245f), new Vector3(0.18f, 0.12f, 0.03f), red);
            Add(model.Head, PrimitiveType.Sphere, new Vector3(0f, 0.27f, -0.06f), new Vector3(1.1f, 0.58f, 1.06f), red);
            Add(model.Head, PrimitiveType.Sphere, new Vector3(0.44f, 0.3f, -0.3f), new Vector3(0.28f, 0.22f, 0.22f), red);
        }

        /// <summary>마우스 광선이 상점 주인에게 닿는가.</summary>
        public bool Hit(Ray ray) =>
            new Bounds(transform.position + Vector3.up * 0.05f, new Vector3(1.2f, 2.3f, 1f)).IntersectRay(ray);
    }
}

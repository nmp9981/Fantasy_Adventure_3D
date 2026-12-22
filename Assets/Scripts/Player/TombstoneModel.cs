using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Player
{
    /// <summary>도형으로 만든 묘비. 윗부분이 둥근 돌판에 십자가와 새긴 글줄이 있고, 두 단 받침 위에 선다.</summary>
    public static class TombstoneModel
    {
        static readonly Color Stone = new Color(0.74f, 0.72f, 0.66f);
        static readonly Color Edge = new Color(0.86f, 0.85f, 0.8f);
        static readonly Color Base = new Color(0.92f, 0.92f, 0.9f);
        static readonly Color Carved = new Color(0.34f, 0.29f, 0.26f);

        /// <summary>바닥 가운데가 원점이고 앞면이 -Z(카메라 쪽)인 묘비를 만든다. 재질은 부른 쪽이 버린다.</summary>
        public static GameObject Build(Material material)
        {
            var root = new GameObject("Tombstone");

            void Add(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Color color, float turnX = 0f)
            {
                var part = GameObject.CreatePrimitive(type);
                part.name = name;
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = pos; part.transform.localScale = scale;
                part.transform.localRotation = Quaternion.Euler(turnX, 0f, 0f);
                var r = part.GetComponent<MeshRenderer>();
                r.sharedMaterial = material;
                var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", color); r.SetPropertyBlock(block);
            }

            // 받침 두 단
            Add("BaseLow", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(1.3f, 0.16f, 0.6f), Base);
            Add("BaseHigh", PrimitiveType.Cube, new Vector3(0f, 0.21f, 0f), new Vector3(1.05f, 0.1f, 0.48f), Edge);

            // 돌판: 네모난 몸에 눕힌 원기둥으로 둥근 머리를 얹는다.
            Add("Slab", PrimitiveType.Cube, new Vector3(0f, 0.74f, 0f), new Vector3(0.86f, 0.96f, 0.24f), Stone);
            Add("SlabTop", PrimitiveType.Cylinder, new Vector3(0f, 1.22f, 0f), new Vector3(0.86f, 0.12f, 0.5f), Stone, 90f);

            const float front = -0.13f;
            Add("CrossV", PrimitiveType.Cube, new Vector3(0f, 1.21f, front), new Vector3(0.08f, 0.32f, 0.03f), Carved);
            Add("CrossH", PrimitiveType.Cube, new Vector3(0f, 1.26f, front), new Vector3(0.24f, 0.08f, 0.03f), Carved);
            float[] widths = { 0.6f, 0.52f, 0.62f, 0.46f, 0.56f };
            for (int i = 0; i < widths.Length; i++)
                Add("Line", PrimitiveType.Cube, new Vector3(0f, 0.95f - i * 0.13f, front), new Vector3(widths[i], 0.035f, 0.03f), Carved);
            return root;
        }
    }
}

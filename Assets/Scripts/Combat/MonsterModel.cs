using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>
    /// 카툰풍 몬스터 모습. 둥근 몸에 큰 눈·볼·손발을 붙이고, 종류마다 머리 장식이 다르다.
    /// 옆에서 볼 때도 얼굴이 보이도록 카메라 쪽으로 반쯤 돌린다.
    /// </summary>
    public class MonsterModel : MonoBehaviour
    {
        static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        Transform _look;

        /// <summary>몸통 구(body)에 kind("sprout", "horn", "cap") 모습을 입힌다.</summary>
        public static void Build(GameObject body, string kind, Color color)
        {
            body.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            body.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
            var look = new GameObject("Look_" + kind).transform;
            look.SetParent(body.transform, false);
            body.AddComponent<MonsterModel>()._look = look;

            var light = Color.Lerp(color, Color.white, 0.65f);
            var deep = Color.Lerp(color, Color.black, 0.3f);
            var dark = new Color(0.14f, 0.08f, 0.1f);
            var white = Color.white;

            Transform Add(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color c, float tilt = 0f)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                var col = go.GetComponent<Collider>();
                col.enabled = false; Destroy(col);
                go.transform.SetParent(look, false);
                go.transform.localPosition = pos; go.transform.localScale = scale;
                go.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                go.GetComponent<MeshRenderer>().sharedMaterial = Mat(c);
                return go.transform;
            }

            Add(PrimitiveType.Sphere, "Belly", new Vector3(0f, -0.18f, 0.22f), new Vector3(0.66f, 0.52f, 0.6f), light);
            foreach (int side in new[] { -1, 1 })
            {
                Add(PrimitiveType.Sphere, "Eye", new Vector3(side * 0.17f, 0.11f, 0.46f), new Vector3(0.18f, 0.23f, 0.08f), dark);
                Add(PrimitiveType.Sphere, "Glint", new Vector3(side * 0.17f + 0.035f, 0.17f, 0.505f), new Vector3(0.07f, 0.08f, 0.03f), white);
                Add(PrimitiveType.Sphere, "Cheek", new Vector3(side * 0.31f, -0.04f, 0.41f), new Vector3(0.13f, 0.07f, 0.05f), new Color(1f, 0.5f, 0.55f));
                Add(PrimitiveType.Sphere, "Foot", new Vector3(side * 0.23f, -0.43f, 0.12f), new Vector3(0.3f, 0.17f, 0.4f), deep);
                Add(PrimitiveType.Sphere, "Hand", new Vector3(side * 0.51f, -0.1f, 0.06f), new Vector3(0.17f, 0.27f, 0.19f), color, side * 35f);
            }
            Add(PrimitiveType.Sphere, "Mouth", new Vector3(0f, -0.07f, 0.53f), new Vector3(0.11f, 0.08f, 0.04f), new Color(0.6f, 0.16f, 0.22f));

            if (kind == "horn")
            {
                var bone = new Color(1f, 0.93f, 0.75f);
                foreach (int side in new[] { -1, 1 })
                {
                    Add(PrimitiveType.Capsule, "Horn", new Vector3(side * 0.31f, 0.47f, 0f), new Vector3(0.17f, 0.17f, 0.17f), bone, -side * 30f);
                    Add(PrimitiveType.Sphere, "HornTip", new Vector3(side * 0.41f, 0.64f, 0f), Vector3.one * 0.1f, bone);
                    Add(PrimitiveType.Sphere, "Ear", new Vector3(side * 0.49f, 0.2f, -0.02f), new Vector3(0.34f, 0.16f, 0.12f), deep, side * 25f);
                }
                Add(PrimitiveType.Sphere, "Tuft", new Vector3(0f, 0.52f, 0.06f), new Vector3(0.24f, 0.2f, 0.24f), deep);
            }
            else if (kind == "cap")
            {
                var red = new Color(0.93f, 0.32f, 0.26f);
                Add(PrimitiveType.Sphere, "Cap", new Vector3(0f, 0.43f, -0.04f), new Vector3(1.14f, 0.52f, 1.08f), red);
                Add(PrimitiveType.Sphere, "Dot", new Vector3(0f, 0.68f, 0.02f), new Vector3(0.28f, 0.1f, 0.28f), white);
                Add(PrimitiveType.Sphere, "Dot", new Vector3(-0.4f, 0.52f, 0.22f), new Vector3(0.2f, 0.14f, 0.2f), white);
                Add(PrimitiveType.Sphere, "Dot", new Vector3(0.38f, 0.5f, 0.28f), new Vector3(0.17f, 0.13f, 0.17f), white);
            }
            else
            {
                var leaf = new Color(0.45f, 0.8f, 0.25f);
                Add(PrimitiveType.Capsule, "Stem", new Vector3(0f, 0.58f, 0f), new Vector3(0.06f, 0.11f, 0.06f), new Color(0.35f, 0.55f, 0.2f));
                Add(PrimitiveType.Sphere, "Leaf", new Vector3(-0.17f, 0.72f, 0f), new Vector3(0.34f, 0.12f, 0.22f), leaf, -24f);
                Add(PrimitiveType.Sphere, "Leaf", new Vector3(0.17f, 0.72f, 0f), new Vector3(0.34f, 0.12f, 0.22f), leaf, 24f);
            }
        }

        static Material Mat(Color color)
        {
            if (Materials.TryGetValue(color, out var m) && m != null) return m;
            m = HumanoidModel.CartoonMaterial(Shader.Find("Fantasy/ToonLit"));
            m.SetColor("_BaseColor", color);
            return Materials[color] = m;
        }

        void LateUpdate()
        {
            if (_look != null)
                _look.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 180f, 0f), 0.55f);
        }
    }
}

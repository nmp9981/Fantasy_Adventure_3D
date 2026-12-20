using UnityEditor;
using UnityEngine;
using Fantasy.World;

namespace Fantasy.EditorTools
{
    /// <summary>맵 빌더들이 함께 쓰는 포탈 생성기. 빛나는 타원 소용돌이와 바닥 고리, 떠다니는 빛 알갱이.</summary>
    public static class PortalBuilder
    {
        public static Portal Create(Transform parent, string name, Vector3 pos, string targetScene, string label, Vector3 arrival, Color color)
        {
            var fx = Shader.Find("Fantasy/FxUnlit");
            Material Glow(string n, Color c)
            {
                var m = new Material(fx);
                if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                AssetDatabase.CreateAsset(m, $"Assets/Materials/Portal_{n}.mat");
                return m;
            }

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var portal = root.AddComponent<Portal>();
            portal.targetScene = targetScene; portal.label = label; portal.arrival = arrival;

            Transform Part(PrimitiveType t, string n, Vector3 local, Vector3 scale, Material m)
            {
                var g = GameObject.CreatePrimitive(t);
                g.name = n; g.transform.SetParent(root.transform, false);
                g.transform.localPosition = local; g.transform.localScale = scale;
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.GetComponent<MeshRenderer>().sharedMaterial = m;
                return g.transform;
            }

            var outer = Glow(targetScene + "_outer", new Color(color.r, color.g, color.b, 0.35f));
            var inner = Glow(targetScene + "_inner", new Color(1f, 1f, 1f, 0.45f));
            // 소용돌이: 서 있는 타원 두 겹이 서로 반대로 돌아 가로세로가 번갈아 보인다. 안쪽 빛은 옅게(하얗게 뭉치지 않게).
            var soft = Glow(targetScene + "_soft", new Color(color.r * 0.6f + 0.4f, color.g * 0.6f + 0.4f, color.b * 0.6f + 0.4f, 0.22f));
            portal.swirl = Part(PrimitiveType.Sphere, "Swirl", new Vector3(0, 1.8f, 0), new Vector3(2.4f, 3.6f, 0.12f), outer);
            portal.swirl2 = Part(PrimitiveType.Sphere, "Swirl2", new Vector3(0, 1.8f, 0.05f), new Vector3(3.4f, 2.2f, 0.12f), soft);
            Part(PrimitiveType.Sphere, "Core", new Vector3(0, 1.8f, 0.1f), new Vector3(1.0f, 1.9f, 0.15f), inner);
            // 바닥 고리 두 겹
            Part(PrimitiveType.Cylinder, "Ring", new Vector3(0, 0.05f, 0), new Vector3(3.2f, 0.02f, 3.2f), outer);
            Part(PrimitiveType.Cylinder, "RingInner", new Vector3(0, 0.07f, 0), new Vector3(2.0f, 0.02f, 2.0f), soft);

            // 문틀: 양쪽 돌기둥과 윗돌. 충돌 없음. 포탈 색을 살짝 머금은 돌.
            var stone = new Material(Shader.Find("Fantasy/ToonLit"));
            var sc = Color.Lerp(new Color(0.62f, 0.64f, 0.68f), color, 0.25f);
            stone.color = sc; stone.SetColor("_BaseColor", sc);
            stone.SetColor("_ShadeColor", Color.Lerp(sc, new Color(0.3f, 0.3f, 0.5f), 0.5f));
            AssetDatabase.CreateAsset(stone, $"Assets/Materials/Portal_{targetScene}_stone.mat");
            Part(PrimitiveType.Cube, "PillarL", new Vector3(-1.75f, 1.9f, 0), new Vector3(0.55f, 3.8f, 0.7f), stone);
            Part(PrimitiveType.Cube, "PillarR", new Vector3(1.75f, 1.9f, 0), new Vector3(0.55f, 3.8f, 0.7f), stone);
            Part(PrimitiveType.Cube, "Lintel", new Vector3(0, 3.95f, 0), new Vector3(4.4f, 0.5f, 0.8f), stone);
            Part(PrimitiveType.Cube, "PillarCapL", new Vector3(-1.75f, 3.95f, 0), new Vector3(0.8f, 0.6f, 0.9f), stone);
            Part(PrimitiveType.Cube, "PillarCapR", new Vector3(1.75f, 3.95f, 0), new Vector3(0.8f, 0.6f, 0.9f), stone);
            // 기둥 아래 발광 받침
            Part(PrimitiveType.Sphere, "GlowL", new Vector3(-1.75f, 0.15f, 0), new Vector3(0.9f, 0.3f, 0.9f), outer);
            Part(PrimitiveType.Sphere, "GlowR", new Vector3(1.75f, 0.15f, 0), new Vector3(0.9f, 0.3f, 0.9f), outer);

            // 떠다니는 빛 알갱이 8개(Portal 이 위아래로 흔든다)
            var sparks = new Transform[8];
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = Part(PrimitiveType.Sphere, "Spark", new Vector3(Mathf.Lerp(-1.2f, 1.2f, i / 7f), 0.8f + (i % 4) * 0.8f, 0.25f), Vector3.one * (0.14f + (i % 3) * 0.04f), inner);
            portal.sparks = sparks;
            return portal;
        }
    }
}

using UnityEngine;

namespace Fantasy.World
{
    /// <summary>포탈 모양을 코드로 만든다: 서로 반대로 도는 빛 타원 두 겹, 바닥 고리, 돌 문틀, 떠다니는 빛 알갱이.</summary>
    public static class PortalVisual
    {
        public static Portal Create(Transform parent, MapMaterials mats, Material toonBase, Material fxBase, string name, Vector3 pos, Color color, bool flat = false)
        {
            Material Glow(Color c)
            {
                var m = new Material(fxBase); m.SetColor("_Color", c);
                mats.list.Add(m); return m;
            }
            var outer = Glow(new Color(color.r, color.g, color.b, 0.35f));
            var inner = Glow(new Color(1f, 1f, 1f, 0.45f));
            var soft = Glow(new Color(color.r * 0.6f + 0.4f, color.g * 0.6f + 0.4f, color.b * 0.6f + 0.4f, 0.22f));

            var stone = new Material(toonBase);
            var sc = Color.Lerp(new Color(0.62f, 0.64f, 0.68f), color, 0.25f);
            stone.color = sc; stone.SetColor("_BaseColor", sc);
            stone.SetColor("_ShadeColor", Color.Lerp(sc, new Color(0.3f, 0.3f, 0.5f), 0.5f));
            mats.list.Add(stone);

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var portal = root.AddComponent<Portal>();

            Transform Part(PrimitiveType t, string n, Vector3 local, Vector3 scale, Material m)
            {
                var g = GameObject.CreatePrimitive(t);
                g.name = n; g.transform.SetParent(root.transform, false);
                g.transform.localPosition = local; g.transform.localScale = scale;
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.GetComponent<MeshRenderer>().sharedMaterial = m;
                return g.transform;
            }

            // 카메라 쪽에 둔 문은 화면을 가리지 않게 바닥 고리, 비치는 빛기둥, 빛 알갱이만 만든다.
            if (flat)
            {
                portal.halfExtents = new Vector3(1.4f, 2.4f, 1.2f);
                Part(PrimitiveType.Cylinder, "Ring", new Vector3(0, 0.06f, 0), new Vector3(3f, 0.02f, 3f), outer);
                Part(PrimitiveType.Cylinder, "RingInner", new Vector3(0, 0.09f, 0), new Vector3(1.9f, 0.02f, 1.9f), soft);
                Part(PrimitiveType.Cylinder, "Core", new Vector3(0, 0.12f, 0), new Vector3(0.9f, 0.02f, 0.9f), inner);
                // 화면 아래에 가려지지 않게, 뒤가 비치는 빛기둥을 세운다.
                Part(PrimitiveType.Cylinder, "Beam", new Vector3(0, 1.3f, 0), new Vector3(1.3f, 1.2f, 1.3f), Glow(new Color(color.r, color.g, color.b, 0.09f)));
                Part(PrimitiveType.Cylinder, "BeamCore", new Vector3(0, 1.0f, 0), new Vector3(0.4f, 0.9f, 0.4f), Glow(new Color(color.r, color.g, color.b, 0.12f)));
                var low = new Transform[8];
                for (int i = 0; i < low.Length; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    low[i] = Part(PrimitiveType.Sphere, "Spark", new Vector3(Mathf.Cos(a) * 1.1f, 0.7f + (i % 4) * 0.55f, Mathf.Sin(a) * 1.1f), Vector3.one * 0.18f, inner);
                }
                portal.sparks = low;
                return portal;
            }

            portal.swirl = Part(PrimitiveType.Sphere, "Swirl", new Vector3(0, 1.8f, 0), new Vector3(2.4f, 3.6f, 0.12f), outer);
            portal.swirl2 = Part(PrimitiveType.Sphere, "Swirl2", new Vector3(0, 1.8f, 0.05f), new Vector3(3.4f, 2.2f, 0.12f), soft);
            Part(PrimitiveType.Sphere, "Core", new Vector3(0, 1.8f, 0.1f), new Vector3(1.0f, 1.9f, 0.15f), inner);
            Part(PrimitiveType.Cylinder, "Ring", new Vector3(0, 0.05f, 0), new Vector3(3.2f, 0.02f, 3.2f), outer);
            Part(PrimitiveType.Cylinder, "RingInner", new Vector3(0, 0.07f, 0), new Vector3(2.0f, 0.02f, 2.0f), soft);

            Part(PrimitiveType.Cube, "PillarL", new Vector3(-1.75f, 1.9f, 0), new Vector3(0.55f, 3.8f, 0.7f), stone);
            Part(PrimitiveType.Cube, "PillarR", new Vector3(1.75f, 1.9f, 0), new Vector3(0.55f, 3.8f, 0.7f), stone);
            Part(PrimitiveType.Cube, "Lintel", new Vector3(0, 3.95f, 0), new Vector3(4.4f, 0.5f, 0.8f), stone);
            Part(PrimitiveType.Cube, "PillarCapL", new Vector3(-1.75f, 3.95f, 0), new Vector3(0.8f, 0.6f, 0.9f), stone);
            Part(PrimitiveType.Cube, "PillarCapR", new Vector3(1.75f, 3.95f, 0), new Vector3(0.8f, 0.6f, 0.9f), stone);
            Part(PrimitiveType.Sphere, "GlowL", new Vector3(-1.75f, 0.15f, 0), new Vector3(0.9f, 0.3f, 0.9f), outer);
            Part(PrimitiveType.Sphere, "GlowR", new Vector3(1.75f, 0.15f, 0), new Vector3(0.9f, 0.3f, 0.9f), outer);

            var sparks = new Transform[8];
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = Part(PrimitiveType.Sphere, "Spark", new Vector3(Mathf.Lerp(-1.2f, 1.2f, i / 7f), 0.8f + (i % 4) * 0.8f, 0.25f), Vector3.one * (0.14f + (i % 3) * 0.04f), inner);
            portal.sparks = sparks;
            return portal;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Player
{
    /// <summary>
    /// 직업 무기 모양을 도형과 납작한 다각형 메시로 만든다(sword, wand, bow, claw).
    /// 손잡이가 원점이고 날 끝이 +Z, 납작한 면이 X 축을 향한다. 활은 날개가 ±Z, 시위가 +Y 쪽이다.
    /// </summary>
    public static class WeaponModel
    {
        static readonly Color Outline = new Color(0.1f, 0.08f, 0.1f);

        /// <summary>kind 에 해당하는 무기를 parent 아래에 만든다. 모르는 종류면 null.</summary>
        public static Transform Build(string kind, Transform parent, Material mat)
        {
            if (kind != "sword" && kind != "wand" && kind != "bow" && kind != "claw") return null;
            var root = new GameObject("Weapon_" + kind).transform;
            root.SetParent(parent, false);
            switch (kind)
            {
                case "sword": Sword(root, mat); break;
                case "wand": Wand(root, mat); break;
                case "bow": Bow(root, mat); break;
                default: Claw(root, mat); break;
            }
            return root;
        }

        static Material _shotMat;
        static Material ShotMaterial => _shotMat != null ? _shotMat
            : _shotMat = new Material(Shader.Find("Fantasy/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit"));

        /// <summary>날아가는 화살을 parent 아래에 만든다. 촉이 +Z.</summary>
        public static void BuildArrow(Transform parent)
        {
            var m = ShotMaterial;
            Box(parent, m, "Shaft", Vector3.zero, new Vector3(0.05f, 0.05f, 0.9f), Hex("#c98c3f"));
            Plate(parent, m, "Head", 0.05f, Hex("#e8ebf2"), P(0.42f, -0.09f), P(0.42f, 0.09f), P(0.66f, 0f));
            Plate(parent, m, "Feather_Upper", 0.03f, Hex("#f4f4f4"), P(-0.5f, 0.02f), P(-0.46f, 0.12f), P(-0.3f, 0.02f));
            Plate(parent, m, "Feather_Lower", 0.03f, Hex("#f4f4f4"), P(-0.5f, -0.02f), P(-0.3f, -0.02f), P(-0.46f, -0.12f));
        }

        // 카알 대검: 긴 은빛 날, 은색 날밑, 갈색 손잡이
        static void Sword(Transform t, Material m)
        {
            Plate(t, m, "Blade", 0.06f, Hex("#c9ccd4"), P(0.12f, -0.085f), P(0.12f, 0.085f), P(0.86f, 0.085f), P(1.04f, -0.02f), P(0.92f, -0.085f));
            Plate(t, m, "Edge", 0.075f, Hex("#ffffff"), P(0.12f, -0.085f), P(0.12f, -0.02f), P(0.98f, -0.02f), P(0.92f, -0.085f));
            Box(t, m, "Guard", new Vector3(0, 0, 0.09f), new Vector3(0.11f, 0.32f, 0.06f), Hex("#b9bfcc"));
            Box(t, m, "Grip", new Vector3(0, 0, -0.07f), new Vector3(0.075f, 0.085f, 0.28f), Hex("#a8743a"));
            Ball(t, m, "Pommel", new Vector3(0, 0, -0.23f), Vector3.one * 0.11f, Hex("#d8dbe2"));
        }

        // 우드 완드: 곧은 나무 막대, 손잡이 쪽에 짙은 띠
        static void Wand(Transform t, Material m)
        {
            Box(t, m, "Stick", new Vector3(0, 0, 0.24f), new Vector3(0.08f, 0.08f, 0.72f), Hex("#9a5f22"));
            Box(t, m, "Grain", new Vector3(0, 0.025f, 0.28f), new Vector3(0.085f, 0.035f, 0.62f), Hex("#b8782f"));
            Box(t, m, "Band", new Vector3(0, 0, 0.08f), new Vector3(0.095f, 0.095f, 0.04f), Hex("#5e3710"));
            Ball(t, m, "Tip", new Vector3(0, 0, 0.6f), Vector3.one * 0.095f, Hex("#c98c3f"));
            Ball(t, m, "Butt", new Vector3(0, 0, -0.12f), Vector3.one * 0.095f, Hex("#7a4716"));
        }

        // 워 보우: 파란 활대, 보라·금색 손잡이, 검은 시위
        static void Bow(Transform t, Material m)
        {
            Color blue = Hex("#1464c8"), light = Hex("#7fc4ff");
            Box(t, m, "Grip", Vector3.zero, new Vector3(0.09f, 0.085f, 0.22f), Hex("#9c95c8"));
            Box(t, m, "GripBand", Vector3.zero, new Vector3(0.1f, 0.095f, 0.07f), Hex("#b98a3c"));
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "Lower" : "Upper";
                // (z, y) 좌표. y 가 클수록 시위 쪽이다.
                Bar(t, m, side + "_Inner", P(0.1f * s, 0f), P(0.26f * s, 0.02f), 0.085f, blue);
                Bar(t, m, side + "_Outer", P(0.26f * s, 0.02f), P(0.46f * s, 0.17f), 0.065f, blue);
                Bar(t, m, side + "_Tip", P(0.46f * s, 0.17f), P(0.6f * s, 0.2f), 0.045f, blue);
                Ball(t, m, side + "_Joint", new Vector3(0, 0.02f, 0.26f * s), Vector3.one * 0.13f, blue);
                Ball(t, m, side + "_Shine", new Vector3(0, -0.005f, 0.27f * s), new Vector3(0.14f, 0.045f, 0.045f), light);
            }
            Box(t, m, "String", new Vector3(0, 0.2f, 0), new Vector3(0.015f, 0.015f, 1.2f), Outline);
        }

        // 가니어(아대): 손과 팔목을 감싸는 검은 쇠 덮개, 회색 판, 갈색 가죽 손등
        static void Claw(Transform t, Material m)
        {
            Ball(t, m, "Glove", Vector3.zero, new Vector3(0.23f, 0.2f, 0.24f), Hex("#7a4a22"));
            Box(t, m, "Bracer", new Vector3(0, 0.14f, 0), new Vector3(0.23f, 0.2f, 0.23f), Hex("#77777c"));
            Box(t, m, "Cap", new Vector3(0, 0.25f, 0), new Vector3(0.27f, 0.08f, 0.27f), Hex("#2b2b30"));
            Box(t, m, "Plate", new Vector3(0, 0.1f, 0.12f), new Vector3(0.19f, 0.2f, 0.05f), Hex("#9a9aa2"));
            Box(t, m, "Strap", new Vector3(0, 0.06f, 0), new Vector3(0.25f, 0.045f, 0.25f), Hex("#5a3416"));
            for (int i = -1; i <= 1; i++)
                Ball(t, m, "Stud" + (i + 1), new Vector3(i * 0.06f, 0.1f, 0.15f), Vector3.one * 0.04f, Hex("#ffffff"));
        }

        /// <summary>날아가는 표창을 parent 아래에 만든다. 납작한 면이 X 축을 향한다.</summary>
        public static void BuildShuriken(Transform parent)
        {
            var m = ShotMaterial;
            Color steel = Hex("#c4c8d4");
            Plate(parent, m, "Blade_Up", 0.05f, steel, P(-0.08f, 0f), P(0f, 0.26f), P(0.08f, 0f));
            Plate(parent, m, "Blade_Right", 0.05f, steel, P(0f, 0.08f), P(0.26f, 0f), P(0f, -0.08f));
            Plate(parent, m, "Blade_Down", 0.05f, steel, P(0.08f, 0f), P(0f, -0.26f), P(-0.08f, 0f));
            Plate(parent, m, "Blade_Left", 0.05f, steel, P(0f, -0.08f), P(-0.26f, 0f), P(0f, 0.08f));
            Ball(parent, m, "Hub", Vector3.zero, new Vector3(0.09f, 0.11f, 0.11f), Hex("#3a3d48"));
        }

        // ── 도형 생성 도우미 ──
        static Vector2 P(float z, float y) => new Vector2(z, y);
        static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;

        static void Box(Transform p, Material m, string name, Vector3 pos, Vector3 scale, Color c) => Primitive(p, m, PrimitiveType.Cube, name, pos, scale, c);
        static void Ball(Transform p, Material m, string name, Vector3 pos, Vector3 scale, Color c) => Primitive(p, m, PrimitiveType.Sphere, name, pos, scale, c);

        static Transform Primitive(Transform parent, Material m, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color c)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            Paint(go.GetComponent<MeshRenderer>(), m, c);
            return go.transform;
        }

        /// <summary>(z, y) 두 점을 잇는 각진 막대.</summary>
        static void Bar(Transform p, Material m, string name, Vector2 a, Vector2 b, float thickness, Color c)
        {
            Vector2 d = b - a;
            var t = Primitive(p, m, PrimitiveType.Cube, name, new Vector3(0, (a.y + b.y) / 2f, (a.x + b.x) / 2f),
                new Vector3(thickness, thickness, d.magnitude + thickness * 0.5f), c);
            t.localRotation = Quaternion.LookRotation(new Vector3(0, d.y, d.x), Vector3.right);
        }

        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        /// <summary>볼록 다각형((z, y) 좌표, 시계 방향)을 X 방향으로 두께를 준 판.</summary>
        static void Plate(Transform parent, Material m, string name, float thickness, Color c, params Vector2[] pts)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            string key = thickness + ":" + string.Join(";", pts);
            if (!Meshes.TryGetValue(key, out var mesh) || mesh == null) Meshes[key] = mesh = Extrude(pts, thickness / 2f);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            Paint(go.GetComponent<MeshRenderer>(), m, c);
        }

        static Mesh Extrude(Vector2[] pts, float h)
        {
            var v = new List<Vector3>(); var tri = new List<int>();
            Vector3 At(int i, float x) => new Vector3(x, pts[i].y, pts[i].x);
            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                tri.Add(v.Count); tri.Add(v.Count + 1); tri.Add(v.Count + 2);
                v.Add(a); v.Add(b); v.Add(c);
            }
            for (int i = 1; i + 1 < pts.Length; i++)
            {
                Triangle(At(0, h), At(i, h), At(i + 1, h));
                Triangle(At(0, -h), At(i + 1, -h), At(i, -h));
            }
            for (int i = 0; i < pts.Length; i++)
            {
                int j = (i + 1) % pts.Length;
                Triangle(At(i, h), At(i, -h), At(j, -h));
                Triangle(At(i, h), At(j, -h), At(j, h));
            }
            var mesh = new Mesh { name = "WeaponPlate" };
            mesh.SetVertices(v); mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        static void Paint(Renderer r, Material m, Color c)
        {
            r.sharedMaterial = m;
            var mpb = new MaterialPropertyBlock(); mpb.SetColor("_BaseColor", c); r.SetPropertyBlock(mpb);
        }
    }
}

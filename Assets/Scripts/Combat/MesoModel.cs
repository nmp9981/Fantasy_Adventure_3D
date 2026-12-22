using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>메소 모양의 종류.</summary>
    public enum MesoKind { Bronze, Gold, Bills, Bag }

    /// <summary>메소의 3D 모양을 도형으로 만든다: 동전(동색·금색), 지폐 다발, 돈주머니.</summary>
    public static class MesoModel
    {
        /// <summary>0~49 동색, 50~99 금색, 100~999 지폐 다발, 1000 이상 돈주머니.</summary>
        public static MesoKind KindFor(int amount) =>
            amount >= 1000 ? MesoKind.Bag : amount >= 100 ? MesoKind.Bills : amount >= 50 ? MesoKind.Gold : MesoKind.Bronze;

        public static Transform Build(MesoKind kind, Transform parent)
        {
            var root = new GameObject("MesoModel_" + kind).transform;
            root.SetParent(parent, false);
            switch (kind)
            {
                case MesoKind.Bronze: Coin(root, "#c9804a", "#7a3f1c"); break;
                case MesoKind.Gold: Coin(root, "#f7cf2e", "#a87400"); break;
                case MesoKind.Bills: Bills(root); break;
                default: Bag(root); break;
            }
            return root;
        }

        // 세워 놓은 동전: 테두리 원판 위에 앞뒤로 살짝 튀어나온 안쪽 면, 그 위에 단풍잎 무늬
        static void Coin(Transform t, string face, string rim)
        {
            Disc(t, "Rim", Vector3.zero, 0.56f, 0.11f, rim);
            Disc(t, "Face", Vector3.zero, 0.46f, 0.13f, face);
            Leaf(t, rim, Vector3.zero, Quaternion.identity, Vector3.one);
        }

        /// <summary>단풍잎 무늬 하나. 크기 1 이면 동전에 맞는 너비 0.4, 두께 0.16 이다.</summary>
        static void Leaf(Transform parent, string color, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var leaf = new GameObject("MapleLeaf", typeof(MeshFilter), typeof(MeshRenderer));
            var t = leaf.transform;
            t.SetParent(parent, false);
            t.localPosition = pos; t.localRotation = rot; t.localScale = scale;
            leaf.GetComponent<MeshFilter>().sharedMesh = LeafMesh();
            leaf.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
        }

        // 단풍잎 테두리. 꼭대기에서 시계 방향이며, 가운데에서 모든 점이 바로 보인다(부채꼴로 나눌 수 있다).
        static readonly Vector2[] LeafOutline =
        {
            new Vector2(0f, 1f), new Vector2(0.17f, 0.62f), new Vector2(0.4f, 0.72f), new Vector2(0.33f, 0.3f), new Vector2(0.72f, 0.55f),
            new Vector2(0.78f, 0.32f), new Vector2(1f, 0.26f), new Vector2(0.66f, -0.06f), new Vector2(0.74f, -0.26f), new Vector2(0.24f, -0.18f),
            new Vector2(0.3f, -0.5f), new Vector2(0.06f, -0.4f), new Vector2(0.06f, -0.95f), new Vector2(-0.06f, -0.95f), new Vector2(-0.06f, -0.4f),
            new Vector2(-0.3f, -0.5f), new Vector2(-0.24f, -0.18f), new Vector2(-0.74f, -0.26f), new Vector2(-0.66f, -0.06f), new Vector2(-1f, 0.26f),
            new Vector2(-0.78f, 0.32f), new Vector2(-0.72f, 0.55f), new Vector2(-0.33f, 0.3f), new Vector2(-0.4f, 0.72f), new Vector2(-0.17f, 0.62f),
        };

        static Mesh _leaf;

        /// <summary>동전 앞뒤로 튀어나오는 두께의 단풍잎. 면마다 정점을 따로 두어 각지게 보인다.</summary>
        static Mesh LeafMesh()
        {
            if (_leaf != null) return _leaf;
            const float size = 0.2f, half = 0.08f;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                tris.Add(verts.Count); tris.Add(verts.Count + 1); tris.Add(verts.Count + 2);
                verts.Add(a); verts.Add(b); verts.Add(c);
            }
            Vector3 front = new Vector3(0f, 0f, -half), back = new Vector3(0f, 0f, half);
            for (int i = 0; i < LeafOutline.Length; i++)
            {
                Vector3 a = LeafOutline[i] * size, b = LeafOutline[(i + 1) % LeafOutline.Length] * size;
                Tri(front, a + front, b + front);
                Tri(back, b + back, a + back);
                Tri(a + front, a + back, b + back);
                Tri(a + front, b + back, b + front);
            }
            _leaf = new Mesh { name = "MapleLeaf" };
            _leaf.SetVertices(verts);
            _leaf.SetTriangles(tris, 0);
            _leaf.RecalculateNormals();
            _leaf.RecalculateBounds();
            return _leaf;
        }

        // 엇갈려 쌓은 지폐 석 장 묶음과 띠
        static void Bills(Transform t)
        {
            for (int i = 0; i < 3; i++)
            {
                var note = new GameObject("Note").transform;
                note.SetParent(t, false);
                note.localPosition = new Vector3(0f, -0.11f + i * 0.11f, 0f);
                note.localRotation = Quaternion.Euler(0f, (i - 1) * 9f, 0f);
                Part(note, PrimitiveType.Cube, "Paper", Vector3.zero, new Vector3(0.68f, 0.085f, 0.36f), "#a9cdb4");
                Part(note, PrimitiveType.Cube, "Edge", Vector3.zero, new Vector3(0.7f, 0.035f, 0.38f), "#5f8f75");
            }
            Part(t, PrimitiveType.Cube, "Band", Vector3.zero, new Vector3(0.16f, 0.34f, 0.42f), "#e9e4cf");
            // 띠 위에 눕힌 단풍잎
            Leaf(t, "#3f6b56", new Vector3(0f, 0.175f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.65f, 0.65f, 0.2f));
            t.localRotation = Quaternion.Euler(-18f, 0f, 0f);
        }

        // 둥근 자루, 목의 끈, 벌어진 입구와 밖으로 보이는 금화
        static void Bag(Transform t)
        {
            Part(t, PrimitiveType.Sphere, "Sack", new Vector3(0f, -0.03f, 0f), new Vector3(0.62f, 0.52f, 0.56f), "#c9b27c");
            Part(t, PrimitiveType.Cylinder, "Neck", new Vector3(0f, 0.25f, 0f), new Vector3(0.24f, 0.07f, 0.24f), "#b49b66");
            Part(t, PrimitiveType.Cylinder, "Tie", new Vector3(0f, 0.25f, 0f), new Vector3(0.3f, 0.025f, 0.3f), "#7a4a24");
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                var flap = Part(t, PrimitiveType.Sphere, "Ruffle", new Vector3(Mathf.Cos(a) * 0.13f, 0.36f, Mathf.Sin(a) * 0.13f), new Vector3(0.17f, 0.13f, 0.17f), "#d8c692");
                flap.localRotation = Quaternion.Euler(Mathf.Sin(a) * 30f, 0f, -Mathf.Cos(a) * 30f);
            }
            Disc(t, "PeekCoin", new Vector3(0.04f, 0.43f, 0f), 0.2f, 0.05f, "#f7cf2e").localRotation = Quaternion.Euler(0f, 0f, -15f);
            // 자루 앞뒤의 금색 표식과 단풍잎
            for (int side = -1; side <= 1; side += 2)
            {
                Disc(t, "Emblem", new Vector3(0f, -0.04f, side * 0.27f), 0.3f, 0.04f, "#f7cf2e");
                // 뒷면은 돌려 붙여 어느 쪽에서 보아도 같은 방향으로 보이게 한다.
                Leaf(t, "#8a5a00", new Vector3(0f, -0.04f, side * 0.295f), Quaternion.Euler(0f, side < 0 ? 0f : 180f, 0f), new Vector3(0.7f, 0.7f, 0.15f));
            }
        }

        /// <summary>앞을 보고 선 원판(지름 d, 두께 thick).</summary>
        static Transform Disc(Transform parent, string name, Vector3 pos, float d, float thick, string color)
        {
            // 원기둥의 높이는 2 이므로 두께의 절반을 넣는다.
            var t = Part(parent, PrimitiveType.Cylinder, name, pos, new Vector3(d, thick * 0.5f, d), color);
            t.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return t;
        }

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        static Material Mat(string hex)
        {
            if (Materials.TryGetValue(hex, out var m) && m != null) return m;
            m = new Material(Shader.Find("Fantasy/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit"));
            ColorUtility.TryParseHtmlString(hex, out var c);
            m.SetColor("_BaseColor", c);
            return Materials[hex] = m;
        }

        internal static Transform Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, string color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) { col.enabled = false; Object.Destroy(col); }
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = pos; t.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
            return t;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.World
{
    /// <summary>맵 루트가 사라질 때 그 맵이 만든 재질도 함께 지운다.</summary>
    public class MapMaterials : MonoBehaviour
    {
        public readonly List<Material> list = new List<Material>();
        public readonly List<Mesh> meshes = new List<Mesh>();
        void OnDestroy()
        {
            foreach (var m in list) if (m != null) Destroy(m);
            foreach (var m in meshes) if (m != null) Destroy(m);
        }
    }

    /// <summary>MapData 로 지형·장식·몬스터·포탈을 root 아래에 만든다.</summary>
    public static class MapBuilder
    {
        // ── 재질 ──
        class Ctx
        {
            public MapData data; public Transform root; public MapMaterials mats;
            public Material toon, fx;
            public Dictionary<string, Material> cache = new Dictionary<string, Material>();
            public Color tint; public float mix;
        }

        public static Color Hex(string s, Color fallback)
            => !string.IsNullOrEmpty(s) && ColorUtility.TryParseHtmlString(s, out var c) ? c : fallback;

        static Material Toon(Ctx c, string hex)
        {
            if (c.cache.TryGetValue(hex, out var m)) return m;
            var col = Hex(hex, Color.magenta);
            m = new Material(c.toon);
            m.SetColor("_BaseColor", col); m.color = col;
            m.SetColor("_ShadeColor", Color.Lerp(col, c.tint, c.mix));
            m.SetFloat("_Softness", 0.09f); m.SetFloat("_Threshold", -0.08f);   // 명암 경계를 부드럽게
            m.SetFloat("_Mottle", 0.09f); m.SetFloat("_Grade", 0.2f);
            c.cache[hex] = m; c.mats.list.Add(m);
            return m;
        }

        /// <summary>같은 색의 외곽선 재질. 선은 검정이 아니라 그 색을 짙게 한 색이다.</summary>
        static Material Outlined(Ctx c, Material plain)
        {
            string key = "line" + plain.GetInstanceID();
            if (c.cache.TryGetValue(key, out var m)) return m;
            m = new Material(plain);
            var col = plain.GetColor("_BaseColor");
            m.SetFloat("_OutlineWidth", 0.028f); m.SetFloat("_Rim", 0.2f);
            m.SetColor("_OutlineColor", Color.Lerp(col, new Color(0.14f, 0.08f, 0.16f), 0.62f));
            c.cache[key] = m; c.mats.list.Add(m);
            return m;
        }

        static Material Fx(Ctx c, string hex)
        {
            string key = "fx" + hex;
            if (c.cache.TryGetValue(key, out var m)) return m;
            m = new Material(c.fx);
            m.SetColor("_Color", Hex(hex, Color.white));
            c.cache[key] = m; c.mats.list.Add(m);
            return m;
        }

        static GameObject Prim(Ctx c, PrimitiveType t, string name, Vector3 pos, Vector3 scale, Material m, bool collider, float rotY = 0f)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(c.root, false);
            go.transform.position = pos; go.transform.localScale = scale;
            if (rotY != 0f) go.transform.rotation = Quaternion.Euler(0, rotY, 0);
            bool flat = name == "GroundPatch" || name == "Path" || name == "PathRim" || name == "FallenLeaf"
                     || name.StartsWith("Grass") || name == "Vine" || name == "Petal" || name == "Cloud" || name == "Bush";
            bool round = t != PrimitiveType.Cube && m.shader == c.toon.shader && !flat && Mathf.Min(scale.x, scale.z) > 0.18f && scale.y > 0.06f;
            go.GetComponent<MeshRenderer>().sharedMaterial = round ? Outlined(c, m) : m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Box(Ctx c, string name, float cx, float cz, float sx, float sz, float bottom, float top, Material m, bool collider)
            => Prim(c, PrimitiveType.Cube, name, new Vector3(cx, (top + bottom) / 2f, cz), new Vector3(sx, top - bottom, sz), m, collider);

        // ── 진입점 ──
        public static void Build(MapData d, Transform root, Material toonBase, Material fxBase)
        {
            var c = new Ctx
            {
                data = d, root = root, mats = root.gameObject.AddComponent<MapMaterials>(),
                toon = toonBase != null ? toonBase : new Material(Shader.Find("Fantasy/ToonLit")),
                fx = fxBase != null ? fxBase : new Material(Shader.Find("Fantasy/FxUnlit")),
                tint = Hex(d.theme.shadeTint, new Color(0.35f, 0.3f, 0.6f)), mix = d.theme.shadeMix,
            };
            Ground(c);
            foreach (var p in d.pieces) Piece(c, p);
            foreach (var r in d.props) Scatter(c, r);
            Meadow(c);
            Flowers(c);
            Ridge(c);
            EndFoliage(c);
            FarHills(c);
            Clouds(c);
            FrontWall(c);
            CombineScenery(c);
            Sky(c);
            Monsters(c);
            Portals(c);
            foreach (var n in d.npcs)
            {
                if (n.kind == "quest" || n.kind == "job") QuestNpc.Create(c.root, n.name, n.x, n.z, n.kind == "job");
                else ShopNpc.Create(c.root, n.name, n.x, n.z);
            }
        }

        /// <summary>지형·장식은 움직이지 않으므로 재질별로 합친다. 화면 밖은 그리지 않게 가로 구역으로 나눈다.</summary>
        static void CombineScenery(Ctx c)
        {
            var parts = new List<MeshRenderer>();
            foreach (Transform child in c.root)
                if (child.TryGetComponent<MeshRenderer>(out var r)) parts.Add(r);
            MeshCombiner.Combine(c.root, parts, 12f, c.mats.meshes);
        }

        // ── 지형 ──
        static void Ground(Ctx c)
        {
            var t = c.data.theme;
            Box(c, "Ground", 0, 0, 220, 70, -3f, 0f, Toon(c, t.ground), true);
            var rng = new System.Random(t.patchSeed);
            for (int i = 0; i < t.patchCount; i++)
            {
                float x = Mathf.Lerp(-44, 44, (float)rng.NextDouble()), z = Mathf.Lerp(-9, 9, (float)rng.NextDouble());
                float r = Mathf.Lerp(2f, 5f, (float)rng.NextDouble());
                Prim(c, PrimitiveType.Cylinder, "GroundPatch", new Vector3(x, 0.01f, z), new Vector3(r, 0.005f, r * 0.7f), Toon(c, t.patch), false);
            }
            for (int i = 0; i < 24; i++)
            {
                float x = -44 + i * 3.8f;
                float z = Mathf.Sin(i * t.pathFreq + t.pathPhase) * t.pathAmp;
                var rim = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(t.path, Color.gray), Hex(t.ground, Color.gray), 0.45f));
                Prim(c, PrimitiveType.Cylinder, "PathRim", new Vector3(x, 0.014f, z), new Vector3(t.pathW + 0.45f, 0.005f, t.pathD + 0.45f), Toon(c, rim), false);
                Prim(c, PrimitiveType.Cylinder, "Path", new Vector3(x, 0.022f, z), new Vector3(t.pathW, 0.005f, t.pathD), Toon(c, t.path), false);
            }
        }

        /// <summary>길 바깥에 풀포기와 조약돌을 흩뿌려 바닥이 밋밋하지 않게 한다.</summary>
        static void Meadow(Ctx c)
        {
            var t = c.data.theme;
            var rng = new System.Random(t.patchSeed + 7);
            float R() => (float)rng.NextDouble();
            var blade = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(t.patch, Color.green), Color.white, 0.12f));
            var pebble = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(t.path, Color.gray), Color.white, 0.3f));
            for (int i = 0; i < t.tufts; i++)
            {
                float x = Mathf.Lerp(-44f, 44f, R()), z = Mathf.Lerp(-9f, 9f, R());
                if (Mathf.Abs(z) < 2.4f) continue;
                for (int k = -1; k <= 1; k++)
                {
                    var g = Prim(c, PrimitiveType.Sphere, "GrassTuft", new Vector3(x + k * 0.11f, 0.11f - Mathf.Abs(k) * 0.03f, z),
                                 new Vector3(0.1f, 0.3f - Mathf.Abs(k) * 0.08f, 0.07f), Toon(c, blade), false);
                    g.transform.rotation = Quaternion.Euler(0f, 0f, -k * 26f);
                }
                if (i % 3 == 0)
                    Prim(c, PrimitiveType.Sphere, "Pebble", new Vector3(x + 0.6f, 0.05f, z - 0.3f), new Vector3(0.3f, 0.16f, 0.24f), Toon(c, pebble), false);
            }
        }

        /// <summary>하늘에 뭉게구름을 띄운다. theme.clouds 가 0 이면 만들지 않는다.</summary>
        static void Clouds(Ctx c)
        {
            var t = c.data.theme;
            var rng = new System.Random(t.patchSeed + 13);
            float R() => (float)rng.NextDouble();
            for (int i = 0; i < t.clouds; i++)
            {
                float x = -70f + 140f * (i + R() * 0.6f) / Mathf.Max(1, t.clouds);
                var at = new Vector3(x, Mathf.Lerp(8f, 15f, R()), Mathf.Lerp(30f, 44f, R()));
                float s = Mathf.Lerp(0.8f, 1.4f, R());
                void Puff(float dx, float dy, float w)
                {
                    var p = Prim(c, PrimitiveType.Sphere, "Cloud", at + new Vector3(dx, dy, 0f) * s, new Vector3(w, w * 0.68f, w * 0.5f) * s, Toon(c, t.cloudColor), false);
                    var r = p.GetComponent<MeshRenderer>();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                }
                Puff(0f, 0.3f, 4.2f); Puff(-2.2f, -0.2f, 3f); Puff(2.3f, -0.15f, 3.2f); Puff(0.9f, 0.9f, 2.6f);
            }
        }

        static string Mix(string a, string b, float t)
            => "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(a, Color.gray), Hex(b, Color.gray), t));

        static void NoShadow(GameObject go)
        {
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        /// <summary>바깥 맵(구름이 있는 맵)의 풀밭에 작은 꽃 무리를 놓는다.</summary>
        static void Flowers(Ctx c)
        {
            var t = c.data.theme;
            if (t.clouds <= 0) return;
            var rng = new System.Random(t.patchSeed + 23);
            float R() => (float)rng.NextDouble();
            string[] petals = { "#FFFFFF", "#FF9EC0", "#FFE25A", "#C9A8FF" };
            for (int i = 0; i < 46; i++)
            {
                float x = Mathf.Lerp(-44f, 44f, R()), z = Mathf.Lerp(-9f, 9f, R());
                if (Mathf.Abs(z) < 2.6f) continue;
                string petal = petals[rng.Next(petals.Length)];
                for (int k = 0; k < 3; k++)
                {
                    var at = new Vector3(x + (k - 1) * 0.26f + R() * 0.1f, 0.14f + R() * 0.08f, z + (k == 1 ? 0.2f : 0f));
                    Prim(c, PrimitiveType.Sphere, "Petal", at, new Vector3(0.17f, 0.08f, 0.17f), Toon(c, petal), false);
                    Prim(c, PrimitiveType.Sphere, "Petal", at + Vector3.up * 0.04f, Vector3.one * 0.065f, Toon(c, "#FFB52E"), false);
                }
            }
        }

        /// <summary>뒤쪽 벽 윗선을 둥근 덤불로 덮어 상자 모서리가 그대로 보이지 않게 한다.</summary>
        static void Ridge(Ctx c)
        {
            var t = c.data.theme;
            if (t.clouds <= 0) return;
            var rng = new System.Random(t.patchSeed + 31);
            float R() => (float)rng.NextDouble();
            var walls = new List<Bounds>();
            foreach (Transform child in c.root)
                if (child.name.EndsWith("Cap") && child.position.z >= c.data.halfDepth && child.position.y > 1.6f
                    && child.TryGetComponent<MeshRenderer>(out var r)) walls.Add(r.bounds);
            foreach (var b in walls)
            {
                string leaf = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(t.ground, Color.green), new Color(0.1f, 0.45f, 0.25f), 0.3f));
                for (float x = b.min.x + 0.5f; x < b.max.x; x += 0.9f + R() * 0.6f)
                {
                    float w = 1.2f + R() * 1.1f;
                    var bush = Prim(c, PrimitiveType.Sphere, "Bush", new Vector3(x, b.max.y - 0.05f, b.min.z + 0.45f + R() * 0.3f),
                                    new Vector3(w, w * 0.62f, w * 0.6f), Toon(c, R() < 0.35f ? Mix(leaf, "#FFFFFF", 0.14f) : leaf), false);
                    NoShadow(bush);
                }
            }
        }

        /// <summary>맵 좌우 끝의 높은 벽은 안쪽 면 위쪽을 잎 덩어리로 덮어 숲 가장자리처럼 보이게 한다.</summary>
        static void EndFoliage(Ctx c)
        {
            var t = c.data.theme;
            if (t.clouds <= 0) return;
            var rng = new System.Random(t.patchSeed + 37);
            float R() => (float)rng.NextDouble();
            var walls = new List<Bounds>();
            foreach (Transform child in c.root)
                if (child.name.EndsWith("Cap") && Mathf.Abs(child.position.x) >= c.data.halfWidth && child.position.y > 4f
                    && child.TryGetComponent<MeshRenderer>(out var r)) walls.Add(r.bounds);
            string leaf = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(t.ground, Color.green), new Color(0.1f, 0.45f, 0.25f), 0.45f));
            foreach (var b in walls)
            {
                float face = b.center.x > 0f ? b.min.x : b.max.x;
                for (float z = b.min.z + 0.8f; z < b.max.z; z += 1.3f)
                    for (float y = b.max.y; y > 3.6f; y -= 1.3f)
                    {
                        float w = 1.5f + R() * 1.1f;
                        var m = Toon(c, R() < 0.3f ? Mix(leaf, "#FFFFFF", 0.14f) : leaf);
                        NoShadow(Prim(c, PrimitiveType.Sphere, "Bush", new Vector3(face, y + R() * 0.4f, z + R() * 0.5f),
                                      new Vector3(w * 0.6f, w * 0.8f, w), m, false));
                    }
            }
        }

        /// <summary>멀리 두 겹의 둥근 언덕. 뒤의 것일수록 하늘색에 가까워 거리가 느껴진다.</summary>
        static void FarHills(Ctx c)
        {
            var t = c.data.theme;
            if (t.clouds <= 0 || string.IsNullOrEmpty(t.sky)) return;
            var rng = new System.Random(t.patchSeed + 41);
            float R() => (float)rng.NextDouble();
            var layers = new[] { (z: 34f, fade: 0.42f, height: 9f, step: 15f), (z: 52f, fade: 0.68f, height: 16f, step: 21f) };
            foreach (var layer in layers)
            {
                var color = Mix(t.ground, t.sky, layer.fade);
                var m = Toon(c, color);
                m.SetColor("_ShadeColor", Hex(Mix(color, t.shadeTint, 0.16f), Color.gray));
                m.SetFloat("_Grade", 0f);
                for (float x = -84f; x <= 84f; x += layer.step)
                {
                    float h = layer.height * (0.7f + R() * 0.55f), w = layer.step * (1.5f + R() * 0.5f);
                    NoShadow(Prim(c, PrimitiveType.Sphere, "Cloud", new Vector3(x + R() * 5f, -1f, layer.z + R() * 3f),
                                  new Vector3(w, h * 2f, 6f), m, false));
                }
            }
        }

        /// <summary>가장 뒤에 하늘 그라데이션 판을 세운다. 카메라 배경색(theme.sky)은 그대로 둔다.</summary>
        static void Sky(Ctx c)
        {
            var t = c.data.theme;
            var shader = Resources.Load<Shader>("Shaders/SkyGradient");
            if (string.IsNullOrEmpty(t.sky) || shader == null) return;
            var sky = Hex(t.sky, Color.cyan);
            Color.RGBToHSV(sky, out float h, out float s, out float v);
            var m = new Material(shader);
            m.SetColor("_Bottom", Color.Lerp(sky, Color.white, v > 0.5f ? 0.6f : 0.15f));
            m.SetColor("_Top", Color.HSVToRGB(Mathf.Repeat(h + 0.02f, 1f), Mathf.Clamp01(s * 1.45f), v * 0.93f));
            c.mats.list.Add(m);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "SkyBackdrop";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(c.root, false);
            quad.transform.position = new Vector3(0f, 26f, 70f);
            quad.transform.localScale = new Vector3(320f, 70f, 1f);
            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        static void FrontWall(Ctx c)
        {
            // 앞쪽 보이지 않는 벽: 플레이어가 맵 밖으로 나가지 않게
            var wall = new GameObject("InvisibleWall_Front");
            wall.transform.SetParent(c.root, false);
            var bc = wall.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 5, -(c.data.halfDepth + 1f)); bc.size = new Vector3(100, 10, 1);
            if (!c.data.backWall) return;
            var back = new GameObject("InvisibleWall_Back");
            back.transform.SetParent(c.root, false);
            var bb = back.AddComponent<BoxCollider>();
            bb.center = new Vector3(0, 5, c.data.halfDepth + 1f); bb.size = new Vector3(100, 10, 1);
        }

        // ── 모양(반복 포함) ──
        static void Piece(Ctx c, PieceData p)
        {
            int n = Mathf.Max(1, p.repeat);
            var rng = new System.Random(p.seed);
            for (int i = 0; i < n; i++)
            {
                string name = n > 1 ? p.name + i : p.name;
                float x = p.x + p.stepX * i;
                float z = p.z + p.stepZ * i + ((i % 2 == 1) ? p.zAlt : 0f);
                float sx = p.sx + (i % 3) * p.sxCycle;
                string hex = (i % 2 == 1 && !string.IsNullOrEmpty(p.colorAlt)) ? p.colorAlt : p.color;
                var mat = Toon(c, hex);

                if (p.kind == "box")
                {
                    float top = p.top + (i % 3) * p.topCycle + (float)rng.NextDouble() * p.topJitter;
                    var box = Box(c, name, x, z, sx, p.sz, p.bottom, top, mat, p.collider);
                    if (p.collider) box.AddComponent<Obstacle>();
                    if (!string.IsNullOrEmpty(p.cap))
                        Box(c, name + "Cap", x, z, sx, p.sz, top, top + p.capHeight, Toon(c, p.cap), false);
                    if (p.decor == "bark") BarkDecor(c, x, z, sx, p.sz, hex, rng);
                }
                else
                {
                    var type = p.kind == "cylinder" ? PrimitiveType.Cylinder : PrimitiveType.Sphere;
                    var shape = Prim(c, type, name, new Vector3(x, p.y, z), new Vector3(sx, p.sy, p.sz), mat, false, p.rotY);
                    if (p.collider)
                    {
                        // 원기둥·구도 충돌은 상자로 통일한다(원기둥 메시는 높이가 2 다).
                        shape.AddComponent<BoxCollider>().size = new Vector3(1f, type == PrimitiveType.Cylinder ? 2f : 1f, 1f);
                        shape.AddComponent<Obstacle>();
                    }
                }
            }
        }

        // 나무 기둥 앞면: 세로 껍질 결, 밑동 뿌리, 이끼
        static void BarkDecor(Ctx c, float x, float z, float w, float depth, string barkHex, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            float front = z - depth / 2f - 0.05f;
            for (int k = 0; k < 5; k++)
            {
                float rx = x + (k - 2) * (w / 5f) + (R() - 0.5f) * 0.3f;
                float h = Mathf.Lerp(9f, 20f, R());
                Box(c, "BarkRidge", rx, front, 0.28f, 0.12f, 0f, h, Toon(c, k % 2 == 0 ? "#422B21" : "#946640"), false);
            }
            for (int s = -1; s <= 1; s += 2)
                Prim(c, PrimitiveType.Sphere, "Root", new Vector3(x + s * w * 0.42f, 0.3f, front - 0.4f), new Vector3(1.6f, 1.2f, 1.8f), Toon(c, barkHex), false);
            Prim(c, PrimitiveType.Sphere, "TrunkMoss", new Vector3(x + (R() - 0.5f) * w * 0.6f, 1.8f + R() * 1.5f, front - 0.1f), new Vector3(1.8f, 1f, 0.5f), Toon(c, c.data.theme.ground), false);
        }

        /// <summary>장식 하나를 막아 주는 보이지 않는 상자. 걷는 구역 밖에는 만들지 않는다.</summary>
        static void Solid(Ctx c, float x, float z, float width, float height)
        {
            if (Mathf.Abs(z) - width * 0.5f > c.data.halfDepth) return;
            var go = new GameObject("Solid");
            go.transform.SetParent(c.root, false);
            go.transform.position = new Vector3(x, height * 0.5f, z);
            go.AddComponent<BoxCollider>().size = new Vector3(width, height, width);
            go.AddComponent<Obstacle>();
        }

        static bool Occupied(MapData d, float x, float z, float reach)
        {
            bool Near(float px, float pz) => Mathf.Abs(px - x) < reach && Mathf.Abs(pz - z) < reach;
            if (Near(d.spawnX, d.spawnZ)) return true;
            foreach (var m in d.monsters) if (Near(m.x, m.z)) return true;
            foreach (var n in d.npcs) if (Near(n.x, n.z)) return true;
            foreach (var p in d.portals) if (Near(p.x, p.z)) return true;
            return false;
        }

        // ── 무작위 장식 ──
        static string Col(PropRule r, int i, string fallback) => r.colors != null && r.colors.Length > 0 ? r.colors[i % r.colors.Length] : fallback;

        /// <summary>살짝 휜 줄기 위에 긴 잎이 늘어지는 야자나무.</summary>
        static void Palm(Ctx c, PropRule r, int i, float x, float z, float s, float yaw)
        {
            float lean = (i % 2 == 0 ? 1f : -1f) * 0.14f * s;
            var top = new Vector3(x, 0f, z);
            for (int k = 0; k < 6; k++)
            {
                top = new Vector3(x + lean * k * k * 0.2f, 0.35f * s + k * 0.66f * s, z);
                float w = (0.5f - k * 0.04f) * s;
                Prim(c, PrimitiveType.Cylinder, "PalmTrunk", top, new Vector3(w, 0.36f * s, w), Toon(c, Col(r, 0, "#8A6A3C")), false);
            }
            top += Vector3.up * (0.45f * s);
            for (int k = 0; k < 7; k++)
            {
                float a = (k * 360f / 7f + yaw);
                var turn = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(0f, 0f, -24f);
                var frond = Prim(c, PrimitiveType.Sphere, "PalmFrond", top + turn * new Vector3(1.05f * s, 0f, 0f),
                                 new Vector3(2.3f * s, 0.2f * s, 0.62f * s), Toon(c, Col(r, 1 + k % 2, "#2E9440")), false);
                frond.transform.rotation = turn;
            }
            for (int k = -1; k <= 1; k += 2)
                Prim(c, PrimitiveType.Sphere, "Coconut", top + new Vector3(k * 0.2f * s, -0.22f * s, -0.2f * s), Vector3.one * 0.34f * s, Toon(c, "#6B4A28"), false);
            if (!Occupied(c.data, x, z, 0.9f)) Solid(c, x, z, 0.5f * s, 2f);
        }

        static void Scatter(Ctx c, PropRule r)
        {
            var rng = new System.Random(r.seed);
            float R() => (float)rng.NextDouble();
            int n = Mathf.Max(1, r.count);
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, R());
                float z = Mathf.Lerp(r.zMin, r.zMax, R());
                float s = Mathf.Lerp(r.minScale, r.maxScale, R());
                float yaw = R() * 360f;
                if (r.skipX > 0f && Mathf.Abs(x) < r.skipX) continue;
                if (r.avoidZ > 0f && Mathf.Abs(z) < r.avoidZ) continue;

                // 막는 크기의 장식은 몬스터·NPC·포탈·시작 위치를 덮지 않게 뺀다.
                float solid = r.kind == "boulder" && s >= 0.8f ? 1.1f * s : r.kind == "mushroom" && s >= 0.9f ? 0.6f * s : 0f;
                if (solid > 0f && Occupied(c.data, x, z, solid * 0.5f + 0.8f)) continue;

                switch (r.kind)
                {
                    case "tree":
                    {
                        Prim(c, PrimitiveType.Cylinder, "TreeTrunk", new Vector3(x, r.trunkH * s, z), new Vector3(r.trunkW * s, r.trunkH * s, r.trunkW * s), Toon(c, Col(r, 0, "#8B5A36")), false);
                        var leaves = Col(r, 1 + i % 2, "#4FC95E");
                        var top = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Hex(leaves, Color.green), new Color(0.95f, 1f, 0.6f), 0.35f));
                        var crown = new Vector3(x, r.crownY * s, z);
                        Vector3 size = new Vector3(r.crownW, r.crownH, r.crownW) * s;
                        Prim(c, PrimitiveType.Sphere, "TreeCrown", crown, size * 0.9f, Toon(c, leaves), false);
                        for (int side = -1; side <= 1; side += 2)
                            Prim(c, PrimitiveType.Sphere, "TreeCrownSide", crown + new Vector3(side * size.x * 0.34f, -size.y * 0.14f, -0.1f), size * 0.6f, Toon(c, leaves), false);
                        Prim(c, PrimitiveType.Sphere, "TreeCrownTop", crown + new Vector3(-size.x * 0.1f, size.y * 0.3f, -size.z * 0.12f), size * 0.62f, Toon(c, top), false);
                        if (r.crown2)
                            Prim(c, PrimitiveType.Sphere, "TreeCrown2", crown + new Vector3(size.x * 0.28f, size.y * 0.26f, 0f), size * 0.5f, Toon(c, Col(r, 2, "#7BDB62")), false);
                        Solid(c, x, z, r.trunkW * s, 2f);
                        break;
                    }
                    case "boulder":
                        Prim(c, PrimitiveType.Sphere, "Boulder", new Vector3(x, 0.25f * s, z), new Vector3(1.4f * s, 0.9f * s, 1.1f * s), Toon(c, Col(r, 0, "#ADB3BF")), false, yaw);
                        if (solid > 0f) Solid(c, x, z, 1.1f * s, 0.7f * s);      // 작은 돌멩이는 밟고 지나간다
                        break;
                    case "flower":
                        // 꽃잎 다섯 장과 노란 꽃술
                        for (int k = 0; k < 5; k++)
                        {
                            float angle = (k * 72f + yaw) * Mathf.Deg2Rad;
                            Prim(c, PrimitiveType.Sphere, "Petal", new Vector3(x + Mathf.Cos(angle) * 0.14f, 0.2f, z + Mathf.Sin(angle) * 0.14f),
                                 new Vector3(0.2f, 0.1f, 0.2f), Toon(c, Col(r, i, "#FFFFFF")), false);
                        }
                        Prim(c, PrimitiveType.Sphere, "Petal", new Vector3(x, 0.25f, z), Vector3.one * 0.13f, Toon(c, i % 5 == 1 ? "#FF9F45" : "#FFE45C"), false);
                        break;
                    case "mushroom":
                        Prim(c, PrimitiveType.Cylinder, "MushStem", new Vector3(x, 0.25f * s, z), new Vector3(0.22f * s, 0.25f * s, 0.22f * s), Toon(c, "#F2EBD1"), false);
                        Prim(c, PrimitiveType.Sphere, "MushCap", new Vector3(x, 0.55f * s, z), new Vector3(0.9f * s, 0.5f * s, 0.9f * s), Toon(c, Col(r, i, "#E64040")), false);
                        Prim(c, PrimitiveType.Sphere, "MushDot", new Vector3(x - 0.18f * s, 0.73f * s, z - 0.2f * s), new Vector3(0.24f, 0.12f, 0.2f) * s, Toon(c, "#FFF8E0"), false);
                        Prim(c, PrimitiveType.Sphere, "MushDot", new Vector3(x + 0.24f * s, 0.7f * s, z - 0.12f * s), new Vector3(0.16f, 0.1f, 0.14f) * s, Toon(c, "#FFF8E0"), false);
                        if (solid > 0f) Solid(c, x, z, 0.6f * s, 0.8f * s);      // 작은 버섯은 그냥 장식
                        break;
                    case "fern":
                        Prim(c, PrimitiveType.Sphere, "Fern", new Vector3(x, 0.25f * s, z), new Vector3(1.3f * s, 0.5f * s, 0.9f * s), Toon(c, Col(r, i, "#38994D")), false, yaw);
                        break;
                    case "bush":
                        // 가로로 고르게 늘어놓는다(z 는 zMin 한 줄)
                        float bx = r.xMin + (r.xMax - r.xMin) * i / n + R() * 2f;
                        Prim(c, PrimitiveType.Sphere, "Bush", new Vector3(bx, 0.5f, r.zMin), new Vector3(2.5f, 1.35f, 1.6f), Toon(c, Col(r, i, "#4FC95E")), false);
                        Prim(c, PrimitiveType.Sphere, "BushPuff", new Vector3(bx - 0.9f, 0.4f, r.zMin - 0.2f), new Vector3(1.4f, 1f, 1.1f), Toon(c, Col(r, i + 1, "#6FD85E")), false);
                        Prim(c, PrimitiveType.Sphere, "BushPuff", new Vector3(bx + 0.8f, 0.75f, r.zMin - 0.25f), new Vector3(1.2f, 1f, 1f), Toon(c, Col(r, i + 1, "#6FD85E")), false);
                        if (i % 2 == 0)
                            for (int k = 0; k < 3; k++)
                                Prim(c, PrimitiveType.Sphere, "Berry", new Vector3(bx - 0.5f + k * 0.5f, 0.75f + (k % 2) * 0.3f, r.zMin - 0.85f), Vector3.one * 0.2f, Toon(c, "#FF6F7D"), false);
                        break;
                    case "leaf":
                        Prim(c, PrimitiveType.Sphere, "FallenLeaf", new Vector3(x, 0.03f, z), new Vector3(0.45f, 0.03f, 0.28f), Toon(c, Col(r, i, "#E68C33")), false, yaw);
                        break;
                    case "grass":
                        for (int k = 0; k < 3; k++)
                        {
                            var g = Prim(c, PrimitiveType.Cylinder, "GrassBlade", new Vector3(x + (k - 1) * 0.12f, 0.3f, z), new Vector3(0.07f, 0.3f, 0.07f), Toon(c, Col(r, k, "#66B852")), false);
                            g.transform.rotation = Quaternion.Euler((k - 1) * 14f, 0, (k - 1) * -10f);
                        }
                        break;
                    case "firefly":
                        Prim(c, PrimitiveType.Sphere, "Firefly", new Vector3(x, Mathf.Lerp(r.y, r.y2, R()), z), Vector3.one * 0.14f, Fx(c, Col(r, 0, "#FFFF8CE6")), false);
                        break;
                    case "lightshaft":
                        // 가로로 고르게, 앞뒤는 번갈아
                        float lx = n > 1 ? r.xMin + (r.xMax - r.xMin) * i / (n - 1) : r.xMin;
                        var shaft = Prim(c, PrimitiveType.Cylinder, "LightShaft", new Vector3(lx, 5f, r.zMin + (i % 2) * 2f), new Vector3(1.6f, 6f, 1.6f), Fx(c, Col(r, 0, "#FFF2991C")), false);
                        shaft.transform.rotation = Quaternion.Euler(0, 0, -12f);
                        break;
                    case "canopy":
                        float cx = n > 1 ? r.xMin + (r.xMax - r.xMin) * i / (n - 1) + (R() - 0.5f) * 2f : r.xMin;
                        Prim(c, PrimitiveType.Sphere, "CanopyBand", new Vector3(cx, r.y + R() * r.y2, z), new Vector3(8f + R() * 3f, 3.5f + R() * 1.5f, 4.5f), Toon(c, Col(r, i, "#1F7340")), false);
                        break;
                    case "vine":
                        float vx = n > 1 ? r.xMin + (r.xMax - r.xMin) * i / (n - 1) + R() * 3f : r.xMin;
                        float h = Mathf.Lerp(2.5f, 5f, R());
                        float vz = r.zMin + (i % 3) * 0.5f;
                        Prim(c, PrimitiveType.Cylinder, "Vine", new Vector3(vx, r.y - h * 0.5f, vz), new Vector3(0.08f, h * 0.5f, 0.08f), Toon(c, Col(r, 0, "#38994D")), false);
                        for (int k = 0; k < 4; k++)
                            Prim(c, PrimitiveType.Sphere, "VineLeaf", new Vector3(vx + (k % 2 == 0 ? -0.18f : 0.18f), r.y - h * (0.35f + k * 0.21f), vz - 0.05f),
                                 new Vector3(0.38f, 0.16f, 0.12f), Toon(c, Col(r, 1, "#58B83A")), false).transform.rotation = Quaternion.Euler(0f, 0f, k % 2 == 0 ? 28f : -28f);
                        break;
                    case "palm":
                        Palm(c, r, i, x, z, s, yaw);
                        break;
                    case "bigleaf":
                        // 밑동에서 사방으로 뻗은 넓은 잎 다발
                        for (int k = 0; k < 5; k++)
                        {
                            float spread = -70f + k * 35f;
                            var dir = Quaternion.Euler(0f, 0f, spread) * Vector3.up;
                            var leaf = Prim(c, PrimitiveType.Sphere, "BigLeaf", new Vector3(x, 0.05f, z + (k % 2) * 0.15f) + dir * (0.7f * s),
                                            new Vector3(0.55f * s, 1.5f * s, 0.14f * s), Toon(c, Col(r, i + k % 2, "#2E9440")), false);
                            leaf.transform.rotation = Quaternion.Euler(k % 2 == 0 ? 12f : -8f, 0f, spread);
                        }
                        break;
                    default:
                        Debug.LogWarning($"알 수 없는 장식 종류: {r.kind}");
                        return;
                }
            }
        }

        // ── 몬스터·포탈 ──
        static void Monsters(Ctx c)
        {
            var parent = new GameObject("Monsters").transform;
            parent.SetParent(c.root, false);
            var db = Fantasy.Data.MonsterDatabase.Load();
            var player = Object.FindFirstObjectByType<Fantasy.Player.PlayerController>();
            float playerSpeed = player != null ? player.moveSpeed : 6f;
            for (int i = 0; i < c.data.monsters.Length; i++)
            {
                var spawn = c.data.monsters[i];
                var m = db.Find(spawn.kind);
                if (m == null) { Debug.LogWarning($"몬스터 '{spawn.kind}' 를 찾을 수 없습니다."); continue; }
                float size = db.WorldHeight(m);
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                e.name = "Slime" + i;
                e.transform.SetParent(parent, false);
                e.transform.position = new Vector3(spawn.x, size * 0.5f, spawn.z);
                e.transform.localScale = Vector3.one * size;
                Object.DestroyImmediate(e.GetComponent<SphereCollider>());
                var enemy = e.AddComponent<Fantasy.Combat.Enemy>();
                enemy.Apply(m, db, playerSpeed);
                enemy.potionChance = c.data.potionChance; enemy.potions = c.data.potions;
                enemy.etcChance = c.data.etcChance; enemy.etc = c.data.etc;
                Fantasy.Combat.MonsterModel.Build(e, m.kind);
            }
        }

        static void Portals(Ctx c)
        {
            foreach (var p in c.data.portals)
            {
                var color = Hex(p.color, new Color(0.5f, 0.9f, 1f));
                var portal = PortalVisual.Create(c.root, c.mats, c.toon, c.fx, p.name, new Vector3(p.x, 0f, p.z), color, p.flat);
                portal.targetMap = p.target; portal.label = p.label;
                portal.arrival = new Vector3(p.arrivalX, p.arrivalY, p.arrivalZ);
            }
        }
    }
}

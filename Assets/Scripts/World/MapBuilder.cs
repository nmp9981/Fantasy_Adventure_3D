using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.World
{
    /// <summary>맵 루트가 사라질 때 그 맵이 만든 재질도 함께 지운다.</summary>
    public class MapMaterials : MonoBehaviour
    {
        public readonly List<Material> list = new List<Material>();
        void OnDestroy() { foreach (var m in list) if (m != null) Destroy(m); }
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
            c.cache[hex] = m; c.mats.list.Add(m);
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
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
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
            FrontWall(c);
            Monsters(c);
            Portals(c);
            foreach (var n in d.npcs)
            {
                if (n.kind == "quest" || n.kind == "job") QuestNpc.Create(c.root, n.name, n.x, n.z, n.kind == "job");
                else ShopNpc.Create(c.root, n.name, n.x, n.z);
            }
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
                Prim(c, PrimitiveType.Cylinder, "Path", new Vector3(x, 0.02f, z), new Vector3(t.pathW, 0.005f, t.pathD), Toon(c, t.path), false);
            }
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
                    Box(c, name, x, z, sx, p.sz, p.bottom, top, mat, p.collider);
                    if (!string.IsNullOrEmpty(p.cap))
                        Box(c, name + "Cap", x, z, sx, p.sz, top, top + p.capHeight, Toon(c, p.cap), false);
                    if (p.decor == "bark") BarkDecor(c, x, z, sx, p.sz, hex, rng);
                }
                else
                {
                    var type = p.kind == "cylinder" ? PrimitiveType.Cylinder : PrimitiveType.Sphere;
                    Prim(c, type, name, new Vector3(x, p.y, z), new Vector3(sx, p.sy, p.sz), mat, p.collider, p.rotY);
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

        // ── 무작위 장식 ──
        static string Col(PropRule r, int i, string fallback) => r.colors != null && r.colors.Length > 0 ? r.colors[i % r.colors.Length] : fallback;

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

                switch (r.kind)
                {
                    case "tree":
                        Prim(c, PrimitiveType.Cylinder, "TreeTrunk", new Vector3(x, r.trunkH * s, z), new Vector3(r.trunkW * s, r.trunkH * s, r.trunkW * s), Toon(c, Col(r, 0, "#734D33")), false);
                        Prim(c, PrimitiveType.Sphere, "TreeCrown", new Vector3(x, r.crownY * s, z), new Vector3(r.crownW * s, r.crownH * s, r.crownW * s), Toon(c, Col(r, 1 + i % 2, "#33A64D")), false);
                        if (r.crown2)
                            Prim(c, PrimitiveType.Sphere, "TreeCrown2", new Vector3(x + 0.7f * s, (r.crownY + 0.8f) * s, z), Vector3.one * 1.8f * s, Toon(c, Col(r, 2, "#59C759")), false);
                        break;
                    case "boulder":
                        Prim(c, PrimitiveType.Sphere, "Boulder", new Vector3(x, 0.25f * s, z), new Vector3(1.4f * s, 0.9f * s, 1.1f * s), Toon(c, Col(r, 0, "#ADB3BF")), false, yaw);
                        break;
                    case "flower":
                        Prim(c, PrimitiveType.Sphere, "Flower", new Vector3(x, 0.16f, z), Vector3.one * 0.3f, Toon(c, Col(r, i, "#FFFFFF")), false);
                        break;
                    case "mushroom":
                        Prim(c, PrimitiveType.Cylinder, "MushStem", new Vector3(x, 0.25f * s, z), new Vector3(0.22f * s, 0.25f * s, 0.22f * s), Toon(c, "#F2EBD1"), false);
                        Prim(c, PrimitiveType.Sphere, "MushCap", new Vector3(x, 0.55f * s, z), new Vector3(0.9f * s, 0.5f * s, 0.9f * s), Toon(c, Col(r, i, "#E64040")), false);
                        break;
                    case "fern":
                        Prim(c, PrimitiveType.Sphere, "Fern", new Vector3(x, 0.25f * s, z), new Vector3(1.3f * s, 0.5f * s, 0.9f * s), Toon(c, Col(r, i, "#38994D")), false, yaw);
                        break;
                    case "bush":
                        // 가로로 고르게 늘어놓는다(z 는 zMin 한 줄)
                        float bx = r.xMin + (r.xMax - r.xMin) * i / n + R() * 2f;
                        Prim(c, PrimitiveType.Sphere, "Bush", new Vector3(bx, 0.5f, r.zMin), new Vector3(2.5f, 1.35f, 1.6f), Toon(c, Col(r, i, "#33A64D")), false);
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
                        Prim(c, PrimitiveType.Cylinder, "Vine", new Vector3(vx, r.y - h * 0.5f, r.zMin), new Vector3(0.08f, h * 0.5f, 0.08f), Toon(c, Col(r, 0, "#38994D")), false);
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

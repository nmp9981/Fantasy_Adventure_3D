using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>
    /// 에버플래닛풍의 몬스터 모습: 밝은 색, 단순한 눈, 광택, 통통 튀는 숨쉬기. 종류마다 도형을 조립해 만든다. 모양은 키 1(-0.5~0.5) 안에 만들고 몸통 크기로 늘린다.
    /// 옆에서 볼 때도 얼굴이 보이도록 카메라 쪽으로 반쯤 돌린다.
    /// </summary>
    public class MonsterModel : MonoBehaviour
    {
        static readonly Dictionary<(Color, bool), Material> Materials = new Dictionary<(Color, bool), Material>();
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        static readonly Color Dark = new Color(0.14f, 0.08f, 0.1f);
        static readonly Color Cream = new Color(1f, 0.93f, 0.76f);
        static readonly Color Blush = new Color(1f, 0.55f, 0.66f);
        static readonly Color Leaf = new Color(0.55f, 0.9f, 0.3f);

        delegate void Shape(PrimitiveType type, string name, float x, float y, float z, float sx, float sy, float sz, Color c,
                            float tilt = 0f, float pitch = 0f);

        /// <summary>몸통(body)에 kind(monsters.json 의 종류) 모습을 입힌다.</summary>
        public static void Build(GameObject body, string kind)
        {
            body.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            // 몸통 구는 보이지 않게 지우고 모습만 남긴다.
            DestroyImmediate(body.GetComponent<MeshRenderer>());
            DestroyImmediate(body.GetComponent<MeshFilter>());
            var look = new GameObject("Look_" + kind).transform;
            look.SetParent(body.transform, false);
            body.AddComponent<MonsterModel>();

            void Add(PrimitiveType type, string name, float x, float y, float z, float sx, float sy, float sz, Color c,
                     float tilt, float pitch)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(look, false);
                go.transform.localPosition = new Vector3(x, y, z);
                go.transform.localScale = new Vector3(sx, sy, sz);
                go.transform.localRotation = Quaternion.Euler(pitch, 0f, tilt);
                // 눈·볼·광택은 외곽선 없이 그려야 또렷하다.
                bool outline = name != "Eye" && name != "Iris" && name != "Cheek" && name != "Gloss";
                go.GetComponent<MeshRenderer>().sharedMaterial = Mat(c, outline);
            }

            switch (kind)
            {
                case "snail": Snail(Add, new Color(0.2f, 0.78f, 0.68f)); break;
                case "blue_snail": Snail(Add, new Color(0.32f, 0.6f, 1f)); break;
                case "red_snail": Snail(Add, new Color(1f, 0.38f, 0.36f)); break;
                case "spore": Spore(Add); break;
                case "stump": Stump(Add, new Color(0.64f, 0.42f, 0.24f), new Color(0.42f, 0.26f, 0.15f), new Color(1f, 0.82f, 0.52f),
                                    new Color(0.46f, 0.72f, 0.24f)); break;
                case "dark_stump": Stump(Add, new Color(0.36f, 0.25f, 0.27f), new Color(0.21f, 0.13f, 0.17f), new Color(0.68f, 0.52f, 0.44f),
                                         new Color(0.4f, 0.3f, 0.52f)); break;
                case "axe_stump": Stump(Add, new Color(0.56f, 0.36f, 0.2f), new Color(0.34f, 0.2f, 0.11f), new Color(0.95f, 0.76f, 0.46f),
                                        new Color(0.38f, 0.58f, 0.2f), true); break;
                case "slime": Slime(Add, new Color(0.54f, 0.95f, 0.36f), new Color(0.18f, 0.38f, 0.14f)); break;
                case "bubbling": Slime(Add, new Color(0.28f, 0.66f, 1f), new Color(0.08f, 0.2f, 0.45f), Color.white); break;
                case "pig": Pig(Add, new Color(1f, 0.73f, 0.77f), new Color(0.96f, 0.5f, 0.6f)); break;
                case "ribbon_pig": Pig(Add, new Color(1f, 0.86f, 0.83f), new Color(0.98f, 0.6f, 0.62f)); Ribbon(Add); break;
                case "orange_mushroom": OrangeMushroom(Add); break;
                case "wild_boar": Boar(Add, new Color(0.62f, 0.53f, 0.46f), new Color(0.35f, 0.27f, 0.23f)); break;
                case "fire_boar": Boar(Add, new Color(0.56f, 0.24f, 0.18f), new Color(0.3f, 0.12f, 0.1f)); Flames(Add); break;
                case "evil_eye": Lizard(Add, new Color(1f, 0.74f, 0.16f), new Color(0.92f, 0.5f, 0.1f), Dark); break;
                case "curse_eye": Lizard(Add, new Color(0.36f, 0.78f, 0.3f), new Color(0.2f, 0.52f, 0.22f), new Color(0.8f, 0.1f, 0.14f)); break;
                case "jr_necki": Necki(Add); break;
                case "dark_axe_stump": Stump(Add, new Color(0.3f, 0.24f, 0.24f), new Color(0.16f, 0.12f, 0.14f), new Color(0.62f, 0.5f, 0.42f),
                                             new Color(0.34f, 0.3f, 0.4f), true); break;
                case "ligator": Ligator(Add, new Color(0.34f, 0.55f, 0.24f), new Color(0.2f, 0.35f, 0.15f), new Color(0.87f, 0.86f, 0.52f)); break;
                case "croco": Ligator(Add, new Color(0.54f, 0.45f, 0.2f), new Color(0.33f, 0.26f, 0.11f), new Color(0.93f, 0.82f, 0.52f)); break;
                case "cold_eye": Lizard(Add, new Color(0.86f, 0.89f, 0.95f), new Color(0.52f, 0.62f, 0.8f), new Color(0.82f, 0.1f, 0.16f)); break;
                case "iron_hog": IronHog(Add); break;
                case "stone_golem": Golem(Add, new Color(0.74f, 0.69f, 0.58f), new Color(0.43f, 0.37f, 0.31f), new Color(0.48f, 0.43f, 0.36f)); break;
                case "dark_stone_golem": Golem(Add, new Color(0.38f, 0.39f, 0.43f), new Color(0.2f, 0.2f, 0.24f), new Color(0.64f, 0.66f, 0.72f)); break;
                case "red_drake": Drake(Add, new Color(0.68f, 0.22f, 0.22f), new Color(0.36f, 0.15f, 0.14f)); break;
                case "melody": Melody(Add); break;
                case "mushmom": Mushmom(Add); break;
                case "wild_cargo": WildCargo(Add); break;
                case "tauromacis": Taur(Add, new Color(0.55f, 0.17f, 0.24f), false); break;
                case "taurospear": Taur(Add, new Color(0.17f, 0.23f, 0.5f), true); break;
                case "jr_balrog": Balrog(Add); break;
                case "copper_drake": Drake(Add, new Color(0.5f, 0.52f, 0.24f), new Color(0.56f, 0.33f, 0.18f)); break;
                case "drake": Drake(Add, new Color(0.18f, 0.45f, 0.5f), new Color(0.14f, 0.24f, 0.34f)); break;
                case "zombie_lupin": Lupin(Add, new Color(0.62f, 0.6f, 0.62f), new Color(0.88f, 0.86f, 0.84f)); Halo(Add); break;
                case "wraith": Wraith(Add); Tatters(Add); break;
                case "lupin": Lupin(Add, new Color(0.76f, 0.52f, 0.28f), new Color(1f, 0.86f, 0.64f)); break;
                case "jr_wraith": Wraith(Add); break;
                case "blue_mushroom": BlueMushroom(Add); break;
                case "green_mushroom": GreenMushroom(Add); break;
                case "horny_mushroom": HornyMushroom(Add); break;
                case "zombie_mushroom": ZombieMushroom(Add); break;
                case "octopus": Octopus(Add); break;
                case "stirge": Stirge(Add); break;
                default: Debug.LogWarning("몬스터 모습이 없습니다: " + kind); break;
            }

            // 긴 몸은 정면에서 보이지 않으므로 옆으로 튼다.
            var rig = look;          // 부품이 실제로 달린 곳
            float turn = kind == "ligator" || kind == "croco" ? 62f
                       : kind == "evil_eye" || kind == "curse_eye" || kind == "cold_eye" ? 48f
                       : kind == "drake" || kind == "copper_drake" || kind == "red_drake" ? 50f
                       : kind == "melody" || kind == "wild_cargo" ? 55f
                       : kind == "iron_hog" ? 40f : kind == "tauromacis" || kind == "taurospear" ? 68f : 0f;
            if (turn != 0f)
            {
                var side = new GameObject("Side").transform;
                side.SetParent(look, false);
                for (int i = look.childCount - 2; i >= 0; i--) look.GetChild(i).SetParent(side, false);
                side.localRotation = Quaternion.Euler(0f, turn, 0f);
                rig = side;
            }
            var limbs = Merge(rig, kind);
            body.AddComponent<MonsterMotion>().Setup(kind, look, limbs, SurfacePoints(look));
        }

        static readonly string[] LegParts = { "Leg", "LegTip", "Curl", "Root", "Foot", "Toe", "Shin", "Thigh", "Hoof", "Paw", "Greave" };
        static readonly string[] WingParts = { "Wing", "WingBone", "WingClaw", "Scallop", "Bone" };

        /// <summary>
        /// 도형을 재질별로 합친다. 다리와 날개는 따로 움직이도록 부위마다 관절을 만들어 그 아래에 합친다.
        /// 같은 종류는 메시를 함께 쓴다.
        /// </summary>
        static List<MonsterMotion.Limb> Merge(Transform rig, string kind)
        {
            var motion = MonsterMotion.Values;
            bool flying = System.Array.IndexOf(motion.flying, kind) >= 0, crawling = System.Array.IndexOf(motion.crawling, kind) >= 0;
            var body = new List<MeshRenderer>();
            var legs = new List<MeshRenderer>();
            var wings = new List<MeshRenderer>();
            foreach (var r in rig.GetComponentsInChildren<MeshRenderer>())
            {
                string part = r.name;
                if (System.Array.IndexOf(WingParts, part) >= 0 || (kind == "stirge" && part == "Claw")) wings.Add(r);
                else if (!flying && !crawling && System.Array.IndexOf(LegParts, part) >= 0) legs.Add(r);
                else body.Add(r);
            }

            var groups = new SortedDictionary<int, List<MeshRenderer>>();      // 0~3: 다리(왼쪽 1, 앞 2), 4~5: 날개
            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var r in legs)
            {
                float z = rig.InverseTransformPoint(r.transform.position).z;
                minZ = Mathf.Min(minZ, z); maxZ = Mathf.Max(maxZ, z);
            }
            bool fourLegs = maxZ - minZ > 0.3f;
            void Group(int key, MeshRenderer r)
            {
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<MeshRenderer>();
                list.Add(r);
            }
            foreach (var r in legs)
            {
                var at = rig.InverseTransformPoint(r.transform.position);
                Group((at.x < 0f ? 1 : 0) + (fourLegs && at.z > (minZ + maxZ) * 0.5f ? 2 : 0), r);
            }
            foreach (var r in wings) Group(rig.InverseTransformPoint(r.transform.position).x < 0f ? 5 : 4, r);

            var limbs = new List<MonsterMotion.Limb>();
            var keep = new HashSet<GameObject>();
            foreach (var group in groups)
            {
                bool wing = group.Key >= 4;
                float side = (group.Key & 1) != 0 ? -1f : 1f;
                Vector3 sum = Vector3.zero;
                float top = float.MinValue, inner = float.MaxValue;
                foreach (var r in group.Value)
                {
                    var at = rig.InverseTransformPoint(r.transform.position);
                    sum += at;
                    top = Mathf.Max(top, at.y);
                    inner = Mathf.Min(inner, Mathf.Abs(at.x));
                }
                var center = sum / group.Value.Count;
                // 다리는 윗부분, 날개는 몸에 가까운 쪽을 축으로 삼는다.
                var home = wing ? new Vector3(side * inner * 0.5f, center.y, center.z) : new Vector3(center.x, top + 0.04f, center.z);
                var pivot = new GameObject(wing ? "Wing" : "Leg").transform;
                pivot.SetParent(rig, false);
                pivot.localPosition = home;
                foreach (var r in group.Value) r.transform.SetParent(pivot, true);
                var parts = Fantasy.World.MeshCombiner.Combine(pivot, group.Value, 0f, cache: Meshes, cacheKey: kind + "/" + group.Key);
                Prune(pivot, parts);
                keep.Add(pivot.gameObject);
                bool front = (group.Key & 2) != 0, left = (group.Key & 1) != 0;
                limbs.Add(new MonsterMotion.Limb { pivot = pivot, home = home, wing = wing, side = side, phase = front != left ? Mathf.PI : 0f });
            }

            var made = Fantasy.World.MeshCombiner.Combine(rig, body, 0f, cache: Meshes, cacheKey: kind);
            keep.UnionWith(made);
            Prune(rig, keep);
            return limbs;
        }

        /// <summary>합치고 남은 빈 부품을 지운다.</summary>
        static void Prune(Transform parent, ICollection<GameObject> keep)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                if (!keep.Contains(parent.GetChild(i).gameObject)) DestroyImmediate(parent.GetChild(i).gameObject);
        }

        /// <summary>look 좌표로 본 겉면의 점들(일부만 고른다). 넘어질 때 바닥에 맞추는 데 쓴다.</summary>
        static Vector3[] SurfacePoints(Transform look)
        {
            var points = new List<Vector3>();
            foreach (var filter in look.GetComponentsInChildren<MeshFilter>())
            {
                var toLook = look.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var vertices = filter.sharedMesh.vertices;
                for (int i = 0; i < vertices.Length; i += 23) points.Add(toLook.MultiplyPoint3x4(vertices[i]));
            }
            return points.ToArray();
        }

        const PrimitiveType Ball = PrimitiveType.Sphere, Pill = PrimitiveType.Capsule, Tube = PrimitiveType.Cylinder;

        /// <summary>단순한 눈 한 쌍: 작은 검은 타원. white 면 흰자 위에 눈동자를 얹고, pupil 로 눈동자 색을 바꾼다.</summary>
        static void Eyes(Shape add, float x, float y, float z, float size, bool white = false, Color? pupil = null)
        {
            foreach (int side in new[] { -1, 1 })
            {
                if (white) add(Ball, "EyeWhite", side * x, y, z, size, size * 1.05f, size * 0.8f, Color.white);
                float pz = white ? z + size * 0.34f : z;
                float p = size * (white ? 0.5f : 0.68f);
                add(Ball, "Eye", side * x, y, pz, p, p * 1.15f, p * 0.6f, pupil ?? Dark);
            }
        }

        /// <summary>타원체(가운데 c, 크기 size)의 dir 쪽 표면에 광택 점을 붙인다.</summary>
        static void Gloss(Shape add, Vector3 c, Vector3 size, Vector3 dir, float w, Color body, float tilt = 30f)
        {
            dir.Normalize();
            var half = size * 0.5f;
            var q = new Vector3(dir.x / half.x, dir.y / half.y, dir.z / half.z);
            var at = c + dir / q.magnitude;
            var shine = Color.Lerp(body, Color.white, 0.75f);
            add(Ball, "Gloss", at.x, at.y, at.z, w, w * 0.62f, w * 0.45f, shine, tilt);
        }

        /// <summary>달팽이: 크림색 몸, 더듬이 눈, 고리 무늬 껍데기와 그 위의 새잎.</summary>
        static void Snail(Shape add, Color shell)
        {
            var light = Color.Lerp(shell, Color.white, 0.45f);
            add(Ball, "Foot", 0f, -0.39f, 0.05f, 0.48f, 0.22f, 0.98f, Cream);
            add(Ball, "Neck", 0f, -0.2f, 0.33f, 0.4f, 0.46f, 0.38f, Cream);
            add(Ball, "Shell", 0f, -0.02f, -0.18f, 0.54f, 0.74f, 0.66f, shell);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Ring", side * 0.24f, -0.02f, -0.18f, 0.1f, 0.48f, 0.44f, light);
                add(Ball, "Core", side * 0.28f, -0.02f, -0.18f, 0.08f, 0.22f, 0.2f, shell);
                add(Pill, "Stalk", side * 0.11f, 0.11f, 0.39f, 0.06f, 0.13f, 0.06f, Cream, -side * 14f);
                add(Ball, "Cheek", side * 0.16f, -0.2f, 0.49f, 0.09f, 0.06f, 0.05f, Blush);
            }
            Eyes(add, 0.15f, 0.28f, 0.4f, 0.23f, true);
            foreach (int side in new[] { -1, 1 })
                Gloss(add, new Vector3(0f, -0.02f, -0.18f), new Vector3(0.54f, 0.74f, 0.66f), new Vector3(side * 0.5f, 0.75f, 0.45f), 0.15f, shell, side * -30f);
            add(Ball, "Mouth", 0f, -0.24f, 0.52f, 0.1f, 0.04f, 0.03f, Dark);
            add(Ball, "Sprout", -0.09f, 0.38f, -0.18f, 0.2f, 0.07f, 0.12f, Leaf, -28f);
            add(Ball, "Sprout", 0.09f, 0.38f, -0.18f, 0.2f, 0.07f, 0.12f, Leaf, 28f);
        }

        /// <summary>작은 포자 버섯: 밤색 갓 위에 쌍떡잎, 감은 듯 웃는 눈.</summary>
        static void Spore(Shape add)
        {
            var cap = new Color(0.93f, 0.44f, 0.32f);
            add(Ball, "Stem", 0f, -0.18f, 0f, 0.66f, 0.56f, 0.6f, Cream);
            add(Ball, "Cap", 0f, 0.13f, -0.03f, 0.98f, 0.38f, 0.92f, cap);
            add(Ball, "CapTop", 0f, 0.24f, -0.04f, 0.64f, 0.26f, 0.6f, cap);
            add(Ball, "Spot", -0.27f, 0.22f, 0.32f, 0.16f, 0.1f, 0.1f, Cream);
            add(Ball, "Spot", 0.3f, 0.19f, 0.28f, 0.12f, 0.08f, 0.09f, Cream);
            add(Pill, "Sprig", 0f, 0.4f, -0.04f, 0.04f, 0.05f, 0.04f, Leaf);
            add(Ball, "Leaf", -0.11f, 0.45f, -0.04f, 0.22f, 0.08f, 0.13f, Leaf, -22f);
            add(Ball, "Leaf", 0.11f, 0.45f, -0.04f, 0.22f, 0.08f, 0.13f, Leaf, 22f);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Cheek", side * 0.25f, -0.23f, 0.24f, 0.11f, 0.07f, 0.05f, Blush);
                add(Ball, "Foot", side * 0.19f, -0.43f, 0.08f, 0.24f, 0.14f, 0.32f, cap);
            }
            Eyes(add, 0.14f, -0.13f, 0.29f, 0.13f);
            add(Ball, "Mouth", 0f, -0.26f, 0.29f, 0.06f, 0.04f, 0.03f, Dark);
            Gloss(add, new Vector3(0f, 0.24f, -0.04f), new Vector3(0.64f, 0.26f, 0.6f), new Vector3(-0.5f, 0.6f, 0.55f), 0.18f, cap);
        }

        /// <summary>그루터기: 나이테가 보이는 밑동, 뿌리 발, 옹이 입과 호박색 눈.</summary>
        static void Stump(Shape add, Color bark, Color deep, Color wood, Color moss, bool axe = false)
        {
            add(Tube, "Trunk", 0f, -0.07f, 0f, 0.62f, 0.36f, 0.62f, bark);
            add(Tube, "Top", 0f, 0.3f, 0f, 0.56f, 0.015f, 0.56f, wood);
            add(Tube, "Ring", 0f, 0.317f, 0f, 0.36f, 0.004f, 0.36f, bark);
            add(Tube, "Heart", 0f, 0.323f, 0f, 0.26f, 0.004f, 0.26f, wood);
            foreach (int side in new[] { -1, 1 })
            {
                add(Pill, "Root", side * 0.31f, -0.36f, 0.08f, 0.18f, 0.18f, 0.18f, bark, side * 48f);
                add(Pill, "Root", side * 0.17f, -0.38f, -0.24f, 0.16f, 0.15f, 0.16f, deep, side * 30f);
                add(Ball, "Socket", side * 0.14f, 0.03f, 0.28f, 0.2f, 0.21f, 0.08f, deep);
                                add(Ball, "Brow", side * 0.15f, 0.18f, 0.3f, 0.22f, 0.07f, 0.1f, moss, side * 14f);
                add(Ball, "Cheek", side * 0.22f, -0.11f, 0.27f, 0.11f, 0.07f, 0.05f, Blush);
            }
            Eyes(add, 0.14f, 0.03f, 0.32f, 0.18f, true);
            add(Ball, "Knot", 0f, -0.18f, 0.3f, 0.13f, 0.09f, 0.06f, deep);
            if (axe)
            {
                // 밑동에 비스듬히 박힌 도끼: 날은 나무에 파묻히고 자루는 옆으로 뻗는다.
                var steel = new Color(0.72f, 0.76f, 0.84f);
                add(PrimitiveType.Cube, "Blade", -0.1f, 0.37f, 0.02f, 0.2f, 0.15f, 0.07f, steel, 18f);
                add(PrimitiveType.Cube, "Edge", -0.14f, 0.31f, 0.02f, 0.21f, 0.04f, 0.08f, Color.white, 18f);
                add(Pill, "Handle", 0.19f, 0.45f, 0.02f, 0.065f, 0.25f, 0.065f, new Color(0.78f, 0.52f, 0.28f), -74f);
                return;
            }
            add(Pill, "Twig", 0.17f, 0.38f, -0.06f, 0.05f, 0.08f, 0.05f, deep, -24f);
            add(Ball, "Leaf", 0.26f, 0.45f, -0.06f, 0.2f, 0.09f, 0.12f, Leaf, 18f);
            add(Ball, "Leaf", 0.13f, 0.47f, -0.06f, 0.17f, 0.08f, 0.11f, Leaf, -34f);
        }

        /// <summary>슬라임: 머리 끝에 줄로 방울이 달린 물방울 모양.</summary>
        static void Slime(Shape add, Color jelly, Color mouth, Color? pupil = null)
        {
            add(Ball, "Body", 0f, -0.12f, 0f, 0.94f, 0.72f, 0.88f, jelly);
            add(Ball, "Skirt", 0f, -0.37f, 0f, 1.04f, 0.26f, 0.98f, jelly);
            add(Ball, "Peak", 0.01f, 0.22f, 0f, 0.4f, 0.34f, 0.38f, jelly);
            // 꼭대기에서 옆으로 휘어 내려온 줄 끝에 방울이 달렸다.
            Vector2 from = new Vector2(0.04f, 0.34f), bend = new Vector2(0.34f, 0.62f), to = new Vector2(0.52f, 0.2f);
            var last = from;
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                var p = Vector2.Lerp(Vector2.Lerp(from, bend, t), Vector2.Lerp(bend, to, t), t);
                var mid = (last + p) * 0.5f; var d = p - last;
                add(Pill, "Cord", mid.x, mid.y, 0.04f, 0.045f, d.magnitude * 0.5f + 0.02f, 0.045f, jelly,
                    Mathf.Atan2(-d.x, d.y) * Mathf.Rad2Deg);
                last = p;
            }
            add(Ball, "Bead", to.x, to.y - 0.07f, 0.04f, 0.19f, 0.19f, 0.19f, jelly);
            Gloss(add, new Vector3(to.x, to.y - 0.07f, 0.04f), Vector3.one * 0.19f, new Vector3(-0.5f, 0.6f, 0.6f), 0.07f, jelly);
            Gloss(add, new Vector3(0f, -0.12f, 0f), new Vector3(0.94f, 0.72f, 0.88f), new Vector3(-0.55f, 0.6f, 0.55f), 0.2f, jelly, 34f);
            Gloss(add, new Vector3(0f, -0.12f, 0f), new Vector3(0.94f, 0.72f, 0.88f), new Vector3(-0.8f, 0.25f, 0.55f), 0.08f, jelly);
            Eyes(add, 0.2f, -0.09f, 0.42f, 0.17f, false, pupil);
            foreach (int side in new[] { -1, 1 })
                add(Ball, "Cheek", side * 0.33f, -0.23f, 0.33f, 0.12f, 0.07f, 0.05f, Blush);
            add(Ball, "Mouth", 0f, -0.25f, 0.45f, 0.18f, 0.1f, 0.05f, mouth);
        }

        /// <summary>돼지: 둥근 몸에 납작코, 뾰족한 귀, 말린 꼬리.</summary>
        static void Pig(Shape add, Color pink, Color deep)
        {
            add(Ball, "Body", 0f, -0.03f, -0.06f, 0.8f, 0.72f, 0.94f, pink);
            add(Ball, "Snout", 0f, -0.08f, 0.42f, 0.34f, 0.24f, 0.16f, deep);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Nostril", side * 0.07f, -0.08f, 0.5f, 0.06f, 0.09f, 0.03f, Dark);
                add(Ball, "Ear", side * 0.24f, 0.34f, 0.14f, 0.17f, 0.29f, 0.09f, pink, -side * 30f);
                add(Ball, "EarIn", side * 0.24f, 0.33f, 0.18f, 0.09f, 0.18f, 0.04f, deep, -side * 30f);
                add(Ball, "Cheek", side * 0.29f, -0.1f, 0.31f, 0.12f, 0.08f, 0.08f, Blush);
                add(Tube, "Leg", side * 0.23f, -0.37f, 0.2f, 0.18f, 0.13f, 0.18f, pink);
                add(Tube, "Leg", side * 0.23f, -0.37f, -0.3f, 0.18f, 0.13f, 0.18f, pink);
            }
            Eyes(add, 0.17f, 0.12f, 0.36f, 0.19f, true);
            Gloss(add, new Vector3(0f, -0.03f, -0.06f), new Vector3(0.8f, 0.72f, 0.94f), new Vector3(-0.45f, 0.8f, 0.35f), 0.19f, pink);
            add(Ball, "Tail", 0f, 0.05f, -0.53f, 0.08f, 0.08f, 0.08f, deep);
            add(Ball, "Tail", 0.05f, 0.11f, -0.56f, 0.07f, 0.07f, 0.07f, deep);
            add(Ball, "Tail", 0f, 0.16f, -0.55f, 0.06f, 0.06f, 0.06f, deep);
        }

        /// <summary>주황버섯: 별 무늬가 있는 주황 갓과 통통한 대, 짧은 팔.</summary>
        static void OrangeMushroom(Shape add)
        {
            var cap = new Color(1f, 0.62f, 0.12f);
            var star = new Color(1f, 0.9f, 0.35f);
            add(Ball, "Stem", 0f, -0.17f, 0f, 0.64f, 0.6f, 0.58f, Cream);
            add(Ball, "Base", 0f, -0.38f, 0f, 0.54f, 0.24f, 0.5f, Cream);   // 발 없이 몸통이 바닥에 닿는다
            add(Ball, "Gill", 0f, 0.1f, 0f, 0.92f, 0.16f, 0.86f, new Color(0.94f, 0.76f, 0.5f));
            add(Ball, "Cap", 0f, 0.23f, -0.03f, 1.06f, 0.42f, 0.98f, cap);
            add(Ball, "Knob", 0.04f, 0.43f, -0.03f, 0.22f, 0.16f, 0.2f, cap);
            foreach (var spot in new[] { new Vector3(-0.27f, 0.3f, 0.36f), new Vector3(0.3f, 0.27f, 0.34f) })
            {
                add(Ball, "Star", spot.x, spot.y, spot.z, 0.17f, 0.05f, 0.08f, star, 0f);
                add(Ball, "Star", spot.x, spot.y, spot.z, 0.05f, 0.15f, 0.08f, star, 0f);
            }
            Eyes(add, 0.14f, -0.09f, 0.27f, 0.15f);
            Gloss(add, new Vector3(0f, 0.23f, -0.03f), new Vector3(1.06f, 0.42f, 0.98f), new Vector3(-0.12f, 0.75f, 0.6f), 0.2f, cap, 12f);
            foreach (int side in new[] { -1, 1 })
            {
                add(Pill, "Brow", side * 0.14f, 0.045f, 0.29f, 0.03f, 0.055f, 0.03f, Dark, side * 68f);
                add(Ball, "Cheek", side * 0.25f, -0.21f, 0.22f, 0.12f, 0.08f, 0.05f, Blush);
                add(Ball, "Hand", side * 0.35f, -0.2f, 0.05f, 0.14f, 0.24f, 0.16f, Cream, side * 36f);
            }
            add(Ball, "Mouth", 0f, -0.22f, 0.29f, 0.1f, 0.06f, 0.03f, new Color(0.6f, 0.16f, 0.22f));
        }

        /// <summary>리본돼지의 빨간 리본: 목에 두른 띠와 머리 위의 나비매듭.</summary>
        static void Ribbon(Shape add)
        {
            var red = new Color(0.95f, 0.18f, 0.24f);
            add(Ball, "Band", 0f, -0.02f, 0.15f, 0.83f, 0.75f, 0.11f, red);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Bow", side * 0.11f, 0.42f, 0.15f, 0.21f, 0.13f, 0.1f, red, side * 26f);
                add(Ball, "Tie", side * 0.05f, 0.31f, 0.2f, 0.06f, 0.14f, 0.05f, red, side * 24f);
            }
            add(Ball, "BowKnot", 0f, 0.39f, 0.18f, 0.09f, 0.09f, 0.09f, red);
        }

        /// <summary>버섯의 공통 몸: 통통한 대, 갓 밑 주름, 팔과 발. foot 이 없으면 발 없이 몸통이 바닥에 닿는다.</summary>
        static void ShroomBody(Shape add, Color stem, Color gill, Color? foot)
        {
            add(Ball, "Stem", 0f, -0.17f, 0f, 0.66f, 0.62f, 0.6f, stem);
            add(Ball, "Gill", 0f, 0.09f, 0f, 0.88f, 0.15f, 0.82f, gill);
            if (foot == null) add(Ball, "Base", 0f, -0.38f, 0f, 0.56f, 0.24f, 0.52f, stem);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Hand", side * 0.35f, -0.21f, 0.05f, 0.14f, 0.23f, 0.16f, stem, side * 36f);
                if (foot != null) add(Ball, "Foot", side * 0.19f, -0.43f, 0.1f, 0.27f, 0.14f, 0.35f, foot.Value);
            }
        }

        /// <summary>파란버섯: 둥글고 큰 파란 갓, 점무늬, 작은 눈과 일자 입.</summary>
        static void BlueMushroom(Shape add)
        {
            var cap = new Color(0.16f, 0.58f, 0.96f);
            var spot = new Color(0.7f, 0.9f, 1f);
            ShroomBody(add, Cream, new Color(0.9f, 0.8f, 0.62f), null);
            add(Ball, "Cap", 0f, 0.24f, -0.03f, 1.04f, 0.46f, 0.96f, cap);
            add(Ball, "CapTop", 0f, 0.35f, -0.04f, 0.66f, 0.28f, 0.6f, cap);
            add(Ball, "Spot", -0.29f, 0.29f, 0.35f, 0.17f, 0.11f, 0.1f, spot);
            add(Ball, "Spot", 0.33f, 0.24f, 0.31f, 0.12f, 0.08f, 0.09f, spot);
            Eyes(add, 0.13f, -0.09f, 0.28f, 0.12f);
            add(Ball, "Mouth", 0f, -0.21f, 0.3f, 0.12f, 0.028f, 0.03f, Dark);
            foreach (int side in new[] { -1, 1 })
                add(Ball, "Cheek", side * 0.25f, -0.2f, 0.22f, 0.11f, 0.07f, 0.05f, Blush);
            Gloss(add, new Vector3(0f, 0.35f, -0.04f), new Vector3(0.66f, 0.28f, 0.6f), new Vector3(-0.35f, 0.7f, 0.6f), 0.2f, cap, 14f);
        }

        /// <summary>초록버섯: 챙이 넓고 끝이 뾰족한 삿갓 모양의 풀색 갓.</summary>
        static void GreenMushroom(Shape add)
        {
            var cap = new Color(0.45f, 0.66f, 0.28f);
            var light = new Color(0.72f, 0.86f, 0.46f);
            ShroomBody(add, Cream, new Color(0.82f, 0.82f, 0.58f), new Color(0.72f, 0.6f, 0.38f));
            add(Ball, "Brim", 0f, 0.17f, -0.02f, 1.1f, 0.2f, 1.02f, cap);
            add(Ball, "Cap", 0f, 0.26f, -0.04f, 0.78f, 0.3f, 0.72f, cap);
            add(Ball, "CapTop", 0.03f, 0.37f, -0.04f, 0.42f, 0.22f, 0.4f, cap);
            add(Ball, "Tip", 0.09f, 0.45f, -0.04f, 0.18f, 0.12f, 0.17f, cap, -28f);
            add(Ball, "Stripe", -0.2f, 0.27f, 0.3f, 0.2f, 0.05f, 0.06f, light, 26f);
            add(Ball, "Stripe", 0.24f, 0.25f, 0.29f, 0.16f, 0.045f, 0.06f, light, -24f);
            Eyes(add, 0.13f, -0.08f, 0.28f, 0.11f);
            add(Ball, "Mouth", 0f, -0.21f, 0.3f, 0.07f, 0.045f, 0.03f, Dark);
            foreach (int side in new[] { -1, 1 })
                add(Ball, "Cheek", side * 0.24f, -0.19f, 0.23f, 0.11f, 0.07f, 0.05f, Blush);
            Gloss(add, new Vector3(0f, 0.26f, -0.04f), new Vector3(0.78f, 0.3f, 0.72f), new Vector3(-0.5f, 0.7f, 0.5f), 0.15f, cap);
        }

        /// <summary>뿔버섯: 청회색 갓에 짧은 뿔이 잔뜩 돋았고, 눈썹을 찌푸렸다.</summary>
        static void HornyMushroom(Shape add)
        {
            var cap = new Color(0.33f, 0.5f, 0.7f);
            var horn = new Color(0.8f, 0.87f, 0.95f);
            ShroomBody(add, Cream, new Color(0.7f, 0.74f, 0.8f), new Color(0.55f, 0.46f, 0.4f));
            add(Ball, "Cap", 0f, 0.2f, -0.03f, 1.02f, 0.38f, 0.94f, cap);
            foreach (var h in new[] { new Vector4(-0.33f, 0.34f, 0.05f, 40f), new Vector4(0.33f, 0.34f, 0.05f, -40f),
                                      new Vector4(-0.13f, 0.41f, -0.1f, 14f), new Vector4(0.14f, 0.41f, -0.1f, -14f),
                                      new Vector4(-0.18f, 0.33f, 0.28f, 20f), new Vector4(0.19f, 0.33f, 0.28f, -20f) })
            {
                add(Ball, "Horn", h.x, h.y, h.z, 0.11f, 0.19f, 0.11f, cap, h.w);
                float r = h.w * Mathf.Deg2Rad;
                add(Ball, "HornTip", h.x - Mathf.Sin(r) * 0.08f, h.y + Mathf.Cos(r) * 0.08f, h.z, 0.055f, 0.09f, 0.055f, horn, h.w);
            }
            Eyes(add, 0.13f, -0.09f, 0.28f, 0.12f);
            foreach (int side in new[] { -1, 1 })
                add(Pill, "Brow", side * 0.14f, 0.025f, 0.3f, 0.03f, 0.065f, 0.03f, Dark, side * 68f);
            add(Ball, "Mouth", 0f, -0.23f, 0.3f, 0.09f, 0.035f, 0.03f, Dark);
        }

        /// <summary>좀비버섯: 빛바랜 갓과 창백한 대, 이마의 노란 부적, 반쯤 감긴 눈.</summary>
        static void ZombieMushroom(Shape add)
        {
            var cap = new Color(0.62f, 0.5f, 0.42f);
            var pale = new Color(0.86f, 0.87f, 0.93f);
            var paper = new Color(1f, 0.86f, 0.24f);
            var ink = new Color(0.86f, 0.14f, 0.14f);
            ShroomBody(add, pale, new Color(0.62f, 0.6f, 0.66f), null);
            add(Ball, "Cap", 0f, 0.23f, -0.03f, 1.04f, 0.42f, 0.96f, cap);
            add(Ball, "Patch", 0.28f, 0.34f, 0.2f, 0.2f, 0.13f, 0.14f, new Color(0.44f, 0.35f, 0.33f), -20f);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Socket", side * 0.15f, -0.12f, 0.27f, 0.17f, 0.15f, 0.07f, new Color(0.56f, 0.52f, 0.68f));
                add(Ball, "Eye", side * 0.15f, -0.13f, 0.31f, 0.09f, 0.07f, 0.03f, Dark);
                add(Pill, "Lid", side * 0.15f, -0.085f, 0.32f, 0.03f, 0.075f, 0.03f, Dark, 90f - side * 10f);
            }
            add(Pill, "Mouth", 0f, -0.27f, 0.3f, 0.025f, 0.06f, 0.025f, Dark, 82f);
            add(PrimitiveType.Cube, "Talisman", -0.06f, 0.13f, 0.47f, 0.17f, 0.35f, 0.025f, paper, 8f);
            add(PrimitiveType.Cube, "Gloss", -0.07f, 0.22f, 0.488f, 0.11f, 0.03f, 0.01f, ink, 8f);
            add(PrimitiveType.Cube, "Gloss", -0.06f, 0.13f, 0.488f, 0.035f, 0.17f, 0.01f, ink, 8f);
            add(PrimitiveType.Cube, "Gloss", -0.05f, 0.05f, 0.488f, 0.1f, 0.03f, 0.01f, ink, 8f);
            add(PrimitiveType.Cube, "Gloss", -0.06f, 0.15f, 0.488f, 0.11f, 0.025f, 0.01f, ink, -24f);
            add(PrimitiveType.Cube, "Gloss", -0.055f, 0.1f, 0.488f, 0.11f, 0.025f, 0.01f, ink, 38f);
        }

        /// <summary>옥토퍼스: 오돌토돌한 보라 정수리, 심드렁한 눈, 구불거리는 다리.</summary>
        static void Octopus(Shape add)
        {
            var skin = new Color(0.9f, 0.3f, 0.6f);
            var crown = new Color(0.62f, 0.34f, 0.86f);
            add(Ball, "Head", 0f, 0.09f, 0f, 0.82f, 0.62f, 0.76f, skin);
            add(Ball, "Crown", 0f, 0.27f, -0.03f, 0.76f, 0.34f, 0.7f, crown);
            foreach (var b in new[] { new Vector3(-0.25f, 0.38f, 0.1f), new Vector3(0f, 0.44f, 0.02f), new Vector3(0.24f, 0.39f, 0.08f),
                                      new Vector3(-0.1f, 0.4f, 0.22f), new Vector3(0.13f, 0.39f, -0.2f) })
                add(Ball, "Bump", b.x, b.y, b.z, 0.13f, 0.12f, 0.13f, crown);
            Eyes(add, 0.17f, 0.06f, 0.33f, 0.19f, true);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Lid", side * 0.17f, 0.14f, 0.4f, 0.23f, 0.09f, 0.16f, crown, -side * 8f);
                add(Ball, "Cheek", side * 0.29f, -0.08f, 0.3f, 0.11f, 0.07f, 0.05f, Blush);
                // 다리 세 가닥씩: 아래로 내려왔다가 끝이 바깥으로 말린다.
                for (int i = 0; i < 3; i++)
                {
                    float x = side * (0.09f + i * 0.13f), z = 0.18f - i * 0.16f;
                    add(Pill, "Leg", x, -0.28f, z, 0.11f, 0.12f, 0.11f, skin, side * (10f + i * 14f));
                    add(Pill, "LegTip", x + side * 0.08f, -0.43f, z + 0.02f, 0.085f, 0.1f, 0.085f, skin, side * 68f);
                    add(Ball, "Curl", x + side * 0.17f, -0.4f, z + 0.02f, 0.085f, 0.085f, 0.085f, skin);
                }
            }
            add(Ball, "Mouth", 0f, -0.11f, 0.37f, 0.12f, 0.06f, 0.05f, new Color(0.45f, 0.08f, 0.28f));
            Gloss(add, new Vector3(0f, 0.09f, 0f), new Vector3(0.82f, 0.62f, 0.76f), new Vector3(-0.85f, 0.15f, 0.5f), 0.14f, skin);
        }

        /// <summary>스티지: 뾰족한 귀와 송곳니, 펼친 날개를 가진 작은 박쥐.</summary>
        static void Stirge(Shape add)
        {
            var fur = new Color(0.46f, 0.34f, 0.62f);
            var wing = new Color(0.74f, 0.32f, 0.56f);
            add(Ball, "Body", 0f, -0.02f, 0f, 0.6f, 0.66f, 0.54f, fur);
            add(Ball, "Belly", 0f, -0.14f, 0.17f, 0.34f, 0.3f, 0.22f, new Color(0.78f, 0.68f, 0.86f));
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Ear", side * 0.2f, 0.36f, 0f, 0.15f, 0.34f, 0.1f, fur, -side * 24f);
                add(Ball, "EarIn", side * 0.2f, 0.35f, 0.045f, 0.07f, 0.22f, 0.04f, wing, -side * 24f);
                add(Pill, "Bone", side * 0.54f, 0.17f, -0.08f, 0.07f, 0.29f, 0.07f, fur, side * -66f);
                add(Ball, "Wing", side * 0.55f, 0.03f, -0.1f, 0.6f, 0.28f, 0.06f, wing, side * 20f);
                add(Ball, "Scallop", side * 0.42f, -0.11f, -0.09f, 0.22f, 0.22f, 0.05f, wing);
                add(Ball, "Scallop", side * 0.66f, -0.03f, -0.09f, 0.2f, 0.22f, 0.05f, wing);
                add(Ball, "Claw", side * 0.82f, 0.29f, -0.07f, 0.07f, 0.11f, 0.07f, Cream, -side * 20f);
                add(Ball, "Foot", side * 0.13f, -0.4f, 0.05f, 0.14f, 0.19f, 0.18f, fur);
                add(Ball, "Gloss", side * 0.05f, -0.17f, 0.285f, 0.05f, 0.1f, 0.04f, Color.white);
                add(Pill, "Brow", side * 0.13f, 0.18f, 0.27f, 0.03f, 0.065f, 0.03f, Dark, side * 66f);
            }
            Eyes(add, 0.13f, 0.06f, 0.25f, 0.14f, true);
            add(Ball, "Mouth", 0f, -0.12f, 0.27f, 0.17f, 0.07f, 0.04f, Dark);
        }

        /// <summary>멧돼지: 돼지와 같은 몸집에 어두운 털, 갈기와 위로 솟은 엄니.</summary>
        static void Boar(Shape add, Color fur, Color dark)
        {
            var snout = Color.Lerp(fur, Color.white, 0.22f);
            add(Ball, "Body", 0f, -0.02f, -0.07f, 0.86f, 0.74f, 0.98f, fur);
            add(Ball, "Snout", 0f, -0.14f, 0.43f, 0.36f, 0.26f, 0.2f, snout);
            foreach (var m in new[] { new Vector3(0f, 0.36f, 0.14f), new Vector3(0f, 0.38f, -0.07f), new Vector3(0f, 0.35f, -0.28f) })
                add(Ball, "Mane", m.x, m.y, m.z, 0.12f, 0.27f, 0.22f, dark, 0f, -28f);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Nostril", side * 0.08f, -0.14f, 0.53f, 0.06f, 0.08f, 0.03f, Dark);
                add(Ball, "Tusk", side * 0.2f, -0.19f, 0.45f, 0.07f, 0.19f, 0.08f, Cream, -side * 28f);
                add(Ball, "Ear", side * 0.29f, 0.31f, 0.13f, 0.15f, 0.26f, 0.09f, dark, -side * 40f);
                add(Tube, "Leg", side * 0.24f, -0.37f, 0.2f, 0.19f, 0.13f, 0.19f, dark);
                add(Tube, "Leg", side * 0.24f, -0.37f, -0.32f, 0.19f, 0.13f, 0.19f, dark);
                add(Pill, "Brow", side * 0.17f, 0.22f, 0.4f, 0.05f, 0.1f, 0.05f, Dark, side * 68f);
            }
            Eyes(add, 0.17f, 0.09f, 0.37f, 0.18f, true);
            add(Ball, "Tail", 0f, 0.08f, -0.56f, 0.09f, 0.2f, 0.09f, dark, 0f, -35f);
        }

        /// <summary>파이어보어의 등과 꼬리에서 타오르는 불꽃.</summary>
        static void Flames(Shape add)
        {
            var red = new Color(1f, 0.36f, 0.1f);
            var yellow = new Color(1f, 0.86f, 0.2f);
            foreach (var f in new[] { new Vector4(-0.14f, 0.44f, 0.08f, 22f), new Vector4(0.12f, 0.5f, -0.08f, -14f),
                                      new Vector4(-0.08f, 0.47f, -0.27f, 10f), new Vector4(0.18f, 0.39f, -0.33f, -32f) })
            {
                add(Ball, "Flame", f.x, f.y, f.z, 0.17f, 0.32f, 0.15f, red, f.w);
                add(Ball, "Gloss", f.x, f.y - 0.02f, f.z + 0.08f, 0.08f, 0.19f, 0.05f, yellow, f.w);
            }
            add(Ball, "Flame", 0f, 0.2f, -0.62f, 0.17f, 0.27f, 0.15f, red);
            add(Ball, "Gloss", 0f, 0.18f, -0.55f, 0.07f, 0.14f, 0.05f, yellow);
        }

        /// <summary>외눈 도마뱀: 짧은 몸통, 앞다리 두 개, 뒤로 길게 뻗어 위로 말린 꼬리.</summary>
        static void Lizard(Shape add, Color skin, Color deep, Color pupil)
        {
            var belly = Color.Lerp(skin, Color.white, 0.55f);
            add(Ball, "Body", 0f, -0.17f, 0.06f, 0.48f, 0.42f, 0.5f, skin);
            add(Ball, "Belly", 0f, -0.23f, 0.11f, 0.41f, 0.28f, 0.42f, belly);
            add(Ball, "Neck", 0f, -0.02f, 0.25f, 0.34f, 0.4f, 0.36f, skin);
            add(Ball, "Head", 0f, 0.17f, 0.42f, 0.48f, 0.42f, 0.48f, skin);
            add(Ball, "Snout", 0f, 0.09f, 0.67f, 0.34f, 0.2f, 0.36f, skin);
            add(Ball, "Mouth", 0f, 0.0f, 0.62f, 0.33f, 0.09f, 0.4f, new Color(0.4f, 0.07f, 0.1f));
            add(Ball, "Jaw", 0f, -0.07f, 0.57f, 0.3f, 0.1f, 0.38f, belly);
            add(Ball, "EyeWhite", 0f, 0.29f, 0.58f, 0.27f, 0.27f, 0.2f, Color.white);
            add(Ball, "Eye", 0f, 0.29f, 0.685f, 0.08f, 0.15f, 0.04f, pupil);
            add(Ball, "Brow", 0f, 0.42f, 0.55f, 0.31f, 0.1f, 0.2f, deep);
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 3; i++)
                    add(PrimitiveType.Cube, "Gloss", side * (0.15f - i * 0.022f), 0.025f, 0.6f + i * 0.085f, 0.035f, 0.055f, 0.035f, Color.white);
                add(Ball, "Nostril", side * 0.07f, 0.14f, 0.83f, 0.05f, 0.04f, 0.04f, deep);
                // 다리는 앞의 두 개뿐이다.
                add(Pill, "Thigh", side * 0.29f, -0.23f, 0.18f, 0.13f, 0.14f, 0.13f, skin, side * 62f);
                add(Pill, "Shin", side * 0.41f, -0.35f, 0.21f, 0.1f, 0.11f, 0.1f, skin, side * 8f);
                add(Ball, "Foot", side * 0.42f, -0.45f, 0.26f, 0.17f, 0.09f, 0.2f, deep);
                foreach (int toe in new[] { -1, 0, 1 })
                    add(Ball, "Toe", side * 0.42f + toe * 0.06f, -0.465f, 0.37f, 0.045f, 0.05f, 0.08f, deep);
            }
            // 긴 꼬리: 바닥을 따라 뒤로 뻗다가 위로 말려 올라간다. (높이 y, 앞뒤 z, 굵기)
            var tail = new[] { new Vector3(-0.21f, -0.15f, 0.36f), new Vector3(-0.29f, -0.38f, 0.29f), new Vector3(-0.33f, -0.6f, 0.24f),
                               new Vector3(-0.34f, -0.82f, 0.21f), new Vector3(-0.29f, -1.02f, 0.18f), new Vector3(-0.18f, -1.18f, 0.16f),
                               new Vector3(-0.02f, -1.27f, 0.14f), new Vector3(0.16f, -1.27f, 0.125f), new Vector3(0.31f, -1.19f, 0.11f),
                               new Vector3(0.39f, -1.06f, 0.095f), new Vector3(0.37f, -0.95f, 0.08f) };
            for (int i = 0; i < tail.Length - 1; i++)
                for (int k = 0; k < 2; k++)
                {
                    var v = Vector3.Lerp(tail[i], tail[i + 1], k * 0.5f);
                    add(Ball, "Tail", 0f, v.x, v.y, v.z, v.z, v.z * 1.3f, skin);
                }
            // 등과 꼬리의 가시
            foreach (var s in new[] { new Vector3(0.055f, 0.1f, 0.11f), new Vector3(0.035f, -0.08f, 0.11f), new Vector3(-0.09f, -0.28f, 0.1f),
                                      new Vector3(-0.17f, -0.49f, 0.09f), new Vector3(-0.21f, -0.71f, 0.08f) })
                add(PrimitiveType.Cube, "Spine", 0f, s.x, s.y, 0.05f, s.z, s.z, deep, 0f, 45f);
            Gloss(add, new Vector3(0f, 0.17f, 0.42f), new Vector3(0.48f, 0.42f, 0.48f), new Vector3(-0.8f, 0.55f, 0.2f), 0.1f, skin);
        }

        /// <summary>주니어 네키: 똬리를 튼 작은 초록 뱀.</summary>
        static void Necki(Shape add)
        {
            var skin = new Color(0.3f, 0.74f, 0.3f);
            var belly = new Color(0.88f, 0.95f, 0.5f);
            add(Ball, "Coil", 0f, -0.36f, -0.03f, 1.06f, 0.29f, 0.98f, skin);
            add(Ball, "Coil", 0.02f, -0.18f, -0.05f, 0.76f, 0.25f, 0.7f, skin);
            add(Pill, "Neck", 0f, 0.02f, 0.06f, 0.29f, 0.21f, 0.29f, skin);
            add(Ball, "Belly", 0f, -0.01f, 0.18f, 0.17f, 0.33f, 0.1f, belly);
            add(Ball, "Head", 0f, 0.27f, 0.11f, 0.56f, 0.45f, 0.52f, skin);
            add(Ball, "Mark", 0f, 0.44f, 0.2f, 0.17f, 0.1f, 0.15f, new Color(1f, 0.8f, 0.2f));
            add(Ball, "Tail", 0.55f, -0.31f, 0.12f, 0.25f, 0.13f, 0.17f, skin, 30f);
            Eyes(add, 0.14f, 0.29f, 0.34f, 0.15f);
            add(Ball, "Mouth", 0f, 0.15f, 0.355f, 0.17f, 0.03f, 0.04f, Dark);
            add(Pill, "Tongue", 0f, 0.11f, 0.39f, 0.035f, 0.05f, 0.035f, new Color(0.94f, 0.22f, 0.32f), 0f, 55f);
        }

        /// <summary>리게이터: 납작하고 긴 주둥이에 이빨이 드러난 악어. 등에는 돌기가 두 줄로 솟았다.</summary>
        static void Ligator(Shape add, Color skin, Color deep, Color belly)
        {
            add(Ball, "Body", 0f, -0.1f, -0.2f, 0.66f, 0.5f, 1.14f, skin);
            add(Ball, "Belly", 0f, -0.22f, -0.17f, 0.6f, 0.3f, 1.04f, belly);
            add(Ball, "Head", 0f, -0.02f, 0.38f, 0.56f, 0.42f, 0.5f, skin);
            add(Ball, "Snout", 0f, -0.04f, 0.88f, 0.34f, 0.2f, 0.9f, skin);
            add(Ball, "SnoutTip", 0f, -0.01f, 1.28f, 0.33f, 0.21f, 0.24f, skin);
            add(Ball, "Mouth", 0f, -0.13f, 0.88f, 0.3f, 0.08f, 0.84f, new Color(0.38f, 0.08f, 0.1f));
            add(Ball, "Jaw", 0f, -0.21f, 0.84f, 0.3f, 0.12f, 0.84f, belly);
            foreach (int side in new[] { -1, 1 })
            {
                // 위아래로 엇갈린 뾰족한 이빨
                for (int i = 0; i < 6; i++)
                {
                    float z = 0.64f + i * 0.12f, x = side * (0.165f - i * 0.009f);
                    add(PrimitiveType.Cube, "Gloss", x, i % 2 == 0 ? -0.115f : -0.155f, z, 0.03f, 0.065f, 0.065f, Color.white, 0f, 45f);
                }
                add(Ball, "Socket", side * 0.17f, 0.21f, 0.47f, 0.23f, 0.23f, 0.24f, skin);
                add(Ball, "Iris", side * 0.22f, 0.23f, 0.56f, 0.13f, 0.12f, 0.09f, new Color(1f, 0.84f, 0.16f));
                add(Ball, "Eye", side * 0.235f, 0.23f, 0.605f, 0.035f, 0.11f, 0.035f, Dark);
                add(Ball, "Nostril", side * 0.08f, 0.09f, 1.31f, 0.09f, 0.08f, 0.1f, deep);
                foreach (var z in new[] { 0.18f, -0.54f })
                {
                    add(Pill, "Thigh", side * 0.34f, -0.24f, z, 0.17f, 0.15f, 0.17f, skin, side * 58f);
                    add(Ball, "Foot", side * 0.45f, -0.43f, z + 0.08f, 0.22f, 0.13f, 0.3f, deep);
                    foreach (int toe in new[] { -1, 0, 1 })
                        add(Ball, "Toe", side * 0.45f + toe * 0.075f, -0.46f, z + 0.25f, 0.055f, 0.06f, 0.1f, deep);
                }
                for (int i = 0; i < 6; i++)
                    add(PrimitiveType.Cube, "Scale", side * 0.12f, 0.12f - Mathf.Abs(i - 2) * 0.018f, 0.14f - i * 0.16f, 0.07f, 0.1f, 0.1f, deep, 0f, 45f);
            }
            // 꼬리: 갈수록 가늘고 낮아진다.
            for (int i = 0; i < 6; i++)
            {
                float z = -0.76f - i * 0.17f, w = 0.42f - i * 0.062f, y = -0.13f - i * 0.028f;
                add(Ball, "Tail", 0f, y, z, w * 0.8f, w, 0.34f, skin);
                add(PrimitiveType.Cube, "Scale", 0f, y + w * 0.5f, z, 0.05f, w * 0.26f, w * 0.26f, deep, 0f, 45f);
            }
        }

        /// <summary>루팡: 바나나를 든 원숭이.</summary>
        static void Lupin(Shape add, Color fur, Color skin)
        {
            var banana = new Color(1f, 0.88f, 0.16f);
            add(Ball, "Body", 0f, -0.19f, -0.04f, 0.48f, 0.44f, 0.4f, fur);
            add(Ball, "Belly", 0f, -0.21f, 0.12f, 0.3f, 0.3f, 0.12f, skin);
            add(Ball, "Head", 0f, 0.17f, 0f, 0.66f, 0.6f, 0.56f, fur);
            add(Ball, "Face", 0f, 0.12f, 0.19f, 0.52f, 0.42f, 0.24f, skin);
            add(Ball, "Muzzle", 0f, 0.03f, 0.28f, 0.32f, 0.2f, 0.16f, skin);
            add(Ball, "Tuft", 0.03f, 0.48f, 0.02f, 0.11f, 0.17f, 0.1f, fur, -26f);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Ear", side * 0.36f, 0.19f, -0.02f, 0.23f, 0.26f, 0.09f, fur);
                add(Ball, "EarIn", side * 0.36f, 0.19f, 0.03f, 0.13f, 0.16f, 0.04f, skin);
                add(Ball, "Cheek", side * 0.2f, 0.06f, 0.29f, 0.09f, 0.06f, 0.05f, Blush);
                add(Ball, "Foot", side * 0.17f, -0.43f, 0.08f, 0.24f, 0.14f, 0.32f, skin);
            }
            Eyes(add, 0.12f, 0.19f, 0.3f, 0.12f);
            add(Ball, "Mouth", 0f, -0.01f, 0.36f, 0.12f, 0.035f, 0.03f, Dark);
            add(Pill, "Arm", -0.27f, -0.21f, 0.04f, 0.11f, 0.14f, 0.11f, fur, -34f);
            add(Pill, "Arm", 0.24f, -0.19f, 0.15f, 0.11f, 0.13f, 0.11f, fur, 62f);
            add(Pill, "Banana", 0.34f, -0.1f, 0.27f, 0.11f, 0.15f, 0.11f, banana, -18f);
            add(Ball, "Stem", 0.39f, 0.05f, 0.27f, 0.05f, 0.08f, 0.05f, new Color(0.45f, 0.34f, 0.12f), -18f);
            add(Pill, "Tail", 0.12f, -0.27f, -0.3f, 0.08f, 0.17f, 0.08f, fur, -62f);
            add(Pill, "Tail", 0.3f, -0.1f, -0.32f, 0.08f, 0.13f, 0.08f, fur, 8f);
        }

        /// <summary>주니어 레이스: 두건을 쓴 작은 꼬마 유령. 바닥에서 살짝 떠 있다.</summary>
        static void Wraith(Shape add)
        {
            var cloth = new Color(0.86f, 0.9f, 0.97f);
            var shade = new Color(0.62f, 0.68f, 0.84f);
            add(Ball, "Hood", 0f, 0.16f, -0.02f, 0.82f, 0.68f, 0.74f, cloth);
            add(Ball, "Peak", 0.04f, 0.45f, -0.14f, 0.27f, 0.22f, 0.3f, cloth, -24f);
            add(Ball, "Face", 0f, 0.13f, 0.22f, 0.54f, 0.44f, 0.34f, new Color(0.19f, 0.2f, 0.32f));
            foreach (int side in new[] { -1, 1 })
                add(Ball, "Eye", side * 0.12f, 0.14f, 0.4f, 0.11f, 0.17f, 0.04f, Color.white);
            add(Ball, "Robe", 0f, -0.2f, -0.02f, 0.56f, 0.46f, 0.5f, cloth);
            // 다리는 보이지 않는다. 옷자락이 바닥까지 퍼져 덮는다.
            add(Ball, "Skirt", 0f, -0.31f, -0.02f, 0.68f, 0.36f, 0.6f, cloth);
            add(Ball, "Hem", 0f, -0.43f, -0.02f, 0.82f, 0.14f, 0.72f, cloth);
            foreach (var x in new[] { -0.17f, 0.02f, 0.19f })
                add(Ball, "Gloss", x, -0.33f, 0.29f - Mathf.Abs(x) * 0.25f, 0.035f, 0.2f, 0.035f, shade, x * 90f);
            foreach (int side in new[] { -1, 1 })
                add(Ball, "Sleeve", side * 0.41f, -0.13f, 0.06f, 0.33f, 0.16f, 0.2f, cloth, side * 26f);
        }

        /// <summary>아이언호그: 분홍 돼지가 투구와 철갑 갑옷을 두른 모습.</summary>
        static void IronHog(Shape add)
        {
            var pink = new Color(1f, 0.73f, 0.77f);
            var deep = new Color(0.96f, 0.5f, 0.6f);
            var steel = new Color(0.56f, 0.62f, 0.72f);
            var dark = new Color(0.33f, 0.37f, 0.47f);
            var light = new Color(0.84f, 0.88f, 0.95f);
            add(Ball, "Body", 0f, -0.04f, -0.06f, 0.78f, 0.7f, 0.94f, pink);
            add(Ball, "Snout", 0f, -0.1f, 0.42f, 0.34f, 0.24f, 0.16f, deep);
            // 몸통 갑옷과 테두리, 못
            add(Ball, "Armor", 0f, 0.03f, -0.15f, 0.88f, 0.72f, 0.72f, steel);
            add(Ball, "Trim", 0f, 0.03f, 0.1f, 0.87f, 0.73f, 0.11f, dark);
            add(Ball, "Trim", 0f, 0.03f, -0.36f, 0.82f, 0.68f, 0.09f, dark);
            foreach (var x in new[] { -0.24f, 0f, 0.24f })
                add(Ball, "Rivet", x, 0.385f - Mathf.Abs(x) * 0.25f, -0.13f, 0.08f, 0.08f, 0.08f, light);
            // 투구
            add(Ball, "Helmet", 0f, 0.3f, 0.18f, 0.54f, 0.3f, 0.46f, steel);
            add(Ball, "Visor", 0f, 0.245f, 0.34f, 0.46f, 0.08f, 0.17f, dark);
            add(Ball, "Crest", 0f, 0.46f, 0.16f, 0.09f, 0.16f, 0.3f, dark);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Nostril", side * 0.07f, -0.1f, 0.5f, 0.06f, 0.09f, 0.03f, Dark);
                add(Ball, "Ear", side * 0.33f, 0.36f, 0.14f, 0.16f, 0.27f, 0.09f, pink, -side * 40f);
                add(Ball, "EarIn", side * 0.33f, 0.355f, 0.18f, 0.08f, 0.16f, 0.04f, deep, -side * 40f);
                add(Ball, "Cheek", side * 0.29f, -0.12f, 0.31f, 0.12f, 0.08f, 0.08f, Blush);
                add(Ball, "Rivet", side * 0.2f, 0.27f, 0.39f, 0.055f, 0.055f, 0.055f, light);
                add(Ball, "Rivet", side * 0.44f, 0.04f, -0.13f, 0.07f, 0.09f, 0.09f, light);
                foreach (var z in new[] { 0.2f, -0.3f })
                {
                    add(Tube, "Leg", side * 0.23f, -0.36f, z, 0.17f, 0.13f, 0.17f, pink);
                    add(Tube, "Greave", side * 0.23f, -0.41f, z, 0.2f, 0.07f, 0.2f, steel);
                }
            }
            Eyes(add, 0.16f, 0.09f, 0.37f, 0.18f, true);
            Gloss(add, new Vector3(0f, 0.03f, -0.15f), new Vector3(0.88f, 0.72f, 0.72f), new Vector3(-0.55f, 0.75f, 0.35f), 0.18f, steel);
            add(Ball, "Tail", 0f, 0.05f, -0.54f, 0.08f, 0.08f, 0.08f, deep);
            add(Ball, "Tail", 0.05f, 0.11f, -0.57f, 0.07f, 0.07f, 0.07f, deep);
            add(Ball, "Tail", 0f, 0.16f, -0.56f, 0.06f, 0.06f, 0.06f, deep);
        }

        /// <summary>드레이크: 두 다리로 선 작은 공룡. 코에 뿔, 등에 마름모 골판.</summary>
        static void Drake(Shape add, Color skin, Color plate)
        {
            var belly = Color.Lerp(skin, Cream, 0.68f);
            var deep = Color.Lerp(skin, Dark, 0.35f);
            add(Ball, "Body", 0f, -0.08f, -0.12f, 0.5f, 0.52f, 0.66f, skin, 0f, -22f);
            add(Ball, "Belly", 0f, -0.13f, 0.02f, 0.38f, 0.42f, 0.44f, belly, 0f, -22f);
            add(Ball, "Neck", 0f, 0.1f, 0.14f, 0.32f, 0.38f, 0.32f, skin);
            add(Ball, "Head", 0f, 0.27f, 0.27f, 0.46f, 0.4f, 0.46f, skin);
            add(Ball, "Snout", 0f, 0.2f, 0.53f, 0.34f, 0.23f, 0.34f, skin);
            add(Ball, "Mouth", 0f, 0.11f, 0.47f, 0.31f, 0.07f, 0.34f, new Color(0.4f, 0.07f, 0.1f));
            add(Ball, "Jaw", 0f, 0.05f, 0.43f, 0.29f, 0.11f, 0.32f, belly);
            add(Ball, "Horn", 0f, 0.36f, 0.61f, 0.08f, 0.17f, 0.09f, Cream, 0f, 22f);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "EyeWhite", side * 0.15f, 0.36f, 0.43f, 0.15f, 0.14f, 0.12f, Color.white);
                add(Ball, "Eye", side * 0.165f, 0.355f, 0.49f, 0.05f, 0.09f, 0.035f, Dark);
                add(Pill, "Brow", side * 0.15f, 0.45f, 0.45f, 0.05f, 0.1f, 0.05f, deep, side * 70f);
                add(Ball, "Ear", side * 0.2f, 0.46f, 0.18f, 0.09f, 0.19f, 0.1f, plate, -side * 32f);
                add(Ball, "Nostril", side * 0.07f, 0.26f, 0.68f, 0.05f, 0.04f, 0.04f, deep);
                for (int i = 0; i < 2; i++)
                    add(PrimitiveType.Cube, "Gloss", side * (0.145f - i * 0.02f), 0.125f, 0.5f + i * 0.09f, 0.035f, 0.055f, 0.035f, Color.white);
                add(Pill, "Arm", side * 0.28f, -0.07f, 0.17f, 0.09f, 0.11f, 0.09f, skin, side * 20f, -48f);
                add(Ball, "Claw", side * 0.32f, -0.13f, 0.27f, 0.11f, 0.08f, 0.11f, deep);
                add(Ball, "Haunch", side * 0.23f, -0.2f, -0.2f, 0.27f, 0.36f, 0.34f, skin);
                add(Pill, "Shin", side * 0.26f, -0.35f, -0.14f, 0.14f, 0.11f, 0.14f, skin);
                add(Ball, "Foot", side * 0.26f, -0.445f, -0.06f, 0.23f, 0.11f, 0.33f, deep);
                foreach (int toe in new[] { -1, 0, 1 })
                    add(Ball, "Toe", side * 0.26f + toe * 0.07f, -0.465f, 0.11f, 0.055f, 0.06f, 0.09f, Cream);
            }
            for (int i = 0; i < 5; i++)
            {
                float w = 0.34f - i * 0.055f, z = -0.45f - i * 0.15f, y = -0.19f - i * 0.045f;
                add(Ball, "Tail", 0f, y, z, w * 0.8f, w, 0.3f, skin);
                if (i > 0) add(PrimitiveType.Cube, "Plate", 0f, y + w * 0.55f, z, 0.045f, w * 0.45f, w * 0.45f, plate, 0f, 45f);
            }
            foreach (var p in new[] { new Vector3(0.5f, 0.17f, 0.12f), new Vector3(0.33f, 0.02f, 0.17f), new Vector3(0.24f, -0.17f, 0.22f),
                                      new Vector3(0.18f, -0.38f, 0.19f) })   // (높이 y, 앞뒤 z, 크기)
                add(PrimitiveType.Cube, "Plate", 0f, p.x, p.y, 0.055f, p.z, p.z, plate, 0f, 45f);
        }

        /// <summary>스톤골렘: 바위를 쌓은 거인. 머리와 어깨에 이끼가 끼고 몸에 무늬가 새겨져 있다.</summary>
        static void Golem(Shape add, Color stone, Color deep, Color rune)
        {
            var moss = new Color(0.36f, 0.72f, 0.22f);
            const PrimitiveType Cube = PrimitiveType.Cube;
            add(Cube, "Chest", 0f, 0.14f, 0f, 0.42f, 0.3f, 0.32f, stone);
            add(Cube, "Crack", -0.02f, 0.18f, 0.163f, 0.035f, 0.17f, 0.012f, deep, 24f);
            add(Cube, "Crack", 0.03f, 0.08f, 0.163f, 0.035f, 0.12f, 0.012f, deep, -32f);
            add(Ball, "Core", 0f, -0.07f, 0f, 0.2f, 0.18f, 0.2f, deep);
            add(Cube, "Hip", 0f, -0.19f, 0f, 0.3f, 0.13f, 0.24f, stone);
            add(Cube, "Head", 0f, 0.35f, 0.1f, 0.24f, 0.17f, 0.22f, stone);
            add(Cube, "Face", 0f, 0.345f, 0.213f, 0.19f, 0.07f, 0.012f, deep);
            add(Ball, "Moss", 0f, 0.45f, 0.09f, 0.27f, 0.08f, 0.25f, moss);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Eye", side * 0.05f, 0.345f, 0.224f, 0.038f, 0.038f, 0.02f, new Color(1f, 0.85f, 0.2f));
                add(Cube, "Shoulder", side * 0.34f, 0.27f, 0f, 0.24f, 0.24f, 0.3f, stone, -side * 10f);
                add(Ball, "Moss", side * 0.34f, 0.395f, 0f, 0.24f, 0.09f, 0.28f, moss, -side * 10f);
                add(Ball, "Joint", side * 0.38f, 0.08f, 0f, 0.11f, 0.11f, 0.11f, deep);
                add(Cube, "Forearm", side * 0.43f, -0.13f, 0.02f, 0.19f, 0.34f, 0.24f, stone, side * 8f);
                add(Cube, "Fist", side * 0.45f, -0.32f, 0.04f, 0.16f, 0.08f, 0.2f, deep, side * 8f);
                add(Cube, "Thigh", side * 0.13f, -0.29f, 0f, 0.14f, 0.13f, 0.18f, deep, side * 8f);
                add(Cube, "Foot", side * 0.16f, -0.42f, 0.02f, 0.21f, 0.16f, 0.27f, stone);
                // 새겨진 네모 무늬
                add(Cube, "Rune", side * 0.34f, 0.26f, 0.155f, 0.13f, 0.13f, 0.01f, rune, -side * 10f);
                add(Cube, "RuneIn", side * 0.34f, 0.26f, 0.162f, 0.08f, 0.08f, 0.01f, stone, -side * 10f);
                add(Cube, "RuneDot", side * 0.34f, 0.26f, 0.169f, 0.035f, 0.035f, 0.01f, rune, -side * 10f);
                add(Cube, "Rune", side * 0.425f, -0.13f, 0.145f, 0.1f, 0.2f, 0.01f, rune, side * 8f);
                add(Cube, "RuneIn", side * 0.425f, -0.13f, 0.152f, 0.055f, 0.15f, 0.01f, stone, side * 8f);
                add(Cube, "RuneDot", side * 0.425f, -0.13f, 0.159f, 0.022f, 0.09f, 0.01f, rune, side * 8f);
            }
        }

        /// <summary>멜러디: 빗자루를 타고 나는 마녀. 챙 넓은 고깔모자에 초승달이 달렸다.</summary>
        static void Melody(Shape add)
        {
            var robe = new Color(0.27f, 0.24f, 0.42f);
            var shade = new Color(0.17f, 0.15f, 0.29f);
            var skin = new Color(0.86f, 0.84f, 0.66f);
            var hair = new Color(0.82f, 0.83f, 0.88f);
            var wood = new Color(0.56f, 0.34f, 0.18f);
            var straw = new Color(0.93f, 0.74f, 0.36f);
            var orange = new Color(1f, 0.52f, 0.16f);
            add(Pill, "Broom", 0f, -0.2f, 0.06f, 0.06f, 0.52f, 0.06f, wood, 0f, 90f);
            add(Ball, "Bind", 0f, -0.2f, -0.45f, 0.13f, 0.13f, 0.09f, orange);
            add(Ball, "Straw", 0f, -0.2f, -0.65f, 0.25f, 0.22f, 0.42f, straw);
            add(Ball, "Straw", 0f, -0.15f, -0.67f, 0.14f, 0.1f, 0.44f, straw, 0f, 12f);
            add(Ball, "Straw", 0f, -0.26f, -0.67f, 0.14f, 0.1f, 0.44f, straw, 0f, -12f);
            add(Ball, "Robe", 0f, -0.1f, -0.06f, 0.36f, 0.42f, 0.4f, robe, 0f, 18f);
            add(Ball, "Skirt", 0f, -0.27f, -0.16f, 0.34f, 0.2f, 0.46f, shade, 0f, -16f);
            add(Ball, "Head", 0f, 0.13f, 0.09f, 0.3f, 0.28f, 0.28f, skin);
            add(Ball, "Nose", 0f, 0.1f, 0.25f, 0.08f, 0.07f, 0.13f, skin, 0f, 24f);
            add(Ball, "Mouth", 0f, 0.04f, 0.217f, 0.1f, 0.03f, 0.03f, Dark);
            add(Ball, "Hair", 0f, 0.13f, -0.08f, 0.3f, 0.22f, 0.3f, hair);
            add(Ball, "Hair", 0f, 0.08f, -0.25f, 0.2f, 0.12f, 0.32f, hair, 0f, -14f);
            add(Tube, "Brim", 0f, 0.25f, 0.05f, 0.56f, 0.014f, 0.56f, shade, 0f, -8f);
            add(Tube, "Band", 0f, 0.285f, 0.042f, 0.3f, 0.025f, 0.3f, orange, 0f, -8f);
            add(Ball, "Hat", 0f, 0.35f, 0.02f, 0.27f, 0.2f, 0.27f, robe);
            add(Ball, "Hat", 0f, 0.44f, -0.06f, 0.16f, 0.15f, 0.19f, robe, 0f, -30f);
            add(Ball, "Hat", 0f, 0.48f, -0.17f, 0.09f, 0.09f, 0.17f, robe);
            var moon = new Color(1f, 0.86f, 0.24f);
            add(Ball, "Moon", 0f, 0.47f, -0.27f, 0.07f, 0.09f, 0.08f, moon);
            add(Ball, "Moon", 0f, 0.54f, -0.3f, 0.055f, 0.08f, 0.055f, moon, 0f, -20f);
            add(Ball, "Moon", 0f, 0.445f, -0.33f, 0.055f, 0.055f, 0.08f, moon);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Eye", side * 0.07f, 0.16f, 0.22f, 0.045f, 0.055f, 0.025f, Dark);
                add(Pill, "Arm", side * 0.15f, -0.08f, 0.1f, 0.09f, 0.14f, 0.09f, robe, side * 12f, -60f);
                add(Ball, "Hand", side * 0.08f, -0.17f, 0.23f, 0.09f, 0.08f, 0.09f, skin);
                add(Ball, "Shoe", side * 0.13f, -0.38f, 0.02f, 0.1f, 0.09f, 0.18f, Dark);
                add(Pill, "Leg", side * 0.12f, -0.3f, -0.02f, 0.07f, 0.09f, 0.07f, shade, 0f, -30f);
            }
        }

        /// <summary>머쉬맘: 노란 점무늬의 큰 갓을 쓴 거대 버섯.</summary>
        static void Mushmom(Shape add)
        {
            var cap = new Color(1f, 0.52f, 0.1f);
            var spot = new Color(1f, 0.85f, 0.2f);
            var stem = new Color(1f, 0.94f, 0.8f);
            add(Ball, "Stem", 0f, -0.2f, 0f, 0.76f, 0.6f, 0.68f, stem);   // 발 없이 몸통이 바닥에 닿는다
            add(Ball, "Base", 0f, -0.38f, 0f, 0.66f, 0.24f, 0.6f, stem);
            add(Ball, "Gill", 0f, 0.05f, -0.02f, 0.98f, 0.14f, 0.9f, new Color(0.9f, 0.72f, 0.5f));
            add(Ball, "Cap", 0f, 0.18f, -0.03f, 1.18f, 0.38f, 1.06f, cap);
            add(Ball, "CapTop", 0f, 0.31f, -0.04f, 0.8f, 0.36f, 0.74f, cap);
            add(Ball, "Spot", -0.36f, 0.27f, 0.34f, 0.2f, 0.11f, 0.13f, spot, 24f);
            add(Ball, "Spot", 0.3f, 0.31f, 0.34f, 0.24f, 0.13f, 0.14f, spot, -20f);
            add(Ball, "Spot", -0.02f, 0.47f, 0.08f, 0.22f, 0.07f, 0.18f, spot);
            add(Ball, "Spot", 0.48f, 0.21f, 0.08f, 0.1f, 0.12f, 0.2f, spot, -30f);
            add(Ball, "Spot", -0.5f, 0.2f, 0.05f, 0.09f, 0.11f, 0.18f, spot, 30f);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Cheek", side * 0.25f, -0.21f, 0.3f, 0.12f, 0.07f, 0.06f, Blush);
                add(Ball, "Mouth", side * 0.033f, -0.23f, 0.337f, 0.075f, 0.035f, 0.025f, Dark, side * 26f);
            }
            Eyes(add, 0.13f, -0.11f, 0.33f, 0.11f);
            Gloss(add, new Vector3(0f, 0.31f, -0.04f), new Vector3(0.8f, 0.36f, 0.74f), new Vector3(-0.15f, 0.8f, 0.55f), 0.17f, cap, 12f);
        }

        /// <summary>와일드카고: 흰 뿔과 송곳니를 가진 보라색 네발 짐승.</summary>
        static void WildCargo(Shape add)
        {
            var skin = new Color(0.66f, 0.38f, 0.82f);
            var deep = new Color(0.45f, 0.23f, 0.6f);
            var belly = new Color(0.95f, 0.87f, 0.6f);
            add(Ball, "Body", 0f, -0.1f, -0.12f, 0.46f, 0.44f, 0.64f, skin);
            add(Ball, "Neck", 0f, 0.05f, 0.18f, 0.38f, 0.42f, 0.36f, skin);
            add(Ball, "Head", 0f, 0.17f, 0.36f, 0.5f, 0.46f, 0.48f, skin);
            add(Ball, "Snout", 0f, 0.05f, 0.58f, 0.38f, 0.26f, 0.32f, skin);
            add(Ball, "Jaw", 0f, -0.08f, 0.49f, 0.36f, 0.18f, 0.38f, belly);
            add(Ball, "Mouth", 0f, -0.015f, 0.59f, 0.3f, 0.045f, 0.27f, new Color(0.4f, 0.07f, 0.14f));
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "EyeWhite", side * 0.17f, 0.24f, 0.55f, 0.17f, 0.19f, 0.11f, Color.white);
                add(Ball, "Eye", side * 0.185f, 0.235f, 0.605f, 0.045f, 0.12f, 0.035f, Dark);
                add(Pill, "Brow", side * 0.17f, 0.36f, 0.55f, 0.06f, 0.11f, 0.06f, deep, side * 66f);
                add(Ball, "Horn", side * 0.16f, 0.45f, 0.28f, 0.09f, 0.24f, 0.1f, Cream, -side * 24f, -26f);
                add(Ball, "HornTip", side * 0.215f, 0.56f, 0.22f, 0.05f, 0.11f, 0.055f, Cream, -side * 30f, -34f);
                add(Ball, "Fang", side * 0.1f, -0.055f, 0.7f, 0.04f, 0.13f, 0.05f, Color.white);
                add(Ball, "Nostril", side * 0.07f, 0.12f, 0.73f, 0.045f, 0.04f, 0.035f, deep);
                foreach (var z in new[] { 0.13f, -0.34f })
                {
                    add(Ball, "Haunch", side * 0.21f, -0.19f, z, 0.21f, 0.3f, 0.23f, skin);
                    add(Pill, "Leg", side * 0.23f, -0.33f, z + 0.02f, 0.13f, 0.12f, 0.13f, skin);
                    add(Ball, "Paw", side * 0.23f, -0.45f, z + 0.08f, 0.19f, 0.1f, 0.25f, deep);
                    foreach (int toe in new[] { -1, 1 })
                        add(Ball, "Toe", side * 0.23f + toe * 0.05f, -0.47f, z + 0.2f, 0.045f, 0.05f, 0.08f, Cream);
                }
            }
            for (int i = 0; i < 6; i++)
            {
                float w = 0.27f - i * 0.035f, z = -0.46f - i * 0.13f, y = -0.11f - i * 0.028f + (i == 5 ? 0.04f : 0f);
                add(Ball, "Tail", 0f, y, z, w, w, 0.24f, skin);
            }
            for (int i = 0; i < 4; i++)
                add(PrimitiveType.Cube, "Plate", 0f, 0.12f - i * 0.012f, 0.06f - i * 0.13f, 0.045f, 0.09f, 0.09f, deep, 0f, 45f);
            Gloss(add, new Vector3(0f, 0.17f, 0.36f), new Vector3(0.5f, 0.46f, 0.48f), new Vector3(-0.8f, 0.55f, 0.2f), 0.1f, skin);
        }

        /// <summary>타우로 형제: 갑옷과 긴 옷을 걸치고 장대 무기를 든 소머리 전사. spear 면 창, 아니면 초승달 날.</summary>
        static void Taur(Shape add, Color cloth, bool spear)
        {
            var fur = new Color(0.86f, 0.66f, 0.42f);
            var deep = new Color(0.55f, 0.37f, 0.22f);
            var gold = new Color(1f, 0.8f, 0.24f);
            var armor = Color.Lerp(cloth, Color.white, 0.08f);
            add(Ball, "Body", 0f, 0.05f, -0.03f, 0.46f, 0.44f, 0.38f, fur);
            add(Ball, "Waist", 0f, -0.12f, -0.02f, 0.36f, 0.22f, 0.3f, cloth);
            add(Ball, "Belt", 0f, -0.08f, -0.02f, 0.39f, 0.07f, 0.33f, gold);
            add(Ball, "Cloth", 0f, -0.23f, 0.12f, 0.2f, 0.34f, 0.07f, cloth);
            add(Ball, "Cloth", 0f, -0.23f, -0.16f, 0.3f, 0.36f, 0.09f, cloth);
            add(Ball, "Hem", 0f, -0.37f, 0.14f, 0.13f, 0.05f, 0.05f, gold);
            add(Pill, "Strap", 0f, 0.05f, 0.165f, 0.055f, 0.16f, 0.04f, deep, 44f);
            add(Ball, "Buckle", 0f, 0.07f, 0.185f, 0.09f, 0.09f, 0.04f, gold);
            add(Ball, "Head", 0f, 0.3f, 0.13f, 0.3f, 0.27f, 0.3f, fur);
            add(Ball, "Muzzle", 0f, 0.24f, 0.28f, 0.2f, 0.15f, 0.16f, deep);
            add(Ball, "Mane", 0f, 0.33f, -0.03f, 0.3f, 0.3f, 0.26f, deep);
            add(Tube, "Ring", 0f, 0.19f, 0.34f, 0.1f, 0.01f, 0.1f, gold, 0f, 90f);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Eye", side * 0.08f, 0.33f, 0.268f, 0.045f, 0.045f, 0.025f, Dark);
                add(Pill, "Brow", side * 0.08f, 0.37f, 0.265f, 0.035f, 0.06f, 0.035f, deep, side * 68f);
                add(Ball, "Nostril", side * 0.045f, 0.25f, 0.362f, 0.035f, 0.04f, 0.025f, Dark);
                add(Pill, "Horn", side * 0.2f, 0.41f, 0.08f, 0.06f, 0.09f, 0.06f, Cream, -side * 62f);
                add(Ball, "HornTip", side * 0.275f, 0.48f, 0.08f, 0.05f, 0.1f, 0.05f, Cream, -side * 18f);
                add(Ball, "Pauldron", side * 0.28f, 0.19f, -0.02f, 0.27f, 0.2f, 0.3f, armor, -side * 18f);
                add(Ball, "Trim", side * 0.3f, 0.13f, -0.02f, 0.27f, 0.06f, 0.31f, gold, -side * 18f);
                add(Pill, "Arm", side * 0.3f, 0.02f, 0.05f, 0.13f, 0.13f, 0.13f, fur, side * 12f, -34f);
                add(Ball, "Bracer", side * 0.29f, -0.06f, 0.14f, 0.15f, 0.12f, 0.16f, armor);
                add(Ball, "Hand", side * 0.28f, -0.09f, 0.22f, 0.12f, 0.11f, 0.12f, deep);
                add(Ball, "Haunch", side * 0.14f, -0.22f, -0.03f, 0.21f, 0.27f, 0.23f, fur);
                add(Pill, "Shin", side * 0.15f, -0.37f, 0f, 0.11f, 0.09f, 0.11f, fur);
                add(Ball, "Hoof", side * 0.15f, -0.455f, 0.03f, 0.16f, 0.09f, 0.2f, Dark);
            }
            // 무기는 카메라 쪽 손에 들고 앞으로 겨눈다.
            add(Pill, "Shaft", -0.29f, -0.09f, 0.2f, 0.04f, 0.5f, 0.04f, gold, 0f, 90f);
            if (spear)
            {
                var blade = new Color(0.3f, 0.95f, 0.9f);
                add(Ball, "Guard", -0.29f, -0.09f, 0.68f, 0.09f, 0.17f, 0.06f, gold);
                add(Ball, "Blade", -0.29f, -0.09f, 0.86f, 0.05f, 0.13f, 0.38f, blade);
                add(Ball, "BladeTip", -0.29f, -0.09f, 1.04f, 0.035f, 0.065f, 0.14f, Color.white);
                return;
            }
            var moon = new Color(1f, 0.9f, 0.25f);
            add(Ball, "Guard", -0.29f, -0.09f, 0.68f, 0.09f, 0.09f, 0.09f, gold);
            for (int i = 0; i < 25; i++)
            {
                float a = Mathf.Lerp(-115f, 115f, i / 24f) * Mathf.Deg2Rad;
                float w = 0.035f + 0.11f * Mathf.Cos(a * 0.75f) * Mathf.Cos(a * 0.75f);
                add(Ball, "Blade", -0.29f, -0.09f + Mathf.Sin(a) * 0.19f, 0.71f + Mathf.Cos(a) * 0.17f, 0.04f, w, w, moon);
            }
        }

        /// <summary>주니어 발록: 큰 날개와 굽은 뿔을 가진 암갈색 악마.</summary>
        static void Balrog(Shape add)
        {
            var skin = new Color(0.5f, 0.32f, 0.27f);
            var deep = new Color(0.3f, 0.18f, 0.17f);
            var wing = new Color(0.42f, 0.2f, 0.22f);
            var chest = new Color(0.68f, 0.48f, 0.38f);
            add(Ball, "Body", 0f, 0.01f, -0.04f, 0.46f, 0.46f, 0.36f, skin);
            add(Ball, "Waist", 0f, -0.16f, -0.03f, 0.3f, 0.22f, 0.26f, deep);
            add(Ball, "Head", 0f, 0.21f, 0.13f, 0.32f, 0.28f, 0.28f, skin);
            add(Ball, "Jaw", 0f, 0.13f, 0.22f, 0.27f, 0.13f, 0.18f, chest);
            add(Ball, "Mouth", 0f, 0.155f, 0.29f, 0.21f, 0.065f, 0.07f, Dark);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Pec", side * 0.11f, 0.02f, 0.11f, 0.21f, 0.17f, 0.09f, chest);
                add(Ball, "EyeWhite", side * 0.075f, 0.245f, 0.255f, 0.07f, 0.05f, 0.04f, new Color(1f, 0.9f, 0.3f));
                add(Ball, "Eye", side * 0.075f, 0.243f, 0.278f, 0.028f, 0.038f, 0.02f, new Color(0.8f, 0.06f, 0.08f));
                add(Pill, "Brow", side * 0.08f, 0.29f, 0.255f, 0.045f, 0.07f, 0.045f, deep, side * 66f);
                add(Ball, "Fang", side * 0.065f, 0.165f, 0.32f, 0.03f, 0.07f, 0.03f, Color.white);
                add(Ball, "Fang", side * 0.02f, 0.135f, 0.32f, 0.026f, 0.04f, 0.026f, Color.white);
                add(Pill, "Horn", side * 0.2f, 0.34f, 0.1f, 0.065f, 0.1f, 0.065f, deep, -side * 70f);
                add(Ball, "HornTip", side * 0.29f, 0.41f, 0.1f, 0.055f, 0.13f, 0.055f, Dark, -side * 12f);
                // 날개: 위로 솟은 뼈대와 그 아래의 막
                add(Pill, "WingBone", side * 0.33f, 0.3f, -0.16f, 0.07f, 0.23f, 0.07f, deep, -side * 40f);
                add(Ball, "WingClaw", side * 0.49f, 0.53f, -0.16f, 0.05f, 0.11f, 0.05f, Cream, -side * 10f);
                add(Ball, "Wing", side * 0.48f, 0.23f, -0.19f, 0.24f, 0.62f, 0.05f, wing, -side * 8f);
                add(Ball, "Wing", side * 0.38f, 0.21f, -0.2f, 0.34f, 0.34f, 0.04f, wing, -side * 30f);
                add(Ball, "Wing", side * 0.57f, 0.04f, -0.19f, 0.13f, 0.4f, 0.04f, wing, side * 6f);
                add(Ball, "Shoulder", side * 0.27f, 0.09f, 0f, 0.24f, 0.22f, 0.24f, skin);
                add(Pill, "Arm", side * 0.35f, -0.07f, 0.04f, 0.13f, 0.14f, 0.13f, skin, side * 22f, -16f);
                add(Ball, "Fist", side * 0.4f, -0.2f, 0.11f, 0.18f, 0.16f, 0.18f, skin);
                add(Ball, "Haunch", side * 0.16f, -0.25f, -0.03f, 0.22f, 0.24f, 0.23f, deep);
                add(Pill, "Shin", side * 0.18f, -0.38f, 0.01f, 0.11f, 0.09f, 0.11f, deep);
                add(Ball, "Hoof", side * 0.18f, -0.455f, 0.05f, 0.18f, 0.09f, 0.23f, Dark);
                for (int i = -1; i <= 1; i++)
                    add(Ball, "Claw", side * 0.4f + i * 0.055f, -0.27f, 0.17f, 0.035f, 0.07f, 0.035f, Cream);
            }
        }

        /// <summary>좀비루팡의 머리 위에 뜬 노란 고리.</summary>
        static void Halo(Shape add)
        {
            var gold = new Color(1f, 0.88f, 0.25f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                add(Ball, "Gloss", Mathf.Cos(a) * 0.26f, 0.62f + Mathf.Sin(a) * 0.035f, Mathf.Sin(a) * 0.2f, 0.12f, 0.055f, 0.08f, gold);
            }
        }

        /// <summary>어른 레이스에게만 있는 긴 옷자락, 뒤로 늘어진 두건 끝, 갈퀴 손.</summary>
        static void Tatters(Shape add)
        {
            var cloth = new Color(0.86f, 0.9f, 0.97f);
            var shade = new Color(0.62f, 0.68f, 0.84f);
            add(Ball, "Trail", 0f, 0.32f, -0.45f, 0.3f, 0.26f, 0.5f, cloth, 0f, 26f);
            add(Ball, "TrailTip", 0f, 0.14f, -0.72f, 0.16f, 0.14f, 0.34f, shade, 0f, 34f);
            add(Ball, "Cape", 0f, -0.2f, -0.2f, 0.78f, 0.42f, 0.42f, shade);
            foreach (int side in new[] { -1, 1 })
            {
                add(Ball, "Cuff", side * 0.6f, -0.2f, 0.08f, 0.2f, 0.19f, 0.19f, shade);
                foreach (int finger in new[] { -1, 0, 1 })
                    add(Ball, "Finger", side * (0.7f + 0.01f * finger), -0.22f + finger * 0.065f, 0.1f, 0.16f, 0.045f, 0.05f, cloth, side * finger * 18f);
            }
        }

        static Material Mat(Color color, bool outline)
        {
            var key = (color, outline);
            if (Materials.TryGetValue(key, out var m) && m != null) return m;
            m = HumanoidModel.CartoonMaterial(Shader.Find("Fantasy/ToonLit"));
            m.SetColor("_BaseColor", color);
            m.SetColor("_ShadeColor", new Color(0.87f, 0.76f, 0.84f));
            m.SetFloat("_OutlineWidth", outline ? 0.024f : 0f);
            return Materials[key] = m;
        }
    }
}

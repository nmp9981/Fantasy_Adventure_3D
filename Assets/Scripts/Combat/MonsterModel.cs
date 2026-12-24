using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>
    /// 에버플래닛풍의 몬스터 모습: 밝은 색, 크게 반짝이는 눈, 광택, 통통 튀는 숨쉬기. 종류마다 도형을 조립해 만든다. 모양은 키 1(-0.5~0.5) 안에 만들고 몸통 크기로 늘린다.
    /// 옆에서 볼 때도 얼굴이 보이도록 카메라 쪽으로 반쯤 돌린다.
    /// </summary>
    public class MonsterModel : MonoBehaviour
    {
        static readonly Dictionary<(Color, bool), Material> Materials = new Dictionary<(Color, bool), Material>();
        static readonly Color Dark = new Color(0.14f, 0.08f, 0.1f);
        static readonly Color Cream = new Color(1f, 0.93f, 0.76f);
        static readonly Color Blush = new Color(1f, 0.55f, 0.66f);
        static readonly Color Leaf = new Color(0.55f, 0.9f, 0.3f);
        Transform _look;
        float _phase;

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
            body.AddComponent<MonsterModel>()._look = look;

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
                bool outline = name != "Eye" && name != "Iris" && name != "Glint" && name != "Cheek" && name != "Gloss";
                go.GetComponent<MeshRenderer>().sharedMaterial = Mat(c, outline);
            }

            switch (kind)
            {
                case "snail": Snail(Add, new Color(0.2f, 0.78f, 0.68f)); break;
                case "blue_snail": Snail(Add, new Color(0.32f, 0.6f, 1f)); break;
                case "red_snail": Snail(Add, new Color(1f, 0.38f, 0.36f)); break;
                case "spore": Spore(Add); break;
                case "stump": Stump(Add); break;
                case "slime": Slime(Add); break;
                case "pig": Pig(Add); break;
                case "orange_mushroom": OrangeMushroom(Add); break;
                default: Slime(Add); break;
            }
        }

        const PrimitiveType Ball = PrimitiveType.Sphere, Pill = PrimitiveType.Capsule, Tube = PrimitiveType.Cylinder;

        /// <summary>세로로 긴 큰 눈 한 쌍: 눈동자 아래의 색 띠와 크고 작은 두 개의 반짝임.</summary>
        static void Eyes(Shape add, float x, float y, float z, float size, Color iris, bool white = false)
        {
            foreach (int side in new[] { -1, 1 })
            {
                if (white) add(Ball, "EyeWhite", side * x, y, z, size, size * 1.12f, size * 0.8f, Color.white);
                float pz = white ? z + size * 0.34f : z;
                float p = white ? size * 0.68f : size;
                float px = side * x;
                add(Ball, "Eye", px, y, pz, p, p * 1.3f, p * 0.45f, Dark);
                add(Ball, "Iris", px, y - p * 0.3f, pz + p * 0.11f, p * 0.7f, p * 0.52f, p * 0.32f, iris);
                add(Ball, "Glint", px + p * 0.17f, y + p * 0.28f, pz + p * 0.23f, p * 0.42f, p * 0.48f, p * 0.14f, Color.white);
                add(Ball, "Glint", px - p * 0.2f, y - p * 0.27f, pz + p * 0.26f, p * 0.18f, p * 0.18f, p * 0.08f, Color.white);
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
            Eyes(add, 0.15f, 0.28f, 0.4f, 0.23f, shell, true);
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
            Eyes(add, 0.14f, -0.13f, 0.29f, 0.13f, cap);
            add(Ball, "Mouth", 0f, -0.26f, 0.29f, 0.06f, 0.04f, 0.03f, Dark);
            Gloss(add, new Vector3(0f, 0.24f, -0.04f), new Vector3(0.64f, 0.26f, 0.6f), new Vector3(-0.5f, 0.6f, 0.55f), 0.18f, cap);
        }

        /// <summary>그루터기: 나이테가 보이는 밑동, 뿌리 발, 옹이 입과 호박색 눈.</summary>
        static void Stump(Shape add)
        {
            var bark = new Color(0.64f, 0.42f, 0.24f);
            var deep = new Color(0.42f, 0.26f, 0.15f);
            var wood = new Color(1f, 0.82f, 0.52f);
            var moss = new Color(0.46f, 0.72f, 0.24f);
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
            Eyes(add, 0.14f, 0.03f, 0.32f, 0.12f, new Color(1f, 0.76f, 0.2f));
            add(Ball, "Knot", 0f, -0.18f, 0.3f, 0.13f, 0.09f, 0.06f, deep);
            add(Pill, "Twig", 0.17f, 0.38f, -0.06f, 0.05f, 0.08f, 0.05f, deep, -24f);
            add(Ball, "Leaf", 0.26f, 0.45f, -0.06f, 0.2f, 0.09f, 0.12f, Leaf, 18f);
            add(Ball, "Leaf", 0.13f, 0.47f, -0.06f, 0.17f, 0.08f, 0.11f, Leaf, -34f);
        }

        /// <summary>슬라임: 머리 끝에 줄로 방울이 달린 물방울 모양.</summary>
        static void Slime(Shape add)
        {
            var jelly = new Color(0.54f, 0.95f, 0.36f);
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
            Eyes(add, 0.2f, -0.09f, 0.42f, 0.17f, jelly);
            foreach (int side in new[] { -1, 1 })
                add(Ball, "Cheek", side * 0.33f, -0.23f, 0.33f, 0.12f, 0.07f, 0.05f, Blush);
            add(Ball, "Mouth", 0f, -0.25f, 0.45f, 0.18f, 0.1f, 0.05f, new Color(0.18f, 0.38f, 0.14f));
        }

        /// <summary>돼지: 둥근 몸에 납작코, 뾰족한 귀, 말린 꼬리.</summary>
        static void Pig(Shape add)
        {
            var pink = new Color(1f, 0.73f, 0.77f);
            var deep = new Color(0.96f, 0.5f, 0.6f);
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
            Eyes(add, 0.17f, 0.12f, 0.36f, 0.15f, deep);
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
            add(Ball, "Gill", 0f, 0.1f, 0f, 0.92f, 0.16f, 0.86f, new Color(0.94f, 0.76f, 0.5f));
            add(Ball, "Cap", 0f, 0.23f, -0.03f, 1.06f, 0.42f, 0.98f, cap);
            add(Ball, "Knob", 0.04f, 0.43f, -0.03f, 0.22f, 0.16f, 0.2f, cap);
            foreach (var spot in new[] { new Vector3(-0.27f, 0.3f, 0.36f), new Vector3(0.3f, 0.27f, 0.34f) })
            {
                add(Ball, "Star", spot.x, spot.y, spot.z, 0.17f, 0.05f, 0.08f, star, 0f);
                add(Ball, "Star", spot.x, spot.y, spot.z, 0.05f, 0.15f, 0.08f, star, 0f);
            }
            Eyes(add, 0.14f, -0.09f, 0.27f, 0.15f, cap);
            Gloss(add, new Vector3(0f, 0.23f, -0.03f), new Vector3(1.06f, 0.42f, 0.98f), new Vector3(-0.12f, 0.75f, 0.6f), 0.2f, cap, 12f);
            foreach (int side in new[] { -1, 1 })
            {
                add(Pill, "Brow", side * 0.14f, 0.045f, 0.29f, 0.03f, 0.055f, 0.03f, Dark, side * 68f);
                add(Ball, "Cheek", side * 0.25f, -0.21f, 0.22f, 0.12f, 0.08f, 0.05f, Blush);
                add(Ball, "Hand", side * 0.35f, -0.2f, 0.05f, 0.14f, 0.24f, 0.16f, Cream, side * 36f);
                add(Ball, "Foot", side * 0.19f, -0.43f, 0.1f, 0.28f, 0.14f, 0.36f, new Color(0.62f, 0.4f, 0.24f));
            }
            add(Ball, "Mouth", 0f, -0.22f, 0.29f, 0.1f, 0.06f, 0.03f, new Color(0.6f, 0.16f, 0.22f));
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

        void Start() => _phase = Random.value * Mathf.PI * 2f;

        void LateUpdate()
        {
            if (_look == null) return;
            _look.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 180f, 0f), 0.55f);
            // 말랑하게 숨 쉬듯 늘었다 줄었다 한다. 발(-0.5)은 바닥에 붙어 있다.
            float k = Mathf.Sin(Time.time * 4.5f + _phase);
            float tall = 1f + 0.045f * k, wide = 1f - 0.028f * k;
            _look.localScale = new Vector3(wide, tall, wide);
            _look.localPosition = new Vector3(0f, 0.5f * (tall - 1f), 0f);
        }
    }
}

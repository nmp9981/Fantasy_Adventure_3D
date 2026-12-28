using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>
    /// 무기 14종의 모양을 도형과 납작한 다각형 메시로 만든다.
    /// 손잡이가 원점이고 날 끝이 +Z, 납작한 면이 X 축을 향한다. 활은 날개가 ±Z, 시위가 +Y 쪽이다.
    /// 석궁은 겨눌 때 앞을 보도록 몸통이 -Y, 날개가 ±X 쪽이다.
    /// </summary>
    public static class WeaponModel
    {
        static readonly Color Outline = new Color(0.1f, 0.08f, 0.1f);

        /// <summary>만들 수 있는 무기 종류: 두손검(sword), 한손검, 한손도끼, 한손둔기, 두손도끼, 두손둔기, 창, 폴암, 활, 석궁, 아대, 단검, 완드, 스태프.</summary>
        public static readonly IReadOnlyList<string> Kinds = new[]
            { "sword", "sword1h", "axe1h", "mace1h", "axe2h", "mace2h", "spear", "polearm", "bow", "crossbow", "claw", "dagger", "wand", "staff" };

        /// <summary>kind 에 해당하는 무기를 parent 아래에 만든다. 모르는 종류면 null. 색이 정해진 무기는 item 의 모양을 따른다.</summary>
        public static Transform Build(string kind, Transform parent, Material mat, ItemData item = null)
        {
            if (System.Array.IndexOf((string[])Kinds, kind) < 0) return null;
            var root = new GameObject("Weapon_" + kind).transform;
            root.SetParent(parent, false);
            if ((kind == "sword" || kind == "sword1h") && !string.IsNullOrEmpty(item?.color))
            {
                NamedSword(root, mat, kind == "sword", item.look, Hex(item.color), Hex(item.trim));
                return root;
            }
            if ((kind == "dagger" || kind == "claw") && !string.IsNullOrEmpty(item?.color))
            {
                if (kind == "dagger") NamedDagger(root, mat, item.look, Hex(item.color), Hex(item.trim));
                else NamedClaw(root, mat, item.look, Hex(item.color), Hex(item.trim));
                return root;
            }
            if ((kind.StartsWith("axe") || kind.StartsWith("mace") || kind == "spear" || kind == "polearm") && !string.IsNullOrEmpty(item?.color))
            {
                NamedHaft(root, mat, kind, item.look, Hex(item.color), Hex(item.trim));
                return root;
            }
            if (!string.IsNullOrEmpty(item?.color) && (kind == "bow" || kind == "crossbow" || kind == "wand" || kind == "staff"))
            {
                Color main = Hex(item.color), sub = Hex(item.trim);
                if (kind == "bow") NamedBow(root, mat, item.look, main, sub);
                else if (kind == "crossbow") NamedCrossbow(root, mat, item.look, main, sub);
                else NamedRod(root, mat, kind == "staff", item.look, main, sub);
                return root;
            }
            switch (kind)
            {
                case "sword": Sword(root, mat); break;
                case "wand": Wand(root, mat); break;
                case "bow": Bow(root, mat); break;
                case "sword1h": LongSword(root, mat); break;
                case "axe1h": HandAxe(root, mat); break;
                case "mace1h": Mace(root, mat); break;
                case "axe2h": GreatAxe(root, mat); break;
                case "mace2h": Hammer(root, mat); break;
                case "spear": Spear(root, mat); break;
                case "polearm": Polearm(root, mat); break;
                case "crossbow": Crossbow(root, mat); break;
                case "dagger": Dagger(root, mat); break;
                case "staff": Staff(root, mat); break;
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

        // 이름 있는 검: 날 모양과 색이 검마다 다르다. 두손검은 더 길고 넓다.
        static void NamedSword(Transform t, Material m, bool great, string look, Color blade, Color trim)
        {
            float start = great ? 0.12f : 0.1f, length = great ? 0.94f : 0.68f, w = great ? 0.08f : 0.05f;
            float end = start + length, mid = start + length * 0.55f;
            Color shine = Color.Lerp(blade, Color.white, 0.6f), grip = Color.Lerp(trim, Color.black, 0.45f);

            Box(t, m, "Grip", new Vector3(0, 0, great ? -0.07f : -0.04f), new Vector3(0.068f, 0.075f, great ? 0.28f : 0.2f), grip);
            Ball(t, m, "Pommel", new Vector3(0, 0, great ? -0.23f : -0.17f), Vector3.one * (great ? 0.11f : 0.085f), trim);
            Box(t, m, "Guard", new Vector3(0, 0, start - 0.025f), new Vector3(0.09f, great ? 0.3f : 0.22f, 0.05f), trim);

            switch (look)
            {
                case "katana":   // 끝으로 갈수록 휘는 가는 날
                    float c = great ? 0.13f : 0.1f;
                    Plate(t, m, "Blade", 0.045f, blade, P(start, -w * 0.8f), P(start, w * 0.8f), P(mid, w * 0.8f + c * 0.35f), P(mid, -w * 0.8f + c * 0.35f));
                    Plate(t, m, "Blade_Tip", 0.045f, blade, P(mid, -w * 0.8f + c * 0.35f), P(mid, w * 0.8f + c * 0.35f), P(end + 0.1f, c * 1.3f), P(end - 0.08f, -w * 0.8f + c * 0.85f));
                    Bar(t, m, "Edge", P(start, -w * 0.55f), P(mid, -w * 0.55f + c * 0.35f), 0.05f, shine);
                    break;
                case "kukri":    // 끝이 넓고 아래로 꺾인 날
                    Plate(t, m, "Blade", 0.05f, blade, P(start, -w * 0.7f), P(start, w * 0.7f), P(mid, w * 1.2f), P(mid, -w * 0.7f));
                    Plate(t, m, "Blade_Tip", 0.05f, blade, P(mid, -w * 0.7f), P(mid, w * 1.2f), P(mid + length * 0.25f, w * 1.3f), P(end, -w * 2.6f), P(mid + length * 0.18f, -w * 2f));
                    Bar(t, m, "Edge", P(mid + length * 0.2f, w * 1f), P(end - 0.03f, -w * 2.1f), 0.052f, shine);
                    break;
                case "whip":     // 물결치며 가늘어지는 끈
                    var from = P(start, 0f);
                    for (int i = 1; i <= 9; i++)
                    {
                        var to = P(start + i * 0.09f, Mathf.Sin(i * 1.15f) * 0.13f * (i / 9f) - 0.012f * i);
                        Bar(t, m, "Lash" + i, from, to, 0.055f - i * 0.0035f, i % 3 == 0 ? shine : blade);
                        from = to;
                    }
                    Ball(t, m, "Lash_Tip", new Vector3(0, from.y, from.x), Vector3.one * 0.075f, blade);
                    break;
                default:
                    if (look == "broad") w *= 1.5f;
                    Plate(t, m, "Blade", 0.05f, blade, P(start, -w), P(start, w), P(end - 0.12f, w), P(end, 0f), P(end - 0.12f, -w));
                    Box(t, m, "Ridge", new Vector3(0, 0, start + length * 0.42f), new Vector3(0.056f, w * 0.4f, length * 0.72f), shine);
                    if (look != "jewel") break;
                    Ball(t, m, "Gem", new Vector3(0, 0, start - 0.025f), Vector3.one * (great ? 0.13f : 0.105f), Color.Lerp(trim, Color.white, 0.35f));
                    for (int s = -1; s <= 1; s += 2)
                        Ball(t, m, s < 0 ? "Wing_Lower" : "Wing_Upper", new Vector3(0, s * (great ? 0.17f : 0.13f), start + 0.02f), Vector3.one * 0.065f, trim);
                    break;
            }
        }

        // 이름 있는 단검: 날 모양과 색이 다르다.
        static void NamedDagger(Transform t, Material m, string look, Color blade, Color trim)
        {
            Color shine = Color.Lerp(blade, Color.white, 0.6f), grip = Color.Lerp(trim, Color.black, 0.45f);
            Box(t, m, "Grip", new Vector3(0, 0, -0.03f), new Vector3(0.06f, 0.065f, 0.16f), grip);
            Box(t, m, "Guard", new Vector3(0, 0, 0.065f), new Vector3(0.08f, look == "katar" || look == "trident" ? 0.22f : 0.15f, 0.035f), trim);
            Ball(t, m, "Pommel", new Vector3(0, 0, -0.12f), Vector3.one * 0.075f, trim);
            switch (look)
            {
                case "razor":    // 끝이 네모난 면도날
                    Plate(t, m, "Blade", 0.035f, blade, P(0.08f, -0.05f), P(0.08f, 0.06f), P(0.46f, 0.085f), P(0.5f, -0.05f));
                    Bar(t, m, "Edge", P(0.1f, -0.04f), P(0.47f, -0.04f), 0.037f, shine);
                    break;
                case "katar":    // 넓은 세모 날과 양옆 손잡이 살
                    Plate(t, m, "Blade", 0.045f, blade, P(0.08f, -0.11f), P(0.08f, 0.11f), P(0.54f, 0f));
                    Bar(t, m, "Edge", P(0.1f, 0f), P(0.46f, 0f), 0.05f, shine);
                    for (int s = -1; s <= 1; s += 2)
                        Bar(t, m, s < 0 ? "Rail_Lower" : "Rail_Upper", P(-0.12f, 0.085f * s), P(0.07f, 0.085f * s), 0.03f, trim);
                    break;
                case "trident":  // 세 갈래 날
                    Plate(t, m, "Blade", 0.04f, blade, P(0.08f, -0.035f), P(0.08f, 0.035f), P(0.44f, 0.035f), P(0.56f, 0f), P(0.44f, -0.035f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Bar(t, m, s < 0 ? "Prong_Lower" : "Prong_Upper", P(0.08f, 0.07f * s), P(0.3f, 0.135f * s), 0.035f, blade);
                        Bar(t, m, s < 0 ? "Point_Lower" : "Point_Upper", P(0.3f, 0.135f * s), P(0.43f, 0.14f * s), 0.025f, shine);
                    }
                    break;
                case "claw":     // 발톱처럼 굽은 날
                    Plate(t, m, "Blade", 0.045f, blade, P(0.08f, -0.06f), P(0.08f, 0.06f), P(0.28f, 0.11f), P(0.28f, 0.01f));
                    Plate(t, m, "Blade_Tip", 0.045f, blade, P(0.28f, 0.01f), P(0.28f, 0.11f), P(0.4f, 0.07f), P(0.48f, -0.1f));
                    Bar(t, m, "Edge", P(0.28f, 0.095f), P(0.46f, -0.07f), 0.048f, shine);
                    break;
                case "curve":    // 끝이 살짝 들린 날
                    Plate(t, m, "Blade", 0.04f, blade, P(0.08f, -0.045f), P(0.08f, 0.045f), P(0.3f, 0.07f), P(0.3f, -0.015f));
                    Plate(t, m, "Blade_Tip", 0.04f, blade, P(0.3f, -0.015f), P(0.3f, 0.07f), P(0.55f, 0.13f), P(0.42f, 0.02f));
                    Bar(t, m, "Edge", P(0.1f, 0f), P(0.36f, 0.035f), 0.043f, shine);
                    break;
                default:
                    Plate(t, m, "Blade", 0.04f, blade, P(0.08f, -0.045f), P(0.08f, 0.055f), P(0.32f, 0.06f), P(0.48f, -0.02f), P(0.28f, -0.045f));
                    Bar(t, m, "Edge", P(0.1f, 0.005f), P(0.38f, 0.005f), 0.043f, shine);
                    break;
            }
        }

        // 이름 있는 아대: 손과 팔목 덮개의 색과 장식이 다르다. 장식은 앞(+Z)과 옆에 단다.
        static void NamedClaw(Transform t, Material m, string look, Color plate, Color trim)
        {
            Color dark = Color.Lerp(trim, Color.black, 0.5f), shine = Color.Lerp(plate, Color.white, 0.6f);
            Ball(t, m, "Glove", Vector3.zero, new Vector3(0.23f, 0.2f, 0.24f), trim);
            Box(t, m, "Bracer", new Vector3(0, 0.14f, 0), new Vector3(0.23f, 0.2f, 0.23f), Color.Lerp(plate, Color.black, 0.3f));
            Box(t, m, "Cap", new Vector3(0, 0.25f, 0), new Vector3(0.27f, 0.08f, 0.27f), dark);
            Box(t, m, "Plate", new Vector3(0, 0.1f, 0.12f), new Vector3(0.19f, 0.2f, 0.05f), plate);
            Box(t, m, "Strap", new Vector3(0, 0.06f, 0), new Vector3(0.25f, 0.045f, 0.25f), dark);
            switch (look)
            {
                case "spike":    // 판에 박은 뿔 세 개
                    for (int i = -1; i <= 1; i++)
                        Bar(t, m, "Spike" + (i + 1), P(0.13f, 0.1f + i * 0.07f), P(0.27f, 0.13f + i * 0.09f), 0.035f, shine);
                    break;
                case "fang":     // 손 앞으로 뻗은 갈퀴
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Box(t, m, "Fang" + (i + 1), new Vector3(i * 0.055f, -0.1f, 0.13f), new Vector3(0.035f, 0.2f, 0.04f), shine);
                        Box(t, m, "Fang_Tip" + (i + 1), new Vector3(i * 0.055f, -0.21f, 0.15f), new Vector3(0.025f, 0.08f, 0.03f), plate);
                    }
                    break;
                case "ring":     // 둥근 문양
                    Ball(t, m, "Ring", new Vector3(0, 0.11f, 0.145f), new Vector3(0.15f, 0.15f, 0.04f), trim);
                    Ball(t, m, "Core", new Vector3(0, 0.11f, 0.165f), new Vector3(0.075f, 0.075f, 0.04f), shine);
                    break;
                case "wing":     // 양옆으로 뻗은 날개
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var wing = Primitive(t, m, PrimitiveType.Cube, s < 0 ? "Wing_Left" : "Wing_Right",
                            new Vector3(s * 0.19f, 0.22f, 0.02f), new Vector3(0.16f, 0.07f, 0.05f), plate);
                        wing.localRotation = Quaternion.Euler(0, 0, s * 35f);
                    }
                    Ball(t, m, "Gem", new Vector3(0, 0.12f, 0.16f), Vector3.one * 0.08f, trim);
                    break;
                case "beetle":   // 풍뎅이 등딱지와 뿔
                    Ball(t, m, "Shell", new Vector3(0, 0.12f, 0.12f), new Vector3(0.25f, 0.27f, 0.13f), plate);
                    Box(t, m, "Seam", new Vector3(0, 0.1f, 0.185f), new Vector3(0.018f, 0.22f, 0.012f), dark);
                    Ball(t, m, "Shine", new Vector3(-0.055f, 0.17f, 0.18f), Vector3.one * 0.05f, shine);
                    Bar(t, m, "Horn", P(0.14f, 0.24f), P(0.24f, 0.36f), 0.045f, dark);
                    Ball(t, m, "Horn_Tip", new Vector3(0, 0.37f, 0.25f), Vector3.one * 0.06f, plate);
                    break;
                default:
                    for (int i = -1; i <= 1; i++)
                        Ball(t, m, "Stud" + (i + 1), new Vector3(i * 0.06f, 0.1f, 0.15f), Vector3.one * 0.04f, shine);
                    break;
            }
        }

        // 이름 있는 도끼·둔기·창·폴암: 자루 길이는 종류가, 머리 모양은 look 이 정한다. 날은 +Y 쪽을 향한다.
        static void NamedHaft(Transform t, Material m, string kind, string look, Color head, Color wood)
        {
            bool one = kind == "axe1h" || kind == "mace1h";
            bool pole = kind == "spear" || kind == "polearm";
            float back = one ? -0.14f : pole ? -0.55f : -0.3f;
            float z = one ? 0.55f : pole ? 1.12f : 0.95f;      // 머리 가운데
            float k = one ? 1f : pole ? 1.15f : 1.4f;          // 머리 크기
            Color shine = Color.Lerp(head, Color.white, 0.6f), dark = Color.Lerp(head, Color.black, 0.45f);

            Box(t, m, "Shaft", new Vector3(0, 0, (z + back) / 2f), new Vector3(0.065f, 0.065f, z - back), wood);
            Ball(t, m, "Butt", new Vector3(0, 0, back), Vector3.one * 0.085f, dark);

            Vector2 H(float dz, float dy) => P(z + dz * k, dy * k);
            void Sheet(string name, Color c, float thick, params Vector2[] pts) => Plate(t, m, name, thick, c, pts);
            void Block(string name, float dz, float dy, float x, float h, float d, Color c) =>
                Box(t, m, name, new Vector3(0, dy * k, z + dz * k), new Vector3(x * k, h * k, d * k), c);
            void Orb(string name, float dz, float dy, float x, float h, float d, Color c) =>
                Ball(t, m, name, new Vector3(0, dy * k, z + dz * k), new Vector3(x * k, h * k, d * k), c);
            void Rod(string name, float z0, float y0, float z1, float y1, float thick, Color c) =>
                Bar(t, m, name, H(z0, y0), H(z1, y1), thick * k, c);
            // 도끼날. side 는 +1(앞) 또는 -1(뒤), w 는 날 폭, reach 는 뻗는 길이.
            void Axe(string name, float side, float w, float reach)
            {
                var pts = side > 0 ? new[] { H(-0.07f, 0.03f), H(-w, reach), H(w, reach), H(0.07f, 0.03f) }
                                   : new[] { H(0.07f, -0.03f), H(w, -reach), H(-w, -reach), H(-0.07f, -0.03f) };
                Sheet(name, head, 0.055f, pts);
                Block(name + "_Edge", 0f, side * (reach - 0.015f), 0.07f, 0.035f, w * 2f, shine);
            }

            if (kind.StartsWith("axe") && look != "brush")
            {
                if (look == "double") { Axe("Head", 1f, 0.16f, 0.25f); Axe("Head_Back", -1f, 0.16f, 0.25f); }
                else if (look == "broad") { Axe("Head", 1f, 0.21f, 0.27f); Block("Poll", 0f, -0.07f, 0.09f, 0.08f, 0.13f, dark); }
                else if (look == "hook")
                {
                    Axe("Head", 1f, 0.14f, 0.29f);
                    Rod("Beard", -0.13f, 0.27f, -0.24f, 0.13f, 0.045f, head);
                    Rod("Spur", 0f, -0.04f, 0.07f, -0.18f, 0.05f, dark);
                }
                else Axe("Head", 1f, 0.14f, 0.24f);
                Block("Collar", 0f, 0f, 0.1f, 0.1f, 0.13f, dark);
                return;
            }

            switch (look)
            {
                case "brush":    // 붓: 손잡이 끝에 털 뭉치
                    Block("Ferrule", -0.02f, 0f, 0.13f, 0.13f, 0.09f, Hex("#c9ccd4"));
                    Orb("Bristle", 0.12f, 0f, 0.17f, 0.17f, 0.26f, head);
                    Orb("Tip", 0.27f, 0f, 0.07f, 0.07f, 0.16f, dark);
                    break;
                case "hammer":
                    Block("Head", 0f, 0f, 0.2f, 0.4f, 0.22f, head);
                    Block("Band", 0f, 0f, 0.22f, 0.08f, 0.24f, dark);
                    Block("Face", 0f, 0.21f, 0.21f, 0.035f, 0.23f, shine);
                    break;
                case "ball":
                    Orb("Head", 0.04f, 0f, 0.3f, 0.3f, 0.3f, head);
                    Block("Neck", -0.12f, 0f, 0.11f, 0.11f, 0.07f, dark);
                    Orb("Glint", 0.1f, 0.09f, 0.08f, 0.08f, 0.08f, shine);
                    break;
                case "bag":      // 손잡이 달린 가방
                    Rod("Handle_L", -0.05f, -0.07f, 0.04f, -0.07f, 0.03f, dark);
                    Rod("Handle_R", -0.05f, 0.07f, 0.04f, 0.07f, 0.03f, dark);
                    Block("Body", 0.18f, 0f, 0.14f, 0.34f, 0.27f, head);
                    Block("Flap", 0.09f, 0f, 0.155f, 0.345f, 0.07f, dark);
                    Block("Lock", 0.14f, 0f, 0.17f, 0.06f, 0.045f, wood);
                    break;
                case "plunger":
                    Block("Neck", 0f, 0f, 0.11f, 0.11f, 0.07f, dark);
                    Orb("Cup", 0.09f, 0f, 0.3f, 0.3f, 0.17f, head);
                    Block("Rim", 0.17f, 0f, 0.3f, 0.3f, 0.03f, dark);
                    break;
                case "shovel":
                    Sheet("Head", head, 0.04f, H(-0.04f, -0.13f), H(-0.04f, 0.13f), H(0.3f, 0.13f), H(0.3f, -0.13f));
                    Block("Neck", -0.04f, 0f, 0.09f, 0.11f, 0.07f, dark);
                    break;
                case "spade":
                    Sheet("Head", head, 0.04f, H(-0.04f, -0.14f), H(-0.04f, 0.14f), H(0.34f, 0f));
                    Block("Neck", -0.04f, 0f, 0.09f, 0.11f, 0.07f, dark);
                    break;
                case "brick":
                    Block("Head", 0.06f, 0f, 0.17f, 0.34f, 0.2f, head);
                    Block("Mortar", 0.06f, 0f, 0.175f, 0.345f, 0.025f, wood);
                    break;
                case "rebar":    // 콘크리트 덩이에 철근이 삐져나온 망치
                    Block("Head", 0f, 0f, 0.2f, 0.34f, 0.22f, Hex("#a8a49c"));
                    Rod("Rebar_A", 0.05f, 0.15f, 0.12f, 0.3f, 0.03f, head);
                    Rod("Rebar_B", -0.04f, -0.15f, -0.08f, -0.29f, 0.03f, head);
                    Rod("Rebar_C", 0.1f, -0.05f, 0.26f, -0.08f, 0.03f, head);
                    break;
                case "wrench":
                    Block("Head", 0f, 0f, 0.09f, 0.2f, 0.16f, head);
                    Block("Jaw_Fixed", 0.14f, 0.075f, 0.09f, 0.07f, 0.14f, head);
                    Block("Jaw_Moving", 0.13f, -0.075f, 0.09f, 0.06f, 0.11f, shine);
                    Orb("Screw", -0.02f, 0f, 0.11f, 0.07f, 0.07f, dark);
                    break;
                case "pick":
                    Rod("Pick_Front", 0.04f, 0f, -0.05f, 0.34f, 0.07f, head);
                    Rod("Pick_Back", 0.04f, 0f, -0.05f, -0.34f, 0.07f, head);
                    Block("Eye", 0.02f, 0f, 0.11f, 0.11f, 0.12f, dark);
                    break;
                case "bottle":   // 병을 거꾸로 쥔 모양
                    Orb("Body", 0.1f, 0f, 0.26f, 0.26f, 0.4f, head);
                    Block("Neck", -0.12f, 0f, 0.09f, 0.09f, 0.12f, head);
                    Block("Label", 0.1f, 0f, 0.265f, 0.265f, 0.14f, wood);
                    Orb("Glint", 0.18f, 0.09f, 0.06f, 0.06f, 0.1f, shine);
                    break;
                case "fork":     // 갈래가 긴 포크
                    Block("Neck", 0f, 0f, 0.05f, 0.24f, 0.05f, head);
                    for (int i = -1; i <= 1; i++) Rod("Prong" + (i + 1), 0f, i * 0.1f, 0.3f, i * 0.1f, 0.035f, head);
                    break;
                case "trident":
                    Sheet("Tip", head, 0.045f, H(0f, -0.04f), H(0f, 0.04f), H(0.36f, 0f));
                    Block("Cross", 0f, 0f, 0.055f, 0.34f, 0.05f, head);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Rod(s < 0 ? "Prong_Lower" : "Prong_Upper", 0f, s * 0.15f, 0.18f, s * 0.17f, 0.045f, head);
                        Rod(s < 0 ? "Point_Lower" : "Point_Upper", 0.18f, s * 0.17f, 0.28f, s * 0.14f, 0.03f, shine);
                    }
                    break;
                case "snake":    // 뱀처럼 굽이치는 날
                    for (int i = 0; i < 4; i++)
                        Rod("Wave" + i, i * 0.11f, (i % 2 == 0 ? -0.04f : 0.04f), (i + 1) * 0.11f, (i % 2 == 0 ? 0.04f : -0.04f), 0.07f - i * 0.012f, i % 2 == 0 ? head : shine);
                    Block("Collar", 0f, 0f, 0.1f, 0.12f, 0.08f, dark);
                    break;
                case "cross":
                    Sheet("Tip", head, 0.045f, H(0f, -0.05f), H(0f, 0.05f), H(0.36f, 0f));
                    Sheet("Side_Upper", head, 0.04f, H(-0.02f, 0.03f), H(0.02f, 0.24f), H(0.08f, 0.03f));
                    Sheet("Side_Lower", head, 0.04f, H(0.08f, -0.03f), H(0.02f, -0.24f), H(-0.02f, -0.03f));
                    Block("Collar", -0.02f, 0f, 0.1f, 0.1f, 0.08f, dark);
                    break;
                case "blade":    // 긴 외날
                    Sheet("Blade", head, 0.045f, H(0f, -0.05f), H(0f, 0.05f), H(0.3f, 0.09f), H(0.46f, 0.02f), H(0.3f, -0.05f));
                    Block("Guard", 0f, 0f, 0.09f, 0.18f, 0.045f, dark);
                    break;
                case "axe":
                    Axe("Head", 1f, 0.14f, 0.24f);
                    Sheet("Tip", shine, 0.045f, H(0.07f, -0.045f), H(0.07f, 0.045f), H(0.32f, 0f));
                    break;
                case "mop":
                    Block("Bar", 0f, 0f, 0.09f, 0.34f, 0.08f, wood);
                    for (int i = -3; i <= 3; i++)
                        Rod("Strand" + (i + 3), 0.02f, i * 0.05f, 0.27f - Mathf.Abs(i % 2) * 0.05f, i * 0.075f, 0.04f, i % 2 == 0 ? head : dark);
                    break;
                case "dragon":   // 넓은 언월도와 붉은 술
                    Sheet("Blade", head, 0.055f, H(-0.08f, 0.02f), H(0.02f, 0.24f), H(0.3f, 0.3f), H(0.52f, 0.14f), H(0.22f, -0.04f));
                    Rod("Edge", 0.04f, 0.23f, 0.46f, 0.17f, 0.035f, shine);
                    Rod("Barb", 0.06f, -0.03f, -0.01f, -0.15f, 0.05f, head);
                    Block("Collar", -0.06f, 0f, 0.12f, 0.12f, 0.11f, Hex("#d8a93c"));
                    Orb("Tassel", -0.14f, 0f, 0.14f, 0.14f, 0.14f, Hex("#c23b3b"));
                    break;
                case "moon":     // 초승달 날
                    Rod("Arc_Upper", 0.02f, 0.13f, 0.24f, 0.25f, 0.075f, head);
                    Rod("Arc_Middle", -0.08f, 0.02f, 0.02f, 0.13f, 0.09f, head);
                    Rod("Arc_Lower", 0.02f, -0.09f, -0.08f, 0.02f, 0.075f, head);
                    Sheet("Tip", shine, 0.04f, H(-0.02f, -0.045f), H(-0.02f, 0.045f), H(0.26f, 0f));
                    break;
                case "halberd":  // 창끝과 초승달 날
                    Sheet("Tip", shine, 0.045f, H(0.02f, -0.045f), H(0.02f, 0.045f), H(0.38f, 0f));
                    Rod("Stem", 0f, 0f, 0f, 0.15f, 0.04f, dark);
                    Sheet("Blade", head, 0.05f, H(-0.08f, 0.13f), H(-0.18f, 0.27f), H(0.18f, 0.27f), H(0.08f, 0.13f));
                    Orb("Tassel", -0.1f, 0f, 0.13f, 0.13f, 0.13f, Hex("#c23b3b"));
                    break;
                default:
                    if (kind == "spear")
                    {
                        Sheet("Tip", head, 0.05f, H(0f, -0.035f), H(0.07f, -0.1f), H(0.34f, 0f), H(0.07f, 0.1f), H(0f, 0.035f));
                        Block("Tassel", -0.03f, 0f, 0.11f, 0.11f, 0.08f, Hex("#c23b3b"));
                    }
                    else if (kind == "polearm")
                    {
                        Sheet("Blade", head, 0.055f, H(-0.08f, 0.02f), H(0f, 0.18f), H(0.24f, 0.22f), H(0.44f, 0.13f), H(0.14f, -0.03f));
                        Block("Collar", 0f, 0f, 0.11f, 0.11f, 0.1f, Hex("#d8a93c"));
                    }
                    else         // 가시 철퇴
                    {
                        Orb("Head", 0.05f, 0f, 0.24f, 0.24f, 0.24f, head);
                        Orb("Spike_Top", 0.19f, 0f, 0.07f, 0.07f, 0.09f, shine);
                        Orb("Spike_Front", 0.05f, 0.14f, 0.07f, 0.09f, 0.07f, shine);
                        Orb("Spike_Back", 0.05f, -0.14f, 0.07f, 0.09f, 0.07f, shine);
                        Block("Spike_Side", 0.05f, 0f, 0.31f, 0.06f, 0.06f, shine);
                    }
                    break;
            }
        }

        // 이름 있는 활: 활대 색, 손잡이 색, 끝 장식이 다르다. 좌표는 Bow 와 같다(y 가 클수록 시위 쪽).
        static void NamedBow(Transform t, Material m, string look, Color limb, Color grip)
        {
            Color shine = Color.Lerp(limb, Color.white, 0.6f);
            Box(t, m, "Grip", Vector3.zero, new Vector3(0.09f, 0.085f, 0.22f), grip);
            Box(t, m, "GripBand", Vector3.zero, new Vector3(0.1f, 0.095f, 0.07f), Color.Lerp(grip, Color.white, 0.35f));
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "Lower" : "Upper";
                Bar(t, m, side + "_Inner", P(0.1f * s, 0f), P(0.26f * s, 0.02f), 0.085f, limb);
                Bar(t, m, side + "_Outer", P(0.26f * s, 0.02f), P(0.46f * s, 0.17f), 0.065f, limb);
                Bar(t, m, side + "_Tip", P(0.46f * s, 0.17f), P(0.6f * s, 0.2f), 0.045f, limb);
                Ball(t, m, side + "_Joint", new Vector3(0, 0.02f, 0.26f * s), Vector3.one * 0.12f, grip);
                if (look == "horn") Bar(t, m, side + "_Horn", P(0.58f * s, 0.2f), P(0.7f * s, 0.1f), 0.04f, shine);
                else if (look == "blade") Bar(t, m, side + "_Blade", P(0.24f * s, -0.03f), P(0.5f * s, 0.06f), 0.035f, shine);
                else if (look == "wing")
                    for (int i = 0; i < 3; i++)
                        Bar(t, m, side + "_Feather" + i, P((0.22f + i * 0.09f) * s, 0f), P((0.36f + i * 0.1f) * s, -0.14f + i * 0.02f), 0.045f, shine);
                else if (look == "gem")
                {
                    Ball(t, m, side + "_Gem", new Vector3(0, 0.02f, 0.26f * s), new Vector3(0.15f, 0.075f, 0.075f), shine);
                    Ball(t, m, side + "_End", new Vector3(0, 0.2f, 0.6f * s), Vector3.one * 0.08f, grip);
                }
            }
            Box(t, m, "String", new Vector3(0, 0.2f, 0), new Vector3(0.015f, 0.015f, 1.2f), Outline);
        }

        // 이름 있는 석궁: 날개 색과 몸통 색, 날개 장식이 다르다. 좌표는 Crossbow 와 같다.
        static void NamedCrossbow(Transform t, Material m, string look, Color limb, Color stock)
        {
            float half = look == "wide" ? 0.4f : 0.31f;
            Color shine = Color.Lerp(limb, Color.white, 0.6f);
            Box(t, m, "Stock", new Vector3(0, -0.24f, 0), new Vector3(0.1f, 0.62f, 0.1f), stock);
            Box(t, m, "Limb", new Vector3(0, -0.5f, 0), new Vector3(half * 2f, 0.07f, 0.08f), limb);
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "Left" : "Right";
                Box(t, m, "Tip_" + side, new Vector3(half * s, -0.45f, 0), new Vector3(0.07f, 0.11f, 0.08f), shine);
                if (look == "horn") Box(t, m, "Horn_" + side, new Vector3((half + 0.05f) * s, -0.55f, 0), new Vector3(0.05f, 0.12f, 0.06f), shine);
                else if (look == "blade") Box(t, m, "Blade_" + side, new Vector3(0.18f * s, -0.56f, 0), new Vector3(0.22f, 0.05f, 0.03f), shine);
                else if (look == "wing")
                    for (int i = 0; i < 3; i++)
                        Box(t, m, "Feather_" + side + i, new Vector3((0.16f + i * 0.08f) * s, -0.57f - i * 0.025f, 0), new Vector3(0.06f, 0.1f, 0.04f), shine);
            }
            if (look == "gem") Ball(t, m, "Gem", new Vector3(0, -0.5f, 0.07f), Vector3.one * 0.12f, shine);
            Box(t, m, "String", new Vector3(0, -0.4f, 0), new Vector3(half * 2f - 0.02f, 0.015f, 0.015f), Outline);
            Box(t, m, "Bolt", new Vector3(0, -0.45f, 0.065f), new Vector3(0.03f, 0.34f, 0.03f), Hex("#e8ebf2"));
        }

        // 이름 있는 완드·스태프: 자루 길이는 종류가, 머리 모양은 look 이 정한다.
        static void NamedRod(Transform t, Material m, bool staff, string look, Color head, Color wood)
        {
            float back = staff ? -0.45f : -0.12f, z = staff ? 1.02f : 0.58f, k = staff ? 1.35f : 1f;
            Color shine = Color.Lerp(head, Color.white, 0.6f), dark = Color.Lerp(head, Color.black, 0.4f), gold = Hex("#d8a93c");
            Box(t, m, "Shaft", new Vector3(0, 0, (z + back) / 2f), new Vector3(0.065f, 0.065f, z - back), wood);
            Ball(t, m, "Butt", new Vector3(0, 0, back), Vector3.one * 0.09f, Color.Lerp(wood, Color.black, 0.4f));
            Box(t, m, "Band", new Vector3(0, 0, staff ? 0.2f : 0.08f), new Vector3(0.09f, 0.09f, 0.045f), gold);

            Vector2 H(float dz, float dy) => P(z + dz * k, dy * k);
            void Orb(string name, float dz, float dy, float size, Color c) =>
                Ball(t, m, name, new Vector3(0, dy * k, z + dz * k), Vector3.one * (size * k), c);
            void Rod(string name, float z0, float y0, float z1, float y1, float thick, Color c) =>
                Bar(t, m, name, H(z0, y0), H(z1, y1), thick * k, c);

            switch (look)
            {
                case "orb":
                    Orb("Cradle", -0.02f, 0f, 0.09f, gold);
                    Orb("Head", 0.08f, 0f, 0.18f, head);
                    Orb("Glint", 0.12f, 0.05f, 0.05f, shine);
                    break;
                case "gem":
                    for (int s = -1; s <= 1; s += 2) Rod(s < 0 ? "Prong_Lower" : "Prong_Upper", -0.04f, 0.02f * s, 0.11f, 0.11f * s, 0.035f, gold);
                    Orb("Gem", 0.09f, 0f, 0.14f, head);
                    Orb("Glint", 0.12f, 0.035f, 0.045f, shine);
                    break;
                case "crystal":
                    Plate(t, m, "Crystal", 0.07f, head, H(-0.02f, 0f), H(0.08f, 0.09f), H(0.26f, 0f), H(0.08f, -0.09f));
                    Rod("Glint", 0.03f, 0.02f, 0.2f, 0.02f, 0.025f, shine);
                    break;
                case "star":
                    Plate(t, m, "Star_Long", 0.05f, head, H(-0.04f, 0f), H(0.08f, 0.04f), H(0.24f, 0f), H(0.08f, -0.04f));
                    Plate(t, m, "Star_Side", 0.045f, head, H(0.04f, 0f), H(0.08f, 0.15f), H(0.12f, 0f), H(0.08f, -0.15f));
                    Orb("Core", 0.08f, 0f, 0.075f, shine);
                    break;
                case "wing":
                    Orb("Core", 0.06f, 0f, 0.11f, gold);
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 3; i++)
                            Rod((s < 0 ? "Wing_Lower" : "Wing_Upper") + i, 0.04f, 0.04f * s, 0.2f - i * 0.08f, (0.19f - i * 0.02f) * s, 0.045f, i == 1 ? shine : head);
                    break;
                case "lamp":     // 가로등
                    Rod("Arm", 0f, 0f, 0.06f, 0.14f, 0.04f, wood);
                    Box(t, m, "Cage_Top", new Vector3(0, 0.15f * k, z + 0.13f * k), new Vector3(0.15f, 0.16f, 0.04f), dark);
                    Box(t, m, "Light", new Vector3(0, 0.15f * k, z + 0.04f * k), new Vector3(0.11f, 0.12f, 0.14f), head);
                    break;
                case "fan":      // 깃털 부채
                    for (int i = -2; i <= 2; i++)
                        Rod("Feather" + (i + 2), 0f, 0f, 0.26f - Mathf.Abs(i) * 0.03f, i * 0.085f, 0.055f, i % 2 == 0 ? head : Color.Lerp(head, Color.gray, 0.35f));
                    Orb("Knot", 0f, 0f, 0.085f, gold);
                    break;
                case "wood":     // 끝이 갈라진 나뭇가지
                    Rod("Branch_A", -0.04f, 0f, 0.14f, 0.09f, 0.055f, head);
                    Rod("Branch_B", -0.02f, 0f, 0.16f, -0.07f, 0.05f, head);
                    Rod("Twig", 0.06f, 0.05f, 0.08f, 0.16f, 0.03f, head);
                    Orb("Knot", -0.02f, 0f, 0.11f, dark);
                    break;
                case "wind":     // 소용돌이 고리
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 0.785f, b = (i + 1) * 0.785f, r0 = 0.15f - i * 0.011f, r1 = 0.15f - (i + 1) * 0.011f;
                        Rod("Swirl" + i, 0.1f - Mathf.Cos(a) * r0, Mathf.Sin(a) * r0, 0.1f - Mathf.Cos(b) * r1, Mathf.Sin(b) * r1, 0.035f, i % 2 == 0 ? head : shine);
                    }
                    break;
                case "petal":    // 꽃송이
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.047f;
                        Orb("Petal" + i, 0.09f + Mathf.Cos(a) * 0.09f, Mathf.Sin(a) * 0.09f, 0.1f, head);
                    }
                    Orb("Pollen", 0.09f, 0f, 0.09f, Hex("#fff0a8"));
                    break;
                case "ring":     // 석장: 고리에 작은 고리가 달린다
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 0.785f, b = (i + 1) * 0.785f;
                        Rod("Loop" + i, 0.11f + Mathf.Cos(a) * 0.13f, Mathf.Sin(a) * 0.11f, 0.11f + Mathf.Cos(b) * 0.13f, Mathf.Sin(b) * 0.11f, 0.03f, head);
                    }
                    for (int s = -1; s <= 1; s += 2) Orb(s < 0 ? "Jingle_Lower" : "Jingle_Upper", 0.02f, 0.14f * s, 0.06f, shine);
                    break;
                case "hand":     // 손 모양
                    Orb("Palm", 0.04f, 0f, 0.14f, head);
                    for (int i = -1; i <= 1; i++) Rod("Finger" + (i + 1), 0.07f, i * 0.04f, 0.22f - Mathf.Abs(i) * 0.03f, i * 0.085f, 0.038f, head);
                    Rod("Thumb", 0.02f, -0.05f, 0.04f, -0.14f, 0.038f, head);
                    break;
                case "thorn":    // 가시덩굴
                    Orb("Bulb", 0.06f, 0f, 0.14f, head);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.047f;
                        Rod("Thorn" + i, 0.06f, 0f, 0.06f + Mathf.Cos(a) * 0.17f, Mathf.Sin(a) * 0.17f, 0.028f, i % 2 == 0 ? shine : dark);
                    }
                    break;
                default:
                    for (int s = -1; s <= 1; s += 2) Rod(s < 0 ? "Prong_Lower" : "Prong_Upper", -0.06f, 0.02f * s, 0.14f, 0.12f * s, 0.045f, gold);
                    Orb("Crystal", 0.1f, 0f, 0.17f, head);
                    break;
            }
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

        static void Handle(Transform t, Material m, float back, float front, string wood = "#8a5a2b") =>
            Box(t, m, "Shaft", new Vector3(0, 0, (front + back) / 2f), new Vector3(0.065f, 0.065f, front - back), Hex(wood));

        static void LongSword(Transform t, Material m)
        {
            Plate(t, m, "Blade", 0.045f, Hex("#dfe3ea"), P(0.1f, -0.05f), P(0.1f, 0.05f), P(0.66f, 0.05f), P(0.78f, 0f), P(0.66f, -0.05f));
            Box(t, m, "Guard", new Vector3(0, 0, 0.08f), new Vector3(0.08f, 0.22f, 0.045f), Hex("#d8a93c"));
            Box(t, m, "Grip", new Vector3(0, 0, -0.04f), new Vector3(0.065f, 0.07f, 0.2f), Hex("#5a3416"));
            Ball(t, m, "Pommel", new Vector3(0, 0, -0.17f), Vector3.one * 0.085f, Hex("#d8a93c"));
        }

        static void HandAxe(Transform t, Material m)
        {
            Handle(t, m, -0.14f, 0.62f);
            Plate(t, m, "Head", 0.06f, Hex("#b9bfcc"), P(0.42f, 0.03f), P(0.36f, 0.26f), P(0.64f, 0.26f), P(0.58f, 0.03f));
            Plate(t, m, "Edge", 0.07f, Hex("#ffffff"), P(0.36f, 0.22f), P(0.36f, 0.26f), P(0.64f, 0.26f), P(0.64f, 0.22f));
        }

        static void GreatAxe(Transform t, Material m)
        {
            Handle(t, m, -0.3f, 1.05f, "#6b3f1c");
            for (int s = -1; s <= 1; s += 2)
                Plate(t, m, s < 0 ? "Head_Lower" : "Head_Upper", 0.065f, Hex("#aab0bd"), s < 0
                    ? new[] { P(0.92f, -0.03f), P(1.04f, -0.34f), P(0.64f, -0.34f), P(0.76f, -0.03f) }
                    : new[] { P(0.76f, 0.03f), P(0.64f, 0.34f), P(1.04f, 0.34f), P(0.92f, 0.03f) });
            Ball(t, m, "Boss", new Vector3(0, 0, 0.84f), Vector3.one * 0.13f, Hex("#c23b3b"));
        }

        static void Mace(Transform t, Material m)
        {
            Handle(t, m, -0.14f, 0.55f);
            Ball(t, m, "Head", new Vector3(0, 0, 0.62f), Vector3.one * 0.24f, Hex("#6f747f"));
            foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward })
                Ball(t, m, "Spike", new Vector3(0, 0, 0.62f) + d * 0.13f, Vector3.one * 0.07f, Hex("#dfe3ea"));
        }

        static void Hammer(Transform t, Material m)
        {
            Handle(t, m, -0.3f, 0.98f, "#6b3f1c");
            Box(t, m, "Head", new Vector3(0, 0, 0.94f), new Vector3(0.26f, 0.52f, 0.28f), Hex("#8d8478"));
            Box(t, m, "Band", new Vector3(0, 0, 0.94f), new Vector3(0.28f, 0.1f, 0.3f), Hex("#4a4540"));
        }

        static void Spear(Transform t, Material m)
        {
            Handle(t, m, -0.55f, 1.2f);
            Plate(t, m, "Tip", 0.05f, Hex("#d9b36a"), P(1.18f, -0.035f), P(1.26f, -0.1f), P(1.55f, 0f), P(1.26f, 0.1f), P(1.18f, 0.035f));
            Box(t, m, "Tassel", new Vector3(0, 0, 1.14f), new Vector3(0.11f, 0.11f, 0.09f), Hex("#c23b3b"));
        }

        static void Polearm(Transform t, Material m)
        {
            Handle(t, m, -0.55f, 1.12f, "#7a2a2a");
            Plate(t, m, "Blade", 0.055f, Hex("#c9d2e0"), P(0.94f, 0.02f), P(1.02f, 0.2f), P(1.3f, 0.26f), P(1.56f, 0.16f), P(1.18f, -0.03f));
            Box(t, m, "Collar", new Vector3(0, 0, 1.06f), new Vector3(0.11f, 0.11f, 0.1f), Hex("#d8a93c"));
            Ball(t, m, "Butt", new Vector3(0, 0, -0.56f), Vector3.one * 0.1f, Hex("#d8a93c"));
        }

        static void Crossbow(Transform t, Material m)
        {
            Box(t, m, "Stock", new Vector3(0, -0.24f, 0), new Vector3(0.1f, 0.62f, 0.1f), Hex("#8a5a2b"));
            Box(t, m, "Limb", new Vector3(0, -0.5f, 0), new Vector3(0.62f, 0.07f, 0.08f), Hex("#3f6b4a"));
            for (int s = -1; s <= 1; s += 2)
                Box(t, m, s < 0 ? "Tip_Left" : "Tip_Right", new Vector3(0.31f * s, -0.45f, 0), new Vector3(0.07f, 0.11f, 0.08f), Hex("#d8a93c"));
            Box(t, m, "String", new Vector3(0, -0.4f, 0), new Vector3(0.6f, 0.015f, 0.015f), Outline);
            Box(t, m, "Bolt", new Vector3(0, -0.45f, 0.065f), new Vector3(0.03f, 0.34f, 0.03f), Hex("#e8ebf2"));
        }

        static void Dagger(Transform t, Material m)
        {
            Plate(t, m, "Blade", 0.04f, Hex("#aeb6c8"), P(0.08f, -0.045f), P(0.08f, 0.055f), P(0.3f, 0.06f), P(0.46f, -0.02f), P(0.28f, -0.045f));
            Box(t, m, "Guard", new Vector3(0, 0, 0.065f), new Vector3(0.08f, 0.15f, 0.035f), Hex("#4a3a6b"));
            Box(t, m, "Grip", new Vector3(0, 0, -0.03f), new Vector3(0.06f, 0.065f, 0.16f), Hex("#2b2b30"));
        }

        static void Staff(Transform t, Material m)
        {
            Handle(t, m, -0.45f, 0.95f, "#6b4a2b");
            for (int s = -1; s <= 1; s += 2)
                Bar(t, m, s < 0 ? "Prong_Lower" : "Prong_Upper", P(0.92f, 0.02f * s), P(1.12f, 0.12f * s), 0.05f, Hex("#d8a93c"));
            Ball(t, m, "Crystal", new Vector3(0, 0, 1.12f), Vector3.one * 0.19f, Hex("#5fd0e8"));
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

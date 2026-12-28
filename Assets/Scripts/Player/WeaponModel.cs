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

        /// <summary>kind 에 해당하는 무기를 parent 아래에 만든다. 모르는 종류면 null. 색이 정해진 검·단검·아대는 item 의 모양을 따른다.</summary>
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

using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>
    /// 도형으로 만든 2등신 카툰풍 사람 모양(큰 머리, 반짝이는 눈, 외곽선). 앞(+Z)에는 눈·입·허리띠 버클, 뒤에는 뒷머리가 있어 앞뒤를 구분할 수 있다.
    /// 이동하면 팔다리가 흔들리고, PlayAttack() 으로 오른팔을 휘두른다(활을 들면 겨눈다). 발바닥은 로컬 y=-1(CharacterController 높이 2 기준).
    /// </summary>
    public class HumanoidModel : MonoBehaviour
    {
        static readonly Color Skin = new Color(1f, 0.85f, 0.73f);
        static readonly Color Hair = new Color(0.62f, 0.36f, 0.19f);
        static readonly Color Dark = new Color(0.12f, 0.1f, 0.12f);
        static readonly Color Boot = new Color(0.35f, 0.22f, 0.15f);

        Transform _armL, _armR, _legL, _legR, _head;
        Renderer[] _outfit = new Renderer[0], _all = new Renderer[0];
        PlayerStats _stats; bool _shown = true;
        Material _mat, _flat;
        MaterialPropertyBlock _mpb;
        Vector3 _lastPos; float _phase, _walk, _attackT = 1f;

        public Transform Head => _head;
        /// <summary>두 눈 사이의 위치(월드). 1인칭 카메라가 놓이는 곳이다.</summary>
        public Vector3 EyePosition => _head.TransformPoint(0f, -0.05f, 0.415f);
        /// <summary>머리 높이(몸 기준). 숨 쉴 때 이 값 위아래로 살짝 움직인다.</summary>
        const float HeadY = 0.5f;

        /// <summary>지금 오른손에 든 무기. 없으면 null.</summary>
        public Transform Weapon { get; private set; }
        /// <summary>지금 든 무기 종류(WeaponModel.Kinds). 없으면 null.</summary>
        public string WeaponKind { get; private set; }

        static readonly Vector3 HandPos = new Vector3(0, -0.43f, 0);
        /// <summary>팔을 몸에서 살짝 벌리는 각도.</summary>
        const float ArmSpread = 14f;
        /// <summary>옆에서 보는 시점에서 얼굴이 보이도록 카메라 쪽으로 돌리는 비율.</summary>
        const float FaceCamera = 0.35f;

        string _weaponId;

        /// <summary>오른손 무기를 바꾼다. kind 가 비었거나 모르는 종류면 맨손이 된다. item 에 색이 있으면 그 검의 모양을 쓴다.</summary>
        public void Equip(string kind, ItemData item = null)
        {
            if (Weapon != null && kind == WeaponKind && item?.id == _weaponId) return;
            if (Weapon != null) DestroyImmediate(Weapon.gameObject);
            Weapon = WeaponModel.Build(kind, _armR, _mat, item);
            _weaponId = item?.id;
            WeaponKind = Weapon != null ? kind : null;
            if (Weapon != null)
            {
                Weapon.localPosition = HandPos;
                // 검·완드는 끝을 살짝 아래로 내려 든다. 활은 눕혀 들고, 아대는 팔을 감싸므로 돌리지 않는다.
                if (kind != "bow" && kind != "claw" && kind != "crossbow") Weapon.localRotation = Quaternion.Euler(15f, 0f, 0f);
            }
            RefreshRenderers();
        }

        /// <summary>지금 몸에 보이는 방어구. 키는 무기를 뺀 부위 이름.</summary>
        public IReadOnlyDictionary<string, List<GameObject>> Worn => _worn;
        readonly Dictionary<string, List<GameObject>> _worn = new Dictionary<string, List<GameObject>>();
        readonly Dictionary<string, string> _wornId = new Dictionary<string, string>();
        static readonly string[] ArmorSlots = { "CAP", "CLOTHES", "PANTS", "OVERALL", "SHOES", "GLOVES", "EARRING", "SHIELD", "CAPE" };

        /// <summary>착용 중인 방어구를 몸에 보인다. equipped 는 부위 이름을 받아 그 부위의 장비(없으면 null)를 돌려준다.</summary>
        public void Wear(System.Func<string, ItemData> equipped)
        {
            foreach (var slot in ArmorSlots)
            {
                var item = equipped(slot);
                _wornId.TryGetValue(slot, out var current);
                if (current == item?.id) continue;
                if (_worn.TryGetValue(slot, out var old))
                {
                    foreach (var go in old) DestroyImmediate(go);
                    _worn.Remove(slot);
                }
                _wornId[slot] = item?.id;
                if (item != null) _worn[slot] = BuildArmor(slot, item.look, ParseColor(item.color), ParseColor(item.trim));
            }
            bool bare = equipped("CAP") == null;
            foreach (Transform part in _head)
                if (part.name == "Tuft" || part.name.StartsWith("HairShine")) part.gameObject.SetActive(bare);
            RefreshRenderers();
        }

        static Color ParseColor(string html) => ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.gray;

        // 몸의 도형보다 조금 크게 덧씌운다. 팔다리에 붙인 것은 함께 움직인다.
        List<GameObject> BuildArmor(string slot, string look, Color color, Color trim)
        {
            var parts = new List<GameObject>();
            var root = transform.Find("Model");
            void Add(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color c)
                => parts.Add(Part(parent, type, "Armor_" + slot, pos, scale, c).gameObject);
            void Tilt(float x, float y, float z) => parts[parts.Count - 1].transform.localRotation = Quaternion.Euler(x, y, z);
            switch (slot)
            {
                case "CAP":
                    switch (look)
                    {
                        case "helm":
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.25f, -0.06f), new Vector3(1.16f, 0.74f, 1.12f), color);
                            Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, -0.06f), new Vector3(1.19f, 0.05f, 1.15f), trim);
                            Add(_head, PrimitiveType.Cube, new Vector3(0f, 0.6f, -0.06f), new Vector3(0.09f, 0.14f, 0.7f), trim);
                            foreach (int side in new[] { -1, 1 })
                                Add(_head, PrimitiveType.Sphere, new Vector3(side * 0.55f, 0f, -0.02f), new Vector3(0.14f, 0.34f, 0.3f), color);
                            break;
                        case "cone":
                            Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, -0.05f), new Vector3(1.34f, 0.03f, 1.3f), color);
                            for (int i = 0; i < 4; i++)
                                Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.4f + i * 0.14f, -0.05f - i * i * 0.012f),
                                    new Vector3(0.82f - i * 0.2f, 0.075f, 0.82f - i * 0.2f), color);
                            Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.36f, -0.05f), new Vector3(0.85f, 0.035f, 0.85f), trim);
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.93f, -0.19f), Vector3.one * 0.14f, trim);
                            break;
                        case "hood":
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.2f, -0.14f), new Vector3(1.18f, 0.9f, 1.06f), color);
                            Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.27f, -0.1f), new Vector3(1.17f, 0.03f, 1.1f), trim);
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.22f, -0.68f), new Vector3(0.28f, 0.36f, 0.28f), color);
                            break;
                        case "band":
                            Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.26f, -0.03f), new Vector3(1.1f, 0.05f, 1.06f), color);
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.3f, 0.5f), Vector3.one * 0.15f, trim);
                            break;
                        case "brim":
                            Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, -0.05f), new Vector3(1.55f, 0.03f, 1.5f), color);
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.34f, -0.05f), new Vector3(0.92f, 0.5f, 0.9f), color);
                            Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.36f, -0.05f), new Vector3(0.94f, 0.035f, 0.92f), trim);
                            break;
                        case "feather":
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.32f, -0.06f), new Vector3(1.04f, 0.5f, 1.02f), color);
                            Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.27f, 0.01f), new Vector3(1.24f, 0.025f, 1.3f), color);
                            Add(_head, PrimitiveType.Sphere, new Vector3(0.45f, 0.6f, -0.16f), new Vector3(0.09f, 0.46f, 0.18f), trim);
                            Tilt(-35f, 0f, -20f);
                            break;
                        default:
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.27f, -0.05f), new Vector3(1.1f, 0.62f, 1.06f), color);
                            Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, -0.05f), new Vector3(1.11f, 0.035f, 1.07f), trim);
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.22f, 0.46f), new Vector3(0.56f, 0.09f, 0.3f), trim);
                            Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.59f, -0.05f), Vector3.one * 0.13f, trim);
                            break;
                    }
                    break;
                case "CLOTHES":
                    Add(root, PrimitiveType.Capsule, new Vector3(0f, -0.18f, 0f), new Vector3(0.56f, 0.28f, 0.46f), color);
                    Add(root, PrimitiveType.Cube, new Vector3(0f, -0.18f, 0.228f), new Vector3(0.045f, 0.3f, 0.02f), trim);
                    Add(root, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.03f, 0.39f), trim);
                    foreach (var arm in new[] { _armL, _armR })
                        Add(arm, PrimitiveType.Capsule, new Vector3(0f, -0.17f, 0f), new Vector3(0.22f, 0.2f, 0.22f), color);
                    if (look == "armor")
                    {
                        Add(root, PrimitiveType.Sphere, new Vector3(0f, -0.13f, 0.2f), new Vector3(0.34f, 0.24f, 0.1f), trim);
                        foreach (var arm in new[] { _armL, _armR })
                            Add(arm, PrimitiveType.Sphere, new Vector3(0f, -0.04f, 0f), new Vector3(0.31f, 0.2f, 0.31f), trim);
                    }
                    break;
                case "PANTS":
                    Add(root, PrimitiveType.Sphere, new Vector3(0f, -0.42f, 0f), new Vector3(0.53f, 0.24f, 0.43f), color);
                    foreach (var leg in new[] { _legL, _legR })
                    {
                        Add(leg, PrimitiveType.Capsule, new Vector3(0f, -0.2f, 0f), new Vector3(0.27f, 0.23f, 0.29f), color);
                        Add(leg, PrimitiveType.Cylinder, new Vector3(0f, -0.36f, 0f), new Vector3(0.28f, 0.025f, 0.3f), trim);
                    }
                    if (look == "skirt")
                    {
                        Add(root, PrimitiveType.Cylinder, new Vector3(0f, -0.48f, 0f), new Vector3(0.62f, 0.09f, 0.52f), color);
                        Add(root, PrimitiveType.Cylinder, new Vector3(0f, -0.57f, 0f), new Vector3(0.64f, 0.02f, 0.54f), trim);
                    }
                    break;
                case "SHOES":
                    foreach (var leg in new[] { _legL, _legR })
                    {
                        bool sandal = look == "sandal";
                        Add(leg, PrimitiveType.Sphere, new Vector3(0f, sandal ? -0.54f : -0.49f, 0.06f),
                            new Vector3(0.34f, sandal ? 0.09f : 0.2f, 0.44f), color);
                        Add(leg, PrimitiveType.Cylinder, new Vector3(0f, sandal ? -0.47f : -0.41f, 0f), new Vector3(0.28f, 0.03f, 0.29f), trim);
                        if (look == "boots")
                        {
                            Add(leg, PrimitiveType.Cylinder, new Vector3(0f, -0.36f, 0f), new Vector3(0.29f, 0.1f, 0.3f), color);
                            Add(leg, PrimitiveType.Cylinder, new Vector3(0f, -0.26f, 0f), new Vector3(0.31f, 0.025f, 0.32f), trim);
                        }
                    }
                    break;
                case "GLOVES":
                    foreach (var arm in new[] { _armL, _armR })
                    {
                        Add(arm, PrimitiveType.Sphere, HandPos, Vector3.one * 0.26f, color);
                        Add(arm, PrimitiveType.Cylinder, HandPos + new Vector3(0f, 0.11f, 0f), new Vector3(0.22f, 0.035f, 0.22f), trim);
                    }
                    if (look == "gauntlet")
                        foreach (var arm in new[] { _armL, _armR })
                            Add(arm, PrimitiveType.Cylinder, HandPos + new Vector3(0f, 0.17f, 0f), new Vector3(0.25f, 0.07f, 0.25f), color);
                    break;
                case "OVERALL":
                    Add(root, PrimitiveType.Capsule, new Vector3(0f, -0.2f, 0f), new Vector3(0.57f, 0.3f, 0.47f), color);
                    Add(root, PrimitiveType.Sphere, new Vector3(0f, -0.42f, 0f), new Vector3(0.62f, 0.3f, 0.5f), color);
                    Add(root, PrimitiveType.Cylinder, new Vector3(0f, -0.3f, 0f), new Vector3(0.57f, 0.035f, 0.48f), trim);
                    Add(root, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.03f, 0.39f), trim);
                    foreach (var arm in new[] { _armL, _armR })
                        Add(arm, PrimitiveType.Capsule, new Vector3(0f, -0.17f, 0f), new Vector3(0.22f, 0.2f, 0.22f), color);
                    foreach (var leg in new[] { _legL, _legR })
                    {
                        Add(leg, PrimitiveType.Capsule, new Vector3(0f, -0.2f, 0f), new Vector3(0.27f, 0.23f, 0.29f), color);
                        Add(leg, PrimitiveType.Cylinder, new Vector3(0f, -0.36f, 0f), new Vector3(0.28f, 0.025f, 0.3f), trim);
                    }
                    if (look == "robe")
                    {
                        Add(root, PrimitiveType.Cylinder, new Vector3(0f, -0.54f, 0f), new Vector3(0.66f, 0.16f, 0.55f), color);
                        Add(root, PrimitiveType.Cylinder, new Vector3(0f, -0.69f, 0f), new Vector3(0.68f, 0.022f, 0.57f), trim);
                    }
                    break;
                case "EARRING":
                    foreach (int side in new[] { -1, 1 })
                    {
                        Add(_head, PrimitiveType.Sphere, new Vector3(side * 0.55f, -0.27f, 0.06f), Vector3.one * 0.09f, color);
                        var drop = new Vector3(side * 0.56f, -0.37f, 0.06f);
                        if (look == "ring")
                        {
                            Add(_head, PrimitiveType.Cylinder, drop, new Vector3(0.18f, 0.015f, 0.18f), color);
                            Tilt(0f, 0f, 90f);
                            Add(_head, PrimitiveType.Sphere, drop + new Vector3(side * 0.02f, -0.1f, 0f), Vector3.one * 0.06f, trim);
                        }
                        else if (look == "star")
                        {
                            foreach (float turn in new[] { 0f, 45f })
                            {
                                Add(_head, PrimitiveType.Cube, drop, new Vector3(0.05f, 0.13f, 0.13f), turn == 0f ? color : trim);
                                Tilt(turn, 0f, 0f);
                            }
                        }
                        else Add(_head, PrimitiveType.Sphere, drop, new Vector3(0.12f, 0.15f, 0.12f), trim);
                    }
                    break;
                case "SHIELD":
                {
                    // 왼손 앞에 세워 든 둥근 방패: 테두리, 판, 가운데 징
                    var turn = Quaternion.Euler(0f, -35f, 0f);
                    var at = HandPos + new Vector3(-0.06f, 0.08f, 0.14f);
                    void Disc(float out_, float size, float thick, Color c)
                    {
                        Add(_armL, PrimitiveType.Cylinder, at + turn * new Vector3(0f, 0f, out_), new Vector3(size, thick, size), c);
                        parts[parts.Count - 1].transform.localRotation = turn * Quaternion.Euler(90f, 0f, 0f);
                    }
                    if (look == "tall")
                    {
                        Add(_armL, PrimitiveType.Cube, at, new Vector3(0.44f, 0.58f, 0.04f), trim);
                        parts[parts.Count - 1].transform.localRotation = turn;
                        Add(_armL, PrimitiveType.Cube, at + turn * new Vector3(0f, 0f, 0.02f), new Vector3(0.34f, 0.48f, 0.04f), color);
                        parts[parts.Count - 1].transform.localRotation = turn;
                    }
                    else
                    {
                        float size = look == "small" ? 0.36f : 0.5f;
                        Disc(0f, size, 0.022f, trim);
                        Disc(0.02f, size * 0.78f, 0.022f, color);
                    }
                    Add(_armL, PrimitiveType.Sphere, at + turn * new Vector3(0f, 0f, 0.05f), Vector3.one * 0.12f, trim);
                    break;
                }
                case "CAPE":
                    if (look == "tank")
                    {
                        Add(root, PrimitiveType.Capsule, new Vector3(0f, -0.2f, -0.3f), new Vector3(0.3f, 0.24f, 0.3f), color);
                        Add(root, PrimitiveType.Cylinder, new Vector3(0f, 0.07f, -0.3f), new Vector3(0.12f, 0.04f, 0.12f), trim);
                        Add(root, PrimitiveType.Cylinder, new Vector3(0f, -0.2f, -0.3f), new Vector3(0.32f, 0.03f, 0.32f), trim);
                        break;
                    }
                    Add(root, PrimitiveType.Cube, new Vector3(0f, -0.26f, -0.27f), new Vector3(0.52f, 0.56f, 0.045f), color);
                    parts[parts.Count - 1].transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                    Add(root, PrimitiveType.Cube, new Vector3(0f, -0.52f, -0.338f), new Vector3(0.54f, 0.06f, 0.055f), trim);
                    parts[parts.Count - 1].transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                    Add(root, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, -0.03f), new Vector3(0.48f, 0.035f, 0.42f), trim);
                    break;
            }
            return parts;
        }

        /// <summary>모양이 바뀌면 깜빡임에 쓰는 목록을 다시 모은다.</summary>
        void RefreshRenderers()
        {
            _all = transform.Find("Model").GetComponentsInChildren<Renderer>();
            foreach (var r in _all) r.enabled = _shown;
        }

        void Awake()
        {
            var sh = Shader.Find("Fantasy/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            _mat = CartoonMaterial(sh);
            _flat = new Material(_mat);          // 눈·볼·광택은 외곽선 없이
            _flat.SetFloat("_OutlineWidth", 0f);
            _mpb = new MaterialPropertyBlock();
            Build();
            _lastPos = transform.position;
        }

        /// <summary>캐릭터·몬스터용 재질: 외곽선이 있고, 그늘이 옅고 따뜻하다.</summary>
        public static Material CartoonMaterial(Shader shader)
        {
            var m = new Material(shader);
            m.SetFloat("_OutlineWidth", 0.022f);
            m.SetFloat("_Rim", 0.34f);
            m.SetFloat("_ShadowStrength", 0.15f);
            m.SetColor("_ShadeColor", new Color(0.87f, 0.75f, 0.83f));
            m.SetFloat("_Threshold", -0.15f);
            return m;
        }

        void Build()
        {
            var root = new GameObject("Model").transform;
            root.SetParent(transform, false);

            var outfit = new System.Collections.Generic.List<Renderer>();
            // 다리(짧고 둥글게, 엉덩이 높이 -0.42 에서 회전)
            var pants = new Color(0.38f, 0.48f, 0.82f);
            _legL = Limb(root, "Leg_L", new Vector3(-0.14f, -0.42f, 0), new Vector3(0.22f, 0.46f, 0.24f), pants);
            _legR = Limb(root, "Leg_R", new Vector3(0.14f, -0.42f, 0), new Vector3(0.22f, 0.46f, 0.24f), pants);
            Part(_legL, PrimitiveType.Sphere, "Boot", new Vector3(0, -0.49f, 0.05f), new Vector3(0.29f, 0.18f, 0.38f), Boot);
            Part(_legR, PrimitiveType.Sphere, "Boot", new Vector3(0, -0.49f, 0.05f), new Vector3(0.29f, 0.18f, 0.38f), Boot);

            // 몸통(작고 둥글게)
            outfit.Add(Part(root, PrimitiveType.Capsule, "Torso", new Vector3(0, -0.18f, 0), new Vector3(0.5f, 0.27f, 0.4f), Color.white));
            Part(root, PrimitiveType.Cylinder, "Belt", new Vector3(0, -0.34f, 0), new Vector3(0.55f, 0.035f, 0.46f), Dark);
            Part(root, PrimitiveType.Sphere, "BeltBuckle_Front", new Vector3(0, -0.34f, 0.235f), new Vector3(0.14f, 0.11f, 0.05f), new Color(1f, 0.85f, 0.3f));

            // 팔(어깨 높이 -0.02)
            _armL = Limb(root, "Arm_L", new Vector3(-0.29f, -0.02f, 0), new Vector3(0.17f, 0.42f, 0.17f), Color.white);
            _armR = Limb(root, "Arm_R", new Vector3(0.29f, -0.02f, 0), new Vector3(0.17f, 0.42f, 0.17f), Color.white);
            outfit.Add(_armL.GetComponentInChildren<Renderer>());
            outfit.Add(_armR.GetComponentInChildren<Renderer>());
            Part(_armL, PrimitiveType.Sphere, "Hand", HandPos, Vector3.one * 0.19f, Skin);
            Part(_armR, PrimitiveType.Sphere, "Hand", HandPos, Vector3.one * 0.19f, Skin);
            _armL.localRotation = Quaternion.Euler(0, 0, -ArmSpread);
            _armR.localRotation = Quaternion.Euler(0, 0, ArmSpread);

            // 머리(몸보다 크게)
            var head = new GameObject("Head").transform;
            head.SetParent(root, false); head.localPosition = new Vector3(0, HeadY, 0);
            head.localScale = Vector3.one * 1.1f;
            _head = head;
            Part(head, PrimitiveType.Sphere, "Face", Vector3.zero, new Vector3(1f, 0.93f, 0.92f), Skin);
            Part(head, PrimitiveType.Sphere, "Hair_Top", new Vector3(0, 0.2f, -0.08f), new Vector3(1.07f, 0.72f, 1f), Hair);
            Part(head, PrimitiveType.Sphere, "Hair_Back", new Vector3(0, -0.02f, -0.17f), new Vector3(1.04f, 0.9f, 0.7f), Hair);
            // 앞머리: 끝이 비스듬히 흘러내리는 가닥 다섯 개. 가운데 가닥은 밝게 해서 결이 보이게 한다.
            var hairLight = Color.Lerp(Hair, new Color(1f, 0.72f, 0.4f), 0.28f);
            var hairDeep = Color.Lerp(Hair, Dark, 0.22f);
            var bangs = new[] { (x: -0.34f, y: 0.22f, z: 0.31f, tilt: -28f), (x: -0.18f, y: 0.26f, z: 0.38f, tilt: -34f),
                                (x: 0.01f, y: 0.28f, z: 0.4f, tilt: -40f), (x: 0.2f, y: 0.26f, z: 0.37f, tilt: 36f), (x: 0.34f, y: 0.21f, z: 0.3f, tilt: 26f) };
            for (int i = 0; i < bangs.Length; i++)
            {
                var b = bangs[i];
                Flat(head, "Bang", new Vector3(b.x, b.y, b.z), new Vector3(0.15f, 0.29f, 0.13f), i % 2 == 0 ? hairLight : Hair)
                    .transform.localRotation = Quaternion.Euler(-18f, 0f, b.tilt);
            }
            // 뒤통수 아래로 뻗친 끝자락
            for (int i = -2; i <= 2; i++)
                Part(head, PrimitiveType.Sphere, "Nape", new Vector3(i * 0.17f, -0.32f + Mathf.Abs(i) * 0.04f, -0.3f), new Vector3(0.2f, 0.34f, 0.2f), hairDeep)
                    .transform.localRotation = Quaternion.Euler(24f, 0f, i * 16f);
            Part(head, PrimitiveType.Sphere, "Tuft", new Vector3(0.08f, 0.57f, -0.02f), new Vector3(0.12f, 0.24f, 0.12f), Hair).transform.localRotation = Quaternion.Euler(0, 0, -35f);
            var white = Color.white;
            var iris = new Color(0.16f, 0.62f, 0.55f);
            var irisLight = new Color(0.55f, 0.93f, 0.72f);
            var shine = Color.Lerp(Hair, white, 0.45f);
            foreach (int side in new[] { -1, 1 })
            {
                string s = side < 0 ? "_L" : "_R";
                float x = side * 0.2f;
                Part(head, PrimitiveType.Sphere, "SideLock" + s, new Vector3(side * 0.44f, 0.03f, 0.13f), new Vector3(0.15f, 0.42f, 0.18f), Hair)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, side * 9f);
                Part(head, PrimitiveType.Sphere, "Ear" + s, new Vector3(side * 0.49f, -0.13f, -0.03f), new Vector3(0.11f, 0.2f, 0.15f), Skin);
                Flat(head, "EarInner" + s, new Vector3(side * 0.538f, -0.135f, -0.02f), new Vector3(0.035f, 0.1f, 0.075f), Color.Lerp(Skin, new Color(0.9f, 0.45f, 0.45f), 0.45f));
                // 윗눈꺼풀 선
                Flat(head, "Lash" + s, new Vector3(x, 0.082f, 0.442f), new Vector3(0.23f, 0.032f, 0.045f), Dark).transform.localRotation = Quaternion.Euler(0f, side * 14f, side * -7f);
                Flat(head, "Eye" + s, new Vector3(x, -0.05f, 0.415f), new Vector3(0.23f, 0.32f, 0.08f), Dark);
                Flat(head, "Iris" + s, new Vector3(x, -0.1f, 0.44f), new Vector3(0.175f, 0.2f, 0.06f), iris);
                Flat(head, "IrisLight" + s, new Vector3(x, -0.145f, 0.457f), new Vector3(0.12f, 0.085f, 0.045f), irisLight);
                Flat(head, "Glint" + s, new Vector3(x + 0.045f, 0.04f, 0.465f), new Vector3(0.095f, 0.115f, 0.03f), white);
                Flat(head, "GlintSmall" + s, new Vector3(x - 0.05f, -0.13f, 0.48f), new Vector3(0.042f, 0.042f, 0.02f), white);
                Flat(head, "Brow" + s, new Vector3(x, 0.178f, 0.43f), new Vector3(0.13f, 0.022f, 0.03f), Color.Lerp(Hair, Dark, 0.3f));
                Flat(head, "Cheek" + s, new Vector3(side * 0.33f, -0.22f, 0.32f), new Vector3(0.16f, 0.085f, 0.05f), new Color(1f, 0.58f, 0.66f));
            }
            Flat(head, "Mouth", new Vector3(0, -0.26f, 0.405f), new Vector3(0.1f, 0.055f, 0.04f), new Color(0.82f, 0.3f, 0.34f));
            // 머리카락 윤기와 목깃
            Flat(head, "HairShine", new Vector3(-0.22f, 0.47f, 0.22f), new Vector3(0.3f, 0.08f, 0.12f), shine).transform.localRotation = Quaternion.Euler(-30f, 0f, 24f);
            Flat(head, "HairShine2", new Vector3(0.04f, 0.525f, 0.19f), new Vector3(0.09f, 0.05f, 0.08f), shine);
            foreach (int side in new[] { -1, 1 })
                Part(root, PrimitiveType.Sphere, "Collar", new Vector3(side * 0.09f, 0.03f, 0.17f), new Vector3(0.19f, 0.09f, 0.1f), white).transform.localRotation = Quaternion.Euler(0, 0, side * 22f);

            // 옷 마무리: 목, 앞섶, 밑단, 어깨 봉긋, 소맷동, 엄지, 바짓단, 신발 밑창과 발목띠
            var cloth = new Color(0.97f, 0.94f, 0.86f);
            var sole = new Color(0.93f, 0.86f, 0.72f);
            Part(root, PrimitiveType.Cylinder, "Neck", new Vector3(0, 0.06f, 0), new Vector3(0.19f, 0.06f, 0.18f), Skin);
            Flat(root, "Placket", new Vector3(0, -0.13f, 0.188f), new Vector3(0.13f, 0.34f, 0.045f), cloth);
            for (int i = 0; i < 3; i++)
                Flat(root, "Button", new Vector3(0, -0.06f - i * 0.08f, 0.213f), Vector3.one * 0.032f, new Color(1f, 0.82f, 0.3f));
            Part(root, PrimitiveType.Cylinder, "Hem", new Vector3(0, -0.385f, 0), new Vector3(0.5f, 0.022f, 0.41f), cloth);
            foreach (var arm in new[] { _armL, _armR })
            {
                outfit.Add(Part(arm, PrimitiveType.Sphere, "Shoulder", new Vector3(0, -0.06f, 0), new Vector3(0.205f, 0.19f, 0.205f), Color.white));
                Part(arm, PrimitiveType.Cylinder, "Cuff", new Vector3(0, -0.345f, 0), new Vector3(0.19f, 0.028f, 0.19f), cloth);
                Part(arm, PrimitiveType.Sphere, "Thumb", HandPos + new Vector3(0, 0.02f, 0.085f), Vector3.one * 0.085f, Skin);
            }
            foreach (var leg in new[] { _legL, _legR })
            {
                Part(leg, PrimitiveType.Cylinder, "PantsCuff", new Vector3(0, -0.385f, 0), new Vector3(0.245f, 0.025f, 0.265f), Color.Lerp(pants, Dark, 0.35f));
                Part(leg, PrimitiveType.Cylinder, "BootTop", new Vector3(0, -0.425f, 0), new Vector3(0.265f, 0.035f, 0.285f), Color.Lerp(Boot, sole, 0.25f));
                Part(leg, PrimitiveType.Sphere, "Sole", new Vector3(0, -0.545f, 0.055f), new Vector3(0.3f, 0.07f, 0.39f), sole);
            }

            _outfit = outfit.ToArray();
            _all = root.GetComponentsInChildren<Renderer>();
            _stats = GetComponent<PlayerStats>();
            Apply(new Color(0.9f, 0.45f, 0.25f));
        }

        /// <summary>옷(몸통·팔) 색을 바꾼다. 직업 색을 쓴다.</summary>
        public void Apply(Color outfitColor)
        {
            foreach (var r in _outfit)
            {
                if (r == null) continue;
                _mpb.SetColor("_BaseColor", outfitColor);
                r.SetPropertyBlock(_mpb);
            }
        }

        /// <summary>아대를 끼고 던질 때 동작 전체 시간과, 그중 표창이 손을 떠나는 시점(초).</summary>
        public const float ThrowDuration = 0.36f, ThrowRelease = 0.2f;
        bool _swing, _stab, _pointing;

        /// <summary>한 번 찌르는 데 걸리는 시간(초).</summary>
        public const float StabPulse = 0.17f;
        /// <summary>n 번째(0부터) 찌르기가 닿는 시점(초).</summary>
        public static float StabTime(int n) => (n + 0.6f) * StabPulse;
        int _stabs = 2;

        /// <summary>공격 동작: 오른팔을 위로 들었다 내려친다. 아대를 끼면 머리 위로 크게 젖혔다가 던진다.</summary>
        public void PlayAttack() { _attackT = 0f; _swing = false; _stab = false; }

        /// <summary>아대를 낀 채 붙은 적을 칠 때처럼, 젖히지 않고 바로 휘두른다.</summary>
        public void PlaySwing() { _attackT = 0f; _swing = true; _stab = false; }

        /// <summary>단검을 앞으로 count 번 뻗어 찌른다.</summary>
        public void PlayStab(int count = 2) { _attackT = 0f; _swing = false; _stab = true; _stabs = Mathf.Max(1, count); }

        void Update()
        {
            Vector3 d = transform.position - _lastPos; d.y = 0; _lastPos = transform.position;
            float speed = Time.deltaTime > 0 ? d.magnitude / Time.deltaTime : 0f;
            _walk = Mathf.MoveTowards(_walk, speed > 0.3f ? 1f : 0f, Time.deltaTime * 8f);
            _phase += speed * 1.6f * Time.deltaTime;
            float swing = Mathf.Sin(_phase * Mathf.PI) * 40f * _walk;

            // 걸을 때는 통통 튀고, 서 있을 때는 머리가 살짝 들썩인다.
            var body = _legL.parent;
            // 높이만 바꾼다. 옆 위치는 유령(PlayerGhost)이 정한다.
            var at = body.localPosition;
            at.y = Mathf.Abs(Mathf.Sin(_phase * Mathf.PI)) * 0.07f * _walk;
            body.localPosition = at;
            _head.localPosition = new Vector3(0f, HeadY + Mathf.Sin(Time.time * 3f) * 0.012f * (1f - _walk), 0f);

            _legL.localRotation = Quaternion.Euler(swing, 0, 0);
            _legR.localRotation = Quaternion.Euler(-swing, 0, 0);
            _armL.localRotation = Quaternion.Euler(-swing, 0, -ArmSpread);

            float armR = swing, spreadR = ArmSpread, reach = 0f, lunge = 0f, stretch = 1f;
            bool pointing = false;
            if (_attackT < 1f)
            {
                bool throwing = WeaponKind == "claw" && !_swing;
                _attackT += Time.deltaTime / (_stab ? StabPulse * _stabs : throwing ? ThrowDuration : 0.25f);
                if (_stab)
                {
                    // 한 번 찌를 때마다 팔을 몸 뒤로 당겼다가(u 0~0.4) 어깨째 앞으로 길게 뻗는다(0.4~0.6).
                    float t = Mathf.Clamp01(_attackT), u = t >= 1f ? 1f : Mathf.Repeat(t * _stabs, 1f);
                    float pull = Mathf.SmoothStep(0f, 1f, u / 0.4f), push = Mathf.SmoothStep(0f, 1f, (u - 0.4f) / 0.2f);
                    bool first = t * _stabs < 1f;
                    lunge = Mathf.Lerp(Mathf.Lerp(first ? 0f : 0.42f, -0.16f, pull), 0.42f, push);
                    armR = Mathf.Lerp(Mathf.Lerp(first ? 0f : -92f, 40f, pull), -92f, push);
                    stretch = Mathf.Lerp(Mathf.Lerp(first ? 1f : 1.5f, 1f, pull), 1.5f, push);
                    spreadR = 8f; pointing = true;
                }
                else if (WeaponKind == "bow" || WeaponKind == "crossbow")
                {
                    // 두 팔을 앞으로 뻗어 활을 세워 겨눈다.
                    armR = -90f;
                    _armL.localRotation = Quaternion.Euler(-80f, 0, 0);       // 겨눌 때는 팔을 모은다
                }
                else if (throwing)
                {
                    // 팔을 머리 위로 젖힌 뒤(-188도) 앞으로 뿌린다.
                    float t = Mathf.Clamp01(_attackT);
                    float back = Mathf.SmoothStep(0f, 1f, t / 0.4f), fling = Mathf.SmoothStep(0f, 1f, (t - 0.42f) / 0.3f);
                    armR = Mathf.Lerp(Mathf.Lerp(0f, -188f, back), -45f, fling);
                    spreadR = Mathf.Lerp(Mathf.Lerp(ArmSpread, 38f, back), ArmSpread, fling);
                    reach = back * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.62f) / 0.3f));
                }
                else armR = Mathf.Lerp(-150f, 20f, Mathf.Clamp01(_attackT));   // 위로 든 팔이 앞으로 내려옴
            }
            bool aiming = _attackT < 1f && (WeaponKind == "bow" || WeaponKind == "crossbow");
            _armR.localRotation = Quaternion.Euler(armR, 0, aiming ? 0f : spreadR);
            ReachUp(reach);
            _armR.localPosition += new Vector3(0f, 0f, lunge);
            if (pointing)
            {
                _armR.localScale = new Vector3(1f, stretch, 1f);
                var hand = _armR.Find("Hand");
                if (hand != null) hand.localScale = new Vector3(0.19f, 0.19f / stretch, 0.19f);
            }
            // 찌를 때는 칼끝이 팔과 같은 방향(앞)을 본다. 끝나면 원래 쥔 각도로 돌린다.
            if (Weapon != null && (pointing || _pointing))
            {
                Weapon.localRotation = Quaternion.Euler(pointing ? -armR : 15f, 0f, 0f);
                Weapon.localScale = new Vector3(1f, 1f, pointing ? 1f / stretch : 1f);   // 늘인 팔을 따라 칼이 길어지지 않게
            }
            _pointing = pointing;

            // 옆에서 볼 때는 플레이어를 카메라 쪽으로 조금 돌려 얼굴이 보이게 한다.
            // 1인칭에서는 눈이 보는 방향과 몸이 같아야 하므로 돌리지 않는다.
            if (_stats != null && PlayerController.SideScroll)
                _legL.parent.rotation = FollowCamera.FirstPerson ? transform.rotation
                    : Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 180f, 0f), FaceCamera);

            // 무적 중에는 깜빡인다.
            bool show = _stats == null || !_stats.Invincible || ((int)(Time.time * 12f) % 2 == 0);
            if (show != _shown)
            {
                _shown = show;
                foreach (var r in _all) if (r != null) r.enabled = show;
            }
        }

        // 머리가 커서 짧은 팔로는 머리 위에 닿지 않는다. 젖히는 동안 어깨를 올리고 팔을 늘인다(k 0~1).
        void ReachUp(float k)
        {
            _armR.localPosition = Vector3.Lerp(new Vector3(0.29f, -0.02f, 0f), new Vector3(0.5f, 0.34f, 0f), k);
            float stretch = 1f + 1.1f * k;
            _armR.localScale = new Vector3(1f, stretch, 1f);
            // 손과 무기는 늘어나 보이지 않게 되돌린다.
            var hand = _armR.Find("Hand");
            if (hand != null) hand.localScale = new Vector3(0.19f, 0.19f / stretch, 0.19f);
            if (Weapon != null && Weapon.parent == _armR && WeaponKind == "claw") Weapon.localScale = new Vector3(1f, 1f / stretch, 1f);
        }

        // ── 도형 생성 도우미 ──
        Transform Limb(Transform parent, string name, Vector3 pivot, Vector3 size, Color c)
        {
            var p = new GameObject(name).transform;
            p.SetParent(parent, false); p.localPosition = pivot;
            // 캡슐의 기본 높이는 2 다.
            Part(p, PrimitiveType.Capsule, "Mesh", new Vector3(0, -size.y / 2f, 0), new Vector3(size.x, size.y / 2f, size.z), c);
            return p;
        }

        Renderer Flat(Transform parent, string name, Vector3 pos, Vector3 scale, Color c)
        {
            var r = Part(parent, PrimitiveType.Sphere, name, pos, scale, c);
            r.sharedMaterial = _flat;
            return r;
        }

        Renderer Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color c)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = _mat;
            var mpb = new MaterialPropertyBlock(); mpb.SetColor("_BaseColor", c); r.SetPropertyBlock(mpb);
            return r;
        }
    }
}

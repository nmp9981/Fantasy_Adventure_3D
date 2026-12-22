using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>
    /// 도형으로 만든 3등신 사람 모양. 앞(+Z)에는 눈·입·허리띠 버클, 뒤에는 뒷머리가 있어 앞뒤를 구분할 수 있다.
    /// 이동하면 팔다리가 흔들리고, PlayAttack() 으로 오른팔을 휘두른다(활을 들면 겨눈다). 발바닥은 로컬 y=-1(CharacterController 높이 2 기준).
    /// </summary>
    public class HumanoidModel : MonoBehaviour
    {
        static readonly Color Skin = new Color(1f, 0.82f, 0.68f);
        static readonly Color Hair = new Color(0.45f, 0.27f, 0.15f);
        static readonly Color Dark = new Color(0.12f, 0.1f, 0.12f);
        static readonly Color Boot = new Color(0.35f, 0.22f, 0.15f);

        Transform _armL, _armR, _legL, _legR, _head;
        Renderer[] _outfit = new Renderer[0], _all = new Renderer[0];
        PlayerStats _stats; bool _shown = true;
        Material _mat;
        MaterialPropertyBlock _mpb;
        Vector3 _lastPos; float _phase, _walk, _attackT = 1f;

        public Transform Head => _head;

        /// <summary>지금 오른손에 든 무기. 없으면 null.</summary>
        public Transform Weapon { get; private set; }
        /// <summary>지금 든 무기 종류(sword, wand, bow, claw). 없으면 null.</summary>
        public string WeaponKind { get; private set; }

        static readonly Vector3 HandPos = new Vector3(0, -0.57f, 0);

        /// <summary>오른손 무기를 바꾼다. kind 가 비었거나 모르는 종류면 맨손이 된다.</summary>
        public void Equip(string kind)
        {
            if (Weapon != null && kind == WeaponKind) return;
            if (Weapon != null) DestroyImmediate(Weapon.gameObject);
            Weapon = WeaponModel.Build(kind, _armR, _mat);
            WeaponKind = Weapon != null ? kind : null;
            if (Weapon != null)
            {
                Weapon.localPosition = HandPos;
                // 검·완드는 끝을 살짝 아래로 내려 든다. 활은 눕혀 들고, 아대는 팔을 감싸므로 돌리지 않는다.
                if (kind != "bow" && kind != "claw") Weapon.localRotation = Quaternion.Euler(15f, 0f, 0f);
            }
            RefreshRenderers();
        }

        /// <summary>지금 몸에 보이는 방어구. 키는 부위 이름(CAP, CLOTHES, PANTS, SHOES, GLOVES).</summary>
        public IReadOnlyDictionary<string, List<GameObject>> Worn => _worn;
        readonly Dictionary<string, List<GameObject>> _worn = new Dictionary<string, List<GameObject>>();
        readonly Dictionary<string, string> _wornId = new Dictionary<string, string>();
        static readonly string[] ArmorSlots = { "CAP", "CLOTHES", "PANTS", "SHOES", "GLOVES" };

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
                if (item != null) _worn[slot] = BuildArmor(slot, ParseColor(item.color), ParseColor(item.trim));
            }
            RefreshRenderers();
        }

        static Color ParseColor(string html) => ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.gray;

        // 몸의 도형보다 조금 크게 덧씌운다. 팔다리에 붙인 것은 함께 움직인다.
        List<GameObject> BuildArmor(string slot, Color color, Color trim)
        {
            var parts = new List<GameObject>();
            var root = transform.Find("Model");
            void Add(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color c)
                => parts.Add(Part(parent, type, "Armor_" + slot, pos, scale, c).gameObject);
            switch (slot)
            {
                case "CAP":
                    Add(_head, PrimitiveType.Sphere, new Vector3(0f, 0.22f, -0.02f), new Vector3(0.86f, 0.5f, 0.84f), color);
                    Add(_head, PrimitiveType.Cylinder, new Vector3(0f, 0.17f, -0.02f), new Vector3(0.87f, 0.035f, 0.85f), trim);
                    Add(_head, PrimitiveType.Cube, new Vector3(0f, 0.16f, 0.41f), new Vector3(0.46f, 0.05f, 0.2f), trim);
                    break;
                case "CLOTHES":
                    Add(root, PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.66f, 0.51f, 0.44f), color);
                    Add(root, PrimitiveType.Cube, new Vector3(0f, 0f, 0.225f), new Vector3(0.05f, 0.5f, 0.02f), trim);
                    Add(root, PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.07f, 0.46f), trim);
                    foreach (var arm in new[] { _armL, _armR })
                        Add(arm, PrimitiveType.Cube, new Vector3(0f, -0.235f, 0f), new Vector3(0.21f, 0.48f, 0.21f), color);
                    break;
                case "PANTS":
                    foreach (var leg in new[] { _legL, _legR })
                    {
                        Add(leg, PrimitiveType.Cube, new Vector3(0f, -0.27f, 0f), new Vector3(0.25f, 0.52f, 0.29f), color);
                        Add(leg, PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), new Vector3(0.265f, 0.06f, 0.305f), trim);
                    }
                    break;
                case "SHOES":
                    foreach (var leg in new[] { _legL, _legR })
                    {
                        Add(leg, PrimitiveType.Cube, new Vector3(0f, -0.58f, 0.05f), new Vector3(0.29f, 0.17f, 0.4f), color);
                        Add(leg, PrimitiveType.Cube, new Vector3(0f, -0.49f, 0f), new Vector3(0.28f, 0.05f, 0.32f), trim);
                    }
                    break;
                case "GLOVES":
                    foreach (var arm in new[] { _armL, _armR })
                    {
                        Add(arm, PrimitiveType.Sphere, HandPos, Vector3.one * 0.24f, color);
                        Add(arm, PrimitiveType.Cylinder, HandPos + new Vector3(0f, 0.11f, 0f), new Vector3(0.23f, 0.045f, 0.23f), trim);
                    }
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
            _mat = new Material(sh);
            _mpb = new MaterialPropertyBlock();
            Build();
            _lastPos = transform.position;
        }

        void Build()
        {
            var root = new GameObject("Model").transform;
            root.SetParent(transform, false);

            var outfit = new System.Collections.Generic.List<Renderer>();
            // 다리(엉덩이 높이 -0.35 에서 회전)
            _legL = Limb(root, "Leg_L", new Vector3(-0.17f, -0.35f, 0), new Vector3(0.22f, 0.65f, 0.26f), new Color(0.3f, 0.3f, 0.45f));
            _legR = Limb(root, "Leg_R", new Vector3(0.17f, -0.35f, 0), new Vector3(0.22f, 0.65f, 0.26f), new Color(0.3f, 0.3f, 0.45f));
            Part(_legL, PrimitiveType.Cube, "Boot", new Vector3(0, -0.6f, 0.03f), new Vector3(0.25f, 0.12f, 0.32f), Boot);
            Part(_legR, PrimitiveType.Cube, "Boot", new Vector3(0, -0.6f, 0.03f), new Vector3(0.25f, 0.12f, 0.32f), Boot);

            // 몸통
            outfit.Add(Part(root, PrimitiveType.Cube, "Torso", new Vector3(0, -0.05f, 0), new Vector3(0.62f, 0.6f, 0.4f), Color.white));
            Part(root, PrimitiveType.Cube, "Belt", new Vector3(0, -0.3f, 0), new Vector3(0.66f, 0.1f, 0.44f), Dark);
            Part(root, PrimitiveType.Cube, "BeltBuckle_Front", new Vector3(0, -0.3f, 0.23f), new Vector3(0.14f, 0.12f, 0.04f), new Color(1f, 0.85f, 0.3f));

            // 팔(어깨 높이 0.2)
            _armL = Limb(root, "Arm_L", new Vector3(-0.42f, 0.2f, 0), new Vector3(0.17f, 0.55f, 0.17f), Color.white);
            _armR = Limb(root, "Arm_R", new Vector3(0.42f, 0.2f, 0), new Vector3(0.17f, 0.55f, 0.17f), Color.white);
            outfit.Add(_armL.GetComponentInChildren<Renderer>());
            outfit.Add(_armR.GetComponentInChildren<Renderer>());
            Part(_armL, PrimitiveType.Sphere, "Hand", HandPos, Vector3.one * 0.18f, Skin);
            Part(_armR, PrimitiveType.Sphere, "Hand", HandPos, Vector3.one * 0.18f, Skin);

            // 머리(크게)
            var head = new GameObject("Head").transform;
            head.SetParent(root, false); head.localPosition = new Vector3(0, 0.58f, 0);
            _head = head;
            Part(head, PrimitiveType.Sphere, "Face", Vector3.zero, new Vector3(0.74f, 0.7f, 0.7f), Skin);
            Part(head, PrimitiveType.Sphere, "Hair_Top", new Vector3(0, 0.14f, -0.04f), new Vector3(0.8f, 0.58f, 0.78f), Hair);
            Part(head, PrimitiveType.Sphere, "Hair_Back", new Vector3(0, -0.02f, -0.16f), new Vector3(0.78f, 0.66f, 0.5f), Hair);
            Part(head, PrimitiveType.Sphere, "Eye_L", new Vector3(-0.17f, -0.02f, 0.32f), new Vector3(0.1f, 0.14f, 0.06f), Dark);
            Part(head, PrimitiveType.Sphere, "Eye_R", new Vector3(0.17f, -0.02f, 0.32f), new Vector3(0.1f, 0.14f, 0.06f), Dark);
            Part(head, PrimitiveType.Sphere, "Mouth", new Vector3(0, -0.16f, 0.33f), new Vector3(0.12f, 0.04f, 0.04f), new Color(0.7f, 0.3f, 0.3f));
            Part(head, PrimitiveType.Sphere, "Cheek_L", new Vector3(-0.26f, -0.1f, 0.28f), new Vector3(0.1f, 0.06f, 0.04f), new Color(1f, 0.6f, 0.6f));
            Part(head, PrimitiveType.Sphere, "Cheek_R", new Vector3(0.26f, -0.1f, 0.28f), new Vector3(0.1f, 0.06f, 0.04f), new Color(1f, 0.6f, 0.6f));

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

        /// <summary>공격 동작: 오른팔을 위로 들었다 내려친다.</summary>
        public void PlayAttack() => _attackT = 0f;

        void Update()
        {
            Vector3 d = transform.position - _lastPos; d.y = 0; _lastPos = transform.position;
            float speed = Time.deltaTime > 0 ? d.magnitude / Time.deltaTime : 0f;
            _walk = Mathf.MoveTowards(_walk, speed > 0.3f ? 1f : 0f, Time.deltaTime * 8f);
            _phase += speed * 1.6f * Time.deltaTime;
            float swing = Mathf.Sin(_phase * Mathf.PI) * 40f * _walk;

            _legL.localRotation = Quaternion.Euler(swing, 0, 0);
            _legR.localRotation = Quaternion.Euler(-swing, 0, 0);
            _armL.localRotation = Quaternion.Euler(-swing, 0, 0);

            float armR = swing;
            if (_attackT < 1f)
            {
                _attackT += Time.deltaTime / 0.25f;
                if (WeaponKind == "bow")
                {
                    // 두 팔을 앞으로 뻗어 활을 세워 겨눈다.
                    armR = -90f;
                    _armL.localRotation = Quaternion.Euler(-80f, 0, 0);
                }
                else armR = Mathf.Lerp(-150f, 20f, Mathf.Clamp01(_attackT));   // 위로 든 팔이 앞으로 내려옴
            }
            _armR.localRotation = Quaternion.Euler(armR, 0, 0);

            // 무적 중에는 깜빡인다.
            bool show = _stats == null || !_stats.Invincible || ((int)(Time.time * 12f) % 2 == 0);
            if (show != _shown)
            {
                _shown = show;
                foreach (var r in _all) if (r != null) r.enabled = show;
            }
        }

        // ── 도형 생성 도우미 ──
        Transform Limb(Transform parent, string name, Vector3 pivot, Vector3 size, Color c)
        {
            var p = new GameObject(name).transform;
            p.SetParent(parent, false); p.localPosition = pivot;
            Part(p, PrimitiveType.Cube, "Mesh", new Vector3(0, -size.y / 2f, 0), size, c);
            return p;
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

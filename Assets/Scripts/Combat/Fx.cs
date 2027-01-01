using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>공격 이펙트: 근접 베기 부채꼴, 폭발형 링, 투사체 꼬리. 코드로 만든 도형이라 별도 에셋이 없다.</summary>
    public static class Fx
    {
        static Material _mat;
        public static Material Mat
        {
            get
            {
                if (_mat == null)
                {
                    var sh = Shader.Find("Fantasy/FxUnlit") ?? Shader.Find("Sprites/Default");
                    _mat = new Material(sh);
                }
                return _mat;
            }
        }

        /// <summary>납작한 이펙트가 바라볼 방향. 3인칭 옆면 시점에서는 회전이 없다.</summary>
        public static Quaternion Facing =>
            Fantasy.Player.FollowCamera.FirstPerson && Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;

        /// <summary>화면 기준의 어긋남: x 는 오른쪽, y 는 위, z 는 화면 안쪽(음수면 카메라 쪽).</summary>
        public static Vector3 Offset(float x, float y, float z) =>
            Quaternion.Euler(0f, Facing.eulerAngles.y, 0f) * new Vector3(x, 0f, z) + Vector3.up * y;

        // 1인칭에서는 섬광과 베기가 눈앞에서 터져 화면을 덮으므로 줄인다.
        const float FirstPersonBurst = 0.4f, FirstPersonSlashAlpha = 0.3f;

        public static Color Parse(string hex) =>
            ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;

        /// <summary>전방 부채꼴 베기. forward 방향으로 휘둘러진다.</summary>
        // 근접 베기 이펙트의 가로(x,z) 크기 배율. 판정 범위(range)와는 별개이며, 높이는 이 값의 영향을 받지 않는다.
        // 이전 1.5 에서 70% 로 줄여 1.05.
        public const float VisualScale = 1.05f;
        /// <summary>베기 이펙트의 가운데 높이(캐릭터 중심 기준, m). 머리와 몸통이 만나는 높이다.</summary>
        public const float SlashHeight = 0.1f;

        /// <summary>레벨업: 금빛 빛기둥과 위로 올라가며 퍼지는 고리 2개. 플레이어를 따라다닌다.</summary>
        public static void LevelUp(Transform target)
        {
            var gold = new Color(1f, 0.85f, 0.3f);
            var root = new GameObject("FxLevelUp");
            root.transform.SetParent(target, false);
            root.transform.localPosition = new Vector3(0, -1f, 0);    // 발 높이

            Part(root.transform, PrimitiveType.Cylinder, gold * new Color(1, 1, 1, 0.55f), 0.9f,
                 new Vector3(1.6f, 0.05f, 1.6f), new Vector3(1.2f, 2.2f, 1.2f), 0f, 0.8f);   // 빛기둥(원기둥 높이=2*scale.y)
            for (int i = 0; i < 2; i++)
                Part(root.transform, PrimitiveType.Cylinder, gold, 0.8f,
                     new Vector3(0.8f, 0.03f, 0.8f), new Vector3(3.2f, 0.03f, 3.2f), 0.2f * i, 1.8f);
            Object.Destroy(root, 1.2f);
        }

        static void Part(Transform parent, PrimitiveType type, Color color, float dur,
                         Vector3 s0, Vector3 s1, float delay, float rise)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<FxRise>().Init(dur, delay, color, s0, s1, rise);
        }

        public static void Slash(Vector3 origin, Vector3 forward, float range, float height, Color color)
        {
            var go = new GameObject("FxSlash");
            go.transform.position = origin;       // 높이는 메시가 위아래 height/2 로 가진다
            go.transform.rotation = Quaternion.LookRotation(forward);
            go.AddComponent<MeshFilter>().sharedMesh = FanMesh(range * VisualScale, height / 3f, 140f, 14);   // 판정 높이를 3등분한 가운데만 그린다(판정은 그대로)
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float alpha = Fantasy.Player.FollowCamera.FirstPerson ? FirstPersonSlashAlpha : 1f;
            go.AddComponent<FxFade>().Init(0.22f, color, 0.85f, 1.05f, 70f, alpha);
        }

        /// <summary>커지면서 사라지는 구. 피격·시전 순간에 쓴다.</summary>
        public static void Burst(Vector3 pos, Color color, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "FxBurst";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (Fantasy.Player.FollowCamera.FirstPerson) size *= FirstPersonBurst;
            go.AddComponent<FxFade>().Init(0.25f, color, size * 0.4f, size, 0f);
        }

        /// <summary>손톱으로 할퀸 자국 3줄. 위에서 아래로 그어진 뒤 사라진다. mirror 면 반대 빗금.</summary>
        public static void Claw(Vector3 pos, Color color, bool mirror)
        {
            var root = new GameObject("FxClaw");
            // 옆에서 보는 카메라(+Z 방향)를 향한 평면에 그린다. 몬스터에 가리지 않게 앞으로 당긴다.
            root.transform.position = pos + Offset(0f, 0.25f, -0.7f);
            root.transform.rotation = Facing * Quaternion.Euler(0f, 0f, mirror ? 38f : -38f);
            var edge = color; edge.a = 1f;
            var core = Color.Lerp(edge, new Color(0.35f, 0.75f, 1f), 0.6f);
            for (int i = -1; i <= 1; i++)
            {
                float length = i == 0 ? 2.1f : 1.6f;
                ClawMark(root.transform, new Vector3(i * 0.42f, length / 2f, 0f), 0.3f, length, edge);
                ClawMark(root.transform, new Vector3(i * 0.42f, length / 2f - 0.08f, -0.02f), 0.13f, length - 0.2f, core);
            }
            Object.Destroy(root, 0.4f);
        }

        // 위끝(top)에서 아래로 자라는, 양끝이 뾰족한 자국 하나.
        static void ClawMark(Transform parent, Vector3 top, float width, float length, Color color)
        {
            var go = new GameObject("Mark");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = top;
            var v = new[] { Vector3.zero, new Vector3(-width / 2f, -length * 0.4f), new Vector3(width / 2f, -length * 0.4f), new Vector3(0f, -length) };
            var c = new[] { Color.white, Color.white, Color.white, Color.white };
            go.AddComponent<MeshFilter>().sharedMesh = new Mesh { vertices = v, colors = c, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<FxScratch>().Init(parent.name == "FxStab" ? 0.18f : 0.34f, color);
        }

        /// <summary>forward 방향으로 곧게 뻗는 찌르기 자국.</summary>
        public static void Stab(Vector3 from, Vector3 forward, Color color)
        {
            var root = new GameObject("FxStab");
            root.transform.position = from;
            // 자국은 아래(-Y)로 자란다. 1인칭에서는 눕혀야 위에서 내려다보인다.
            root.transform.rotation = Fantasy.Player.FollowCamera.FirstPerson
                ? Quaternion.LookRotation(Vector3.up, -forward)
                : Quaternion.FromToRotation(Vector3.down, forward);
            var edge = color; edge.a = 0.9f;
            ClawMark(root.transform, Vector3.zero, 0.42f, 1.5f, edge);
            ClawMark(root.transform, new Vector3(0f, -0.12f, -0.02f), 0.16f, 1.3f, Color.white);
            Object.Destroy(root, 0.4f);
        }

        /// <summary>투사체 꼬리.</summary>
        public static void Trail(GameObject go, Color color)
        {
            var t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = Mat;
            t.time = 0.25f; t.widthMultiplier = 0.55f; t.minVertexDistance = 0.05f;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            t.colorGradient = g;
        }

        /// <summary>바깥쪽이 진하고 안쪽이 옅은 초승달형 부채꼴. 앞쪽이 +Z.</summary>
        static Mesh FanMesh(float range, float height, float arcDeg, int seg)
        {
            // 한 각도마다 4점: 안쪽(가운데 높이), 바깥 가운데, 바깥 위, 바깥 아래.
            // 바깥 위·아래는 판정 높이(height)의 절반만큼 떨어져 있고 투명으로 끝난다.
            var v = new Vector3[(seg + 1) * 4]; var c = new Color[v.Length];
            var tri = new System.Collections.Generic.List<int>();
            // mid: 캐릭터 가운데에서 본 높이. 얼굴과 몸 사이에 온다.
            float inner = range * 0.45f, h = height * 0.5f, mid = SlashHeight;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(-arcDeg / 2f, arcDeg / 2f, i / (float)seg) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                int b = i * 4;
                v[b] = dir * inner + Vector3.up * mid;       c[b] = new Color(1, 1, 1, 0.1f);
                v[b + 1] = dir * range + Vector3.up * mid;   c[b + 1] = new Color(1, 1, 1, 0.95f);
                v[b + 2] = dir * range + Vector3.up * (mid + h); c[b + 2] = new Color(1, 1, 1, 0f);
                v[b + 3] = dir * range + Vector3.up * (mid - h); c[b + 3] = new Color(1, 1, 1, 0f);
                if (i < seg)
                {
                    int n = b + 4;
                    Quad(tri, b, b + 1, n, n + 1);          // 안쪽 → 바깥 가운데 (초승달)
                    Quad(tri, b + 1, b + 2, n + 1, n + 2);  // 가운데 → 위
                    Quad(tri, b + 1, b + 3, n + 1, n + 3);  // 가운데 → 아래
                }
            }
            return new Mesh { vertices = v, colors = c, triangles = tri.ToArray() };
        }

        static void Quad(System.Collections.Generic.List<int> t, int a0, int a1, int b0, int b1)
        {
            t.Add(a0); t.Add(a1); t.Add(b0);
            t.Add(b0); t.Add(a1); t.Add(b1);
        }
    }

    /// <summary>처음에 세로로 빠르게 그어지고, 뒤로 갈수록 투명해지는 할퀸 자국.</summary>
    public class FxScratch : MonoBehaviour
    {
        float _dur, _t; Color _color; Renderer _r; MaterialPropertyBlock _mpb;

        public void Init(float dur, Color color)
        {
            _dur = dur; _color = color;
            _r = GetComponent<Renderer>(); _mpb = new MaterialPropertyBlock();
            Apply(0f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            Apply(Mathf.Clamp01(_t / _dur));
        }

        void Apply(float k)
        {
            transform.localScale = new Vector3(1f, Mathf.Lerp(0.15f, 1f, k / 0.25f), 1f);
            var c = _color; c.a *= 1f - k * k * k;
            _mpb.SetColor("_Color", c); _r.SetPropertyBlock(_mpb);
        }
    }

    /// <summary>지연 뒤 위로 올라가며 크기가 변하고 투명해지는 이펙트 조각(레벨업용).</summary>
    public class FxRise : MonoBehaviour
    {
        float _dur, _delay, _t, _rise; Color _color; Vector3 _s0, _s1; Renderer _r; MaterialPropertyBlock _mpb;

        public void Init(float dur, float delay, Color color, Vector3 s0, Vector3 s1, float rise)
        {
            _dur = dur; _delay = delay; _color = color; _s0 = s0; _s1 = s1; _rise = rise;
            _r = GetComponent<Renderer>(); _mpb = new MaterialPropertyBlock();
            Apply(0f); _r.enabled = delay <= 0f;
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t < _delay) return;
            _r.enabled = true;
            float k = Mathf.Clamp01((_t - _delay) / _dur);
            Apply(k);
            if (k >= 1f) Destroy(gameObject);
        }

        void Apply(float k)
        {
            transform.localScale = Vector3.Lerp(_s0, _s1, k);
            // 원기둥은 높이의 절반이 scale.y 라서, 바닥이 발에 닿도록 그만큼 올린다
            transform.localPosition = new Vector3(0, transform.localScale.y + _rise * k, 0);
            var c = _color; c.a *= 1f - k * k;
            _mpb.SetColor("_Color", c); _r.SetPropertyBlock(_mpb);
        }
    }

    /// <summary>시간에 따라 크기를 키우고 투명해지다 사라지는 이펙트.</summary> 선택적으로 좌우로 휘두른다.</summary>
    public class FxFade : MonoBehaviour
    {
        float _dur, _t, _s0, _s1, _sweep, _alpha = 1f; Color _color; Renderer _r; MaterialPropertyBlock _mpb; Quaternion _baseRot;

        public void Init(float dur, Color color, float s0, float s1, float sweepDeg, float alpha = 1f)
        {
            _alpha = alpha; _dur = dur; _color = color; _s0 = s0; _s1 = s1; _sweep = sweepDeg;
            _r = GetComponent<Renderer>(); _mpb = new MaterialPropertyBlock(); _baseRot = transform.rotation;
            Apply(0f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t >= _dur) { Destroy(gameObject); return; }
            Apply(_t / _dur);
        }

        void Apply(float k)
        {
            float s = Mathf.Lerp(_s0, _s1, k);
            transform.localScale = _sweep > 0f ? new Vector3(s, 1f, s) : Vector3.one * s;
            if (_sweep > 0f)
                transform.rotation = _baseRot * Quaternion.Euler(0, Mathf.Lerp(-_sweep, _sweep, k), 0);
            var c = _color; c.a = (1f - k * k) * _alpha;
            _mpb.SetColor("_Color", c);
            _r.SetPropertyBlock(_mpb);
        }
    }
}

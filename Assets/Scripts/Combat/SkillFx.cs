using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>
    /// 2차 스킬의 이펙트. 모두 코드로 만든 납작한 도형이며, 옆에서 보는 카메라(+Z 방향)를 향한다.
    /// 이름(SkillData.fx)으로 날아가는 모습과 맞는 순간의 모습을 고른다.
    /// </summary>
    public static class SkillFx
    {
        const float Front = -0.7f;       // 몬스터·캐릭터에 가리지 않게 카메라 쪽으로 당기는 거리
        static Mesh _diamond, _disc, _ring, _cross, _shield, _arrow;
        static Material _solid;

        /// <summary>색이 또렷하게 보이는 알파 혼합 재질.</summary>
        public static Material Solid
        {
            get
            {
                if (_solid == null)
                {
                    _solid = new Material(Fx.Mat);
                    _solid.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                }
                return _solid;
            }
        }

        static Mesh Diamond => _diamond != null ? _diamond : _diamond = Poly(new Vector2(0, .5f), new Vector2(.22f, 0), new Vector2(0, -.5f), new Vector2(-.22f, 0));
        static Mesh Cross => _cross != null ? _cross : _cross = Cross2();
        static Mesh Disc => _disc != null ? _disc : _disc = Annulus(0f, .5f, 1f, 1f);
        static Mesh Ring => _ring != null ? _ring : _ring = Annulus(.38f, .5f, 0f, 1f);
        static Mesh Shield => _shield != null ? _shield : _shield = Poly(new Vector2(0, .5f), new Vector2(.42f, .32f), new Vector2(.34f, -.18f), new Vector2(0, -.5f), new Vector2(-.34f, -.18f), new Vector2(-.42f, .32f));
        static Mesh Arrow => _arrow != null ? _arrow : _arrow = Poly(new Vector2(0, .5f), new Vector2(.4f, .05f), new Vector2(.15f, .05f), new Vector2(.15f, -.5f), new Vector2(-.15f, -.5f), new Vector2(-.15f, .05f), new Vector2(-.4f, .05f));

        // 가운데 점에서 부채꼴로 잇는 납작한 다각형.
        static Mesh Poly(params Vector2[] p)
        {
            var v = new Vector3[p.Length + 1]; var c = new Color[v.Length]; var t = new List<int>();
            c[0] = Color.white;
            for (int i = 0; i < p.Length; i++)
            {
                v[i + 1] = p[i]; c[i + 1] = Color.white;
                t.Add(0); t.Add(i + 1); t.Add((i + 1) % p.Length + 1);
            }
            return new Mesh { vertices = v, colors = c, triangles = t.ToArray() };
        }

        static Mesh Cross2()
        {
            const float a = .17f, b = .5f;
            var v = new Vector3[] { new Vector3(-a, -b), new Vector3(a, -b), new Vector3(-a, b), new Vector3(a, b),
                                    new Vector3(-b, -a), new Vector3(b, -a), new Vector3(-b, a), new Vector3(b, a) };
            var c = new Color[v.Length]; for (int i = 0; i < c.Length; i++) c[i] = Color.white;
            return new Mesh { vertices = v, colors = c, triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 6, 5, 5, 6, 7 } };
        }

        static Mesh Annulus(float inner, float outer, float innerAlpha, float outerAlpha)
        {
            const int seg = 28;
            var v = new Vector3[(seg + 1) * 2]; var c = new Color[v.Length]; var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
                v[i * 2] = d * inner; v[i * 2 + 1] = d * outer;
                c[i * 2] = new Color(1, 1, 1, innerAlpha); c[i * 2 + 1] = new Color(1, 1, 1, outerAlpha);
                if (i == seg) continue;
                int n = i * 2;
                t.Add(n); t.Add(n + 1); t.Add(n + 2); t.Add(n + 2); t.Add(n + 1); t.Add(n + 3);
            }
            return new Mesh { vertices = v, colors = c, triangles = t.ToArray() };
        }

        static FxBit Bit(Mesh mesh, Vector3 pos, Color color, Vector3 size0, Vector3 size1, float life, Vector3 velocity = default,
                         float delay = 0f, float spin = 0f, float roll = 0f)
        {
            var go = new GameObject("FxBit");
            go.transform.position = pos;
            go.transform.rotation = Fx.Facing * Quaternion.Euler(0f, 0f, roll);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Solid;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var b = go.AddComponent<FxBit>();
            b.Init(color, size0, size1, life, velocity, delay, spin);
            return b;
        }

        static Vector3 One(float s) => new Vector3(s, s, s);
        static Color Fade(Color c, float a) { c.a = a; return c; }

        // 사방으로 튀는 조각.
        static void Spray(Mesh mesh, Vector3 pos, Color color, int count, float speed, float size, float life, float gravity = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value * 0.6f) * Mathf.PI * 2f / count;
                var v = Fx.Facing * new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.6f, 1.2f);
                Bit(mesh, pos, color, One(size), One(size * 0.3f), life, v, roll: a * Mathf.Rad2Deg - 90f).Gravity = gravity;
            }
        }

        // 바닥에 눕혀 퍼지는 고리.
        static void GroundRing(Vector3 feet, Color color, float from, float to, float life, float delay = 0f)
        {
            var b = Bit(Ring, feet, color, One(from), One(to), life, delay: delay);
            b.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // 1인칭에서는 눈앞에 보이도록 캐릭터 앞쪽을 가운데로 삼는다.
        static Vector3 Center(Transform who) =>
            who.position + (Fantasy.Player.FollowCamera.FirstPerson ? who.forward * 2.4f : Vector3.zero);

        /// <summary>버프: 발밑의 고리와 함께, 버프 종류를 나타내는 무늬가 떠오른다. 플레이어를 따라다닌다.</summary>
        public static void Buff(Transform who, string stat, Color color)
        {
            Vector3 feet = Center(who) + Vector3.down * 0.92f;
            GroundRing(feet, color, 0.6f, 2.8f, 0.55f);
            GroundRing(feet, color, 0.4f, 2.0f, 0.55f, 0.15f);
            Mesh mesh = stat == "guard" || stat == "defense" ? Shield : stat == "hp" ? Cross : stat == "speed" || stat == "booster" ? Diamond : Arrow;
            for (int i = 0; i < 9; i++)
            {
                float x = Mathf.Sin(i * 2.4f) * 0.85f, delay = i * 0.055f;
                var at = Center(who) + Fx.Offset(x, -0.7f + (i % 3) * 0.2f, Front);
                Bit(mesh, at, color, One(0.75f), One(0.45f), 0.6f, Vector3.up * 2.2f, delay).Follow(who);
                Bit(mesh, at + Fx.Offset(0, 0, -0.02f), Color.white, One(0.32f), One(0.16f), 0.6f, Vector3.up * 2.2f, delay).Follow(who);
            }
            if (stat == "guard" || stat == "defense")      // 앞을 가리는 큰 방패
                Bit(Shield, Center(who) + Fx.Offset(0, 0.1f, Front - 0.05f), Fade(color, 0.6f), One(1.4f), One(2.5f), 0.6f);
        }

        /// <summary>힐: 초록 십자가가 감싸며 올라간다.</summary>
        public static void Heal(Transform who, Color color)
        {
            Vector3 feet = Center(who) + Vector3.down * 0.92f;
            GroundRing(feet, color, 0.5f, 2.6f, 0.6f);
            Bit(Disc, Center(who) + Fx.Offset(0, 0.1f, Front + 0.3f), Fade(color, 0.4f), One(1f), One(2.6f), 0.5f);
            for (int i = 0; i < 10; i++)
            {
                var at = Center(who) + Fx.Offset(Mathf.Sin(i * 2.4f) * 0.8f, -0.6f + (i % 4) * 0.25f, Front);
                Bit(Cross, at, new Color(0.2f, 0.8f, 0.35f), One(0.7f), One(0.4f), 0.7f, Vector3.up * 1.6f, i * 0.05f).Follow(who);
                Bit(Cross, at + Fx.Offset(0, 0, -0.02f), Color.white, One(0.34f), One(0.18f), 0.7f, Vector3.up * 1.6f, i * 0.05f).Follow(who);
            }
        }

        /// <summary>위협: 바닥을 훑는 고리와, 겁먹은 적 머리 위의 아래 화살표.</summary>
        public static void Threaten(Transform who, float radius, Color color, List<Enemy> targets)
        {
            Vector3 feet = who.position + Vector3.down * 0.92f;
            for (int i = 0; i < 3; i++) GroundRing(feet, color, 0.5f, radius * 2f, 0.6f, i * 0.12f);
            foreach (var e in targets)
                for (int i = 0; i < 3; i++)
                    Bit(Arrow, e.transform.position + Fx.Offset((i - 1) * 0.45f, e.Radius + 1.1f, Front), color, One(0.75f), One(0.55f), 0.8f, Vector3.down * 0.9f, i * 0.08f, roll: 180f);
        }

        /// <summary>하늘에서 내리치는 벼락 한 줄기.</summary>
        public static void Lightning(Vector3 target, Color color)
        {
            var points = new List<Vector3> { target + Fx.Offset(0f, 5f, Front) };
            for (int i = 1; i <= 6; i++)
                points.Add(target + Fx.Offset(i == 6 ? 0f : (i % 2 == 0 ? 0.3f : -0.3f) * Random.Range(0.6f, 1.3f), 5f - i * 5f / 6f, Front));
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 a = points[i], b = points[i + 1], d = b - a;
                Vector3 flat = Quaternion.Inverse(Fx.Facing) * d;
                float roll = Mathf.Atan2(-flat.x, flat.y) * Mathf.Rad2Deg, length = d.magnitude * 1.25f + 0.15f;
                Bit(Diamond, (a + b) / 2f + Vector3.forward * 0.02f, new Color(1f, 0.55f, 0.05f), new Vector3(1.5f, length, 1f), new Vector3(0.5f, length, 1f), 0.3f, roll: roll);
                Bit(Diamond, (a + b) / 2f, color, new Vector3(0.95f, length, 1f), new Vector3(0.3f, length, 1f), 0.3f, roll: roll);
                Bit(Diamond, (a + b) / 2f + Vector3.back * 0.02f, Color.white, new Vector3(0.4f, length, 1f), new Vector3(0.1f, length, 1f), 0.3f, roll: roll);
            }
            Vector3 hit = target + Fx.Offset(0, 0, Front);
            Bit(Disc, hit, Color.white, One(0.6f), One(2f), 0.18f);
            Spray(Diamond, hit, color, 8, 5f, 0.55f, 0.3f);
            GroundRing(target + Vector3.down * 0.4f, color, 0.4f, 2.4f, 0.35f);
        }

        /// <summary>날아가는 동안 흘리는 자국 한 번.</summary>
        public static void Emit(string fx, Vector3 at, Color color)
        {
            Vector3 p = at + new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(-0.12f, 0.12f), -0.1f);
            switch (fx)
            {
                case "fire":
                    Bit(Disc, p, new Color(1f, 0.35f, 0.1f, 0.9f), One(0.65f), One(0.15f), 0.3f, Vector3.up * 0.9f);
                    Bit(Disc, p + Vector3.back * 0.02f, new Color(1f, 0.85f, 0.2f), One(0.35f), One(0.05f), 0.22f, Vector3.up * 0.7f);
                    break;
                case "poison":
                    Bit(Disc, p, new Color(0.35f, 0.7f, 0.15f, 0.65f), One(0.35f), One(1.1f), 0.45f, new Vector3(0, Random.Range(-0.5f, 0.8f)));
                    Bit(Disc, p + Vector3.back * 0.02f, new Color(0.55f, 0.2f, 0.7f, 0.6f), One(0.2f), One(0.5f), 0.35f, new Vector3(0, Random.Range(-0.8f, 0.8f)));
                    break;
                case "ice":
                    Bit(Diamond, p, new Color(0.35f, 0.75f, 1f), One(0.55f), One(0.1f), 0.3f, new Vector3(0, Random.Range(-1f, 1f)), spin: 360f, roll: Random.Range(0f, 180f));
                    break;
                case "holy":
                    Bit(Cross, p, new Color(1f, 0.8f, 0.2f), One(0.5f), One(0.08f), 0.3f, spin: 180f, roll: 45f);
                    break;
                case "bomb":
                    Bit(Disc, p, new Color(0.4f, 0.35f, 0.33f, 0.7f), One(0.2f), One(0.6f), 0.35f, Vector3.up * 0.4f);
                    Bit(Diamond, p, new Color(1f, 0.6f, 0.1f), One(0.35f), One(0.05f), 0.18f, roll: Random.Range(0f, 180f));
                    break;
                case "iron":
                    Bit(Diamond, p, new Color(0.55f, 0.65f, 0.8f, 0.85f), new Vector3(0.35f, 1.3f, 1f), new Vector3(0.05f, 1.3f, 1f), 0.18f, roll: 90f);
                    break;
                case "drain":
                    Bit(Disc, p, new Color(0.45f, 0.1f, 0.6f, 0.85f), One(0.5f), One(0.1f), 0.3f);
                    break;
            }
        }

        /// <summary>맞는 순간.</summary>
        public static void Impact(string fx, Vector3 pos, Color color, Transform owner)
        {
            Vector3 p = pos + Fx.Offset(0, 0, Front);
            switch (fx)
            {
                case "fire":
                    Bit(Disc, p, new Color(1f, 0.35f, 0.05f, 0.85f), One(0.6f), One(2.4f), 0.3f);
                    for (int i = 0; i < 7; i++)
                        Bit(Diamond, p + Fx.Offset((i - 3) * 0.24f, -0.4f, -0.02f), i % 2 == 0 ? new Color(1f, 0.3f, 0.05f) : new Color(1f, 0.75f, 0.1f),
                            new Vector3(1.1f, 1.4f, 1f), new Vector3(0.25f, 0.6f, 1f), 0.45f, Vector3.up * Random.Range(1.5f, 3f), i % 3 * 0.04f);
                    break;
                case "poison":
                    for (int i = 0; i < 8; i++)
                        Bit(Disc, p + Fx.Offset(Random.Range(-0.7f, 0.7f), Random.Range(-0.3f, 0.5f), -0.02f * i),
                            i % 3 == 0 ? new Color(0.55f, 0.2f, 0.7f, 0.75f) : new Color(0.35f, 0.7f, 0.15f, 0.75f),
                            One(0.3f), One(1.1f), 0.55f, Vector3.up * Random.Range(0.3f, 1.2f), i * 0.04f);
                    break;
                case "ice":
                    Spray(Diamond, p, new Color(0.3f, 0.65f, 1f), 8, 3f, 1f, 0.4f);
                    for (int i = 0; i < 5; i++)     // 발밑에 솟는 얼음 기둥
                    {
                        var at = p + Fx.Offset((i - 2) * 0.35f, -0.45f + (i == 2 ? 0.2f : 0f), -0.02f);
                        float height = i == 2 ? 2f : 1.3f;
                        Bit(Diamond, at, new Color(0.35f, 0.7f, 1f, 0.95f), new Vector3(1.3f, 0.1f, 1f), new Vector3(1.3f, height, 1f), 0.8f, roll: (2 - i) * 14f);
                        Bit(Diamond, at + Fx.Offset(0, 0, -1) * 0.02f, Color.white, new Vector3(0.5f, 0.1f, 1f), new Vector3(0.5f, height * 0.7f, 1f), 0.8f, roll: (2 - i) * 14f);
                    }
                    break;
                case "holy":
                    for (int i = 0; i < 4; i++)
                    {
                        float length = i % 2 == 0 ? 3.4f : 2.2f;
                        Bit(Diamond, p, new Color(1f, 0.72f, 0.1f), new Vector3(1.1f, 0.6f, 1f), new Vector3(0.45f, length, 1f), 0.45f, roll: i * 45f);
                        Bit(Diamond, p + Fx.Offset(0, 0, -1) * 0.02f, Color.white, new Vector3(0.5f, 0.4f, 1f), new Vector3(0.2f, length * 0.7f, 1f), 0.35f, roll: i * 45f);
                    }
                    Bit(Ring, p, new Color(1f, 0.85f, 0.3f), One(0.5f), One(2.6f), 0.4f);
                    Spray(Diamond, p, new Color(1f, 0.85f, 0.25f), 8, 3.5f, 0.45f, 0.35f);
                    break;
                case "bomb":
                    Bit(Disc, p, new Color(1f, 0.45f, 0.05f, 0.85f), One(0.8f), One(4.2f), 0.3f);
                    Bit(Disc, p + Fx.Offset(0, 0, -1) * 0.02f, new Color(1f, 0.85f, 0.25f), One(0.6f), One(2.4f), 0.22f);
                    Bit(Ring, p + Fx.Offset(0, 0, -1) * 0.04f, Color.white, One(1f), One(5f), 0.35f);
                    for (int i = 0; i < 6; i++)
                        Bit(Disc, p + Fx.Offset(Random.Range(-1.2f, 1.2f), Random.Range(-0.3f, 0.8f), 0.02f), new Color(0.6f, 0.55f, 0.5f, 0.45f),
                            One(0.35f), One(0.95f), 0.6f, Vector3.up * 0.8f, 0.12f);
                    Spray(Diamond, p, new Color(1f, 0.6f, 0.05f), 10, 7f, 0.75f, 0.4f, 6f);
                    break;
                case "iron":
                    Spray(Diamond, p, new Color(0.55f, 0.65f, 0.85f), 6, 6f, 1f, 0.25f);
                    Spray(Diamond, p, new Color(1f, 0.7f, 0.15f), 8, 4f, 0.4f, 0.35f, 12f);
                    break;
                case "drain":
                    Bit(Disc, p, new Color(0.4f, 0.05f, 0.55f, 0.85f), One(1.8f), One(0.4f), 0.3f);
                    Bit(Ring, p, color, One(2.4f), One(0.4f), 0.3f);
                    for (int i = 0; i < 7; i++)     // 빨려 나온 기운이 시전자에게 돌아간다
                    {
                        var from = p + Fx.Offset(Random.Range(-0.6f, 0.6f), Random.Range(-0.5f, 0.6f), 0);
                        var c = i % 2 == 0 ? new Color(0.95f, 0.15f, 0.35f) : new Color(0.6f, 0.15f, 0.8f);
                        if (owner != null) Bit(Disc, from, c, One(0.42f), One(0.22f), 0.45f, delay: i * 0.04f).HomeTo(owner);
                    }
                    break;
            }
        }
    }

    /// <summary>이펙트 조각 하나: 지연 뒤 나타나 움직이며 크기가 변하고 투명해진다.</summary>
    public class FxBit : MonoBehaviour
    {
        Color _color; Vector3 _s0, _s1, _velocity, _start, _followFrom; float _life, _delay, _t, _spin;
        Renderer _r; MaterialPropertyBlock _mpb; Transform _follow, _home;

        /// <summary>아래로 당기는 가속도(m/s²).</summary>
        public float Gravity { get; set; }

        public void Init(Color color, Vector3 size0, Vector3 size1, float life, Vector3 velocity, float delay, float spin)
        {
            _color = color; _s0 = size0; _s1 = size1; _life = life; _velocity = velocity; _delay = delay; _spin = spin;
            _r = GetComponent<Renderer>(); _mpb = new MaterialPropertyBlock();
            _r.enabled = delay <= 0f;
            Apply(0f);
        }

        /// <summary>who 가 움직인 만큼 함께 움직인다.</summary>
        public void Follow(Transform who) { _follow = who; _followFrom = who.position; }

        /// <summary>수명이 다할 때까지 who 에게 빨려 간다.</summary>
        public void HomeTo(Transform who) { _home = who; _start = transform.position; }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t < _delay) return;
            _r.enabled = true;
            float k = (_t - _delay) / _life;
            if (k >= 1f) { Destroy(gameObject); return; }
            if (_follow != null) { transform.position += _follow.position - _followFrom; _followFrom = _follow.position; }
            if (_home != null)
                transform.position = Vector3.Lerp(_start, _home.position + (Fantasy.Player.FollowCamera.FirstPerson ? _home.forward * 0.9f + Vector3.up * 0.1f : new Vector3(0, 0.1f, -0.6f)), k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
            else
            {
                _velocity += Vector3.down * Gravity * Time.deltaTime;
                transform.position += _velocity * Time.deltaTime;
            }
            if (_spin != 0f) transform.Rotate(0f, 0f, _spin * Time.deltaTime, Space.Self);
            Apply(k);
        }

        void Apply(float k)
        {
            transform.localScale = Vector3.Lerp(_s0, _s1, 1f - (1f - k) * (1f - k));     // 처음에 빠르게 커진다
            var c = _color; c.a *= 1f - k * k;
            _mpb.SetColor("_Color", c); _r.SetPropertyBlock(_mpb);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>한 번에 던진 투사체들이 함께 쓰는 표적. 처음 맞은 몬스터만 계속 맞힌다.</summary>
    public class Volley { public Enemy Victim; }

    /// <summary>직선으로 날아가 적에게 피해를 주는 투사체. 꼬리 이펙트가 따라온다. pierce 면 적을 관통한다.</summary>
    public class Projectile : MonoBehaviour
    {
        Vector3 _dir; float _left; Blow _blow; PlayerStats _owner; Color _color; bool _pierce; Shape _shape;
        readonly HashSet<Enemy> _hit = new HashSet<Enemy>();
        const float Speed = 22f, AimHeight = 0.3f;

        /// <summary>피해 숫자를 몇 번째 줄에 띄울지(0 이 맨 아래).</summary>
        public int Line { get; set; }
        /// <summary>함께 던진 투사체 묶음. 묶음 전체가 한 마리만 맞힌다.</summary>
        public Volley Volley { get; set; }
        /// <summary>맞히면 줄 피해.</summary>
        public Blow Damage => _blow;
        /// <summary>맞혀서 피해를 줬을 때 부른다(맞은 적, 실제 피해).</summary>
        public System.Action<Enemy, int> OnHit { get; set; }

        /// <summary>투사체 모양. Orb 는 빛 구슬.</summary>
        public enum Shape { Orb, Arrow, Shuriken, Claw }
        // Claw 는 날아가는 모습이 없고, 맞은 자리에 할퀸 자국이 난다. 맞힐 적이 없으면 이 거리(m) 앞에 긋는다.
        const float ClawReach = 2.5f;

        const float SpinDegrees = 1440f;
        float _wait, _emit;
        string _fx;
        const float EmitEvery = 0.025f;

        /// <summary>SkillFx 의 이름으로 날아가는 모습을 꾸민다. 비우면 그대로다.</summary>
        public void Dress(string fx)
        {
            if (string.IsNullOrEmpty(fx)) return;
            _fx = fx;
            var trail = GetComponent<TrailRenderer>();
            if (trail != null) trail.sharedMaterial = SkillFx.Solid;
            if (_shape == Shape.Orb) GetComponent<MeshRenderer>().sharedMaterial = SkillFx.Solid;
            var tint = fx == "fire" ? new Color(1f, 0.4f, 0.05f) : fx == "holy" ? new Color(1f, 0.8f, 0.2f)
                : fx == "iron" ? new Color(0.55f, 0.65f, 0.85f) : _color;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(tint, 0.3f) },
                      new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            if (trail != null) { trail.colorGradient = g; trail.widthMultiplier = fx == "ice" ? 0.45f : 0.3f; trail.time = fx == "ice" ? 0.45f : 0.22f; }
            if (fx == "ice") transform.localScale = Vector3.one * 0.22f;                    // 가늘고 긴 광선
            else if (fx == "poison") transform.localScale = Vector3.one * 0.35f;
            else if (fx == "iron") transform.localScale = Vector3.one * 1.7f;               // 굵은 쇠화살
            else if (_shape == Shape.Arrow) transform.localScale = Vector3.one * 1.25f;
        }

        /// <summary>투사체를 쏜다. shape 에 따라 빛 구슬·화살·표창이 날아간다.</summary>
        public static Projectile Spawn(Vector3 pos, Vector3 dir, float range, Blow blow, PlayerStats owner, Color color, bool pierce = false, Shape shape = Shape.Orb)
        {
            Vector3 aimed = AutoAim(pos, dir, range, owner);
            if (shape == Shape.Claw && aimed == dir) Fx.Claw(pos + dir.normalized * ClawReach, color, false);
            dir = aimed;
            var go = shape == Shape.Orb ? GameObject.CreatePrimitive(PrimitiveType.Sphere) : new GameObject();
            go.name = "Projectile";
            go.transform.position = pos;
            if (shape == Shape.Orb)
            {
                Destroy(go.GetComponent<Collider>());
                go.transform.localScale = Vector3.one * (pierce ? 0.9f : 0.65f);
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = Fx.Mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", color); r.SetPropertyBlock(mpb);
                Fx.Trail(go, color);
            }
            else if (shape != Shape.Claw)
            {
                go.transform.rotation = Quaternion.LookRotation(dir);
                if (shape == Shape.Arrow) WeaponModel.BuildArrow(go.transform);
                else WeaponModel.BuildShuriken(go.transform);
                Fx.Trail(go, Color.white);
                go.GetComponent<TrailRenderer>().widthMultiplier = 0.08f;
            }
            var p = go.AddComponent<Projectile>();
            p._dir = dir.normalized; p._left = range; p._blow = blow; p._owner = owner; p._color = color; p._pierce = pierce; p._shape = shape;
            // 표창은 팔을 젖혔다가 손을 놓는 순간에 나간다. 그때까지는 보이지도 맞지도 않는다.
            if (shape == Shape.Shuriken && owner != null && owner.GetComponent<HumanoidModel>() != null)
            {
                p._wait = HumanoidModel.ThrowRelease;
                p.Show(false);
            }
            return p;
        }

        /// <summary>
        /// 쏜 사람의 정면과 autoAimAngle 도 이하인 몬스터 중 가장 가까운 것을 향하는 방향.
        /// 그런 몬스터가 사거리 안에 없으면 dir 그대로다.
        /// </summary>
        static Vector3 AutoAim(Vector3 muzzle, Vector3 dir, float range, PlayerStats owner)
        {
            Vector3 from = owner != null ? owner.transform.position : muzzle;
            float best = float.MaxValue; Vector3 aimed = dir;
            foreach (var e in Enemy.All)
            {
                if (e.Dead) continue;
                Vector3 target = e.transform.position + Vector3.up * AimHeight;
                Vector3 to = target - muzzle;
                float distance = to.magnitude;
                if (distance > range || distance >= best || Vector3.Dot(to, dir) <= 0f) continue;
                if (Vector3.Angle(dir, e.transform.position - from) > CombatRules.Values.autoAimAngle) continue;
                best = distance; aimed = to;
            }
            return aimed;
        }

        void Show(bool on)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = on;
            var trail = GetComponent<TrailRenderer>();
            if (trail != null) trail.emitting = on;
        }

        void Update()
        {
            if (_wait > 0f)
            {
                _wait -= Time.deltaTime;
                if (_wait > 0f) return;
                Show(true);
            }
            float step = Speed * Time.deltaTime;
            transform.position += _dir * step; _left -= step;
            if (_shape == Shape.Shuriken) transform.Rotate(SpinDegrees * Time.deltaTime, 0f, 0f, Space.Self);
            if (_fx != null)
                for (_emit += Time.deltaTime; _emit >= EmitEvery; _emit -= EmitEvery)
                    SkillFx.Emit(_fx, transform.position - _dir * (_emit * Speed), _color);
            float radius = CombatRules.Values.projectileRadius;
            foreach (var e in Enemy.All.ToArray())
            {
                if (e.Dead || _hit.Contains(e) || (Volley != null && Volley.Victim != null && e != Volley.Victim)) continue;
                Vector3 d = e.transform.position + Vector3.up * AimHeight - transform.position;
                // 가로는 radius, 세로는 그 1.5배 범위
                if (new Vector2(d.x, d.z).magnitude <= radius && Mathf.Abs(d.y) <= radius * 1.5f)
                {
                    int before = e.Hp;
                    Enemy.QuietHit = _fx != null;
                    e.Hit(_blow, _owner, Line);
                    if (before > e.Hp) OnHit?.Invoke(e, before - e.Hp);
                    Enemy.QuietHit = false;
                    if (_fx != null) SkillFx.Impact(_fx, e.transform.position + Vector3.up * AimHeight, _color, _owner != null ? _owner.transform : null);
                    else if (_shape == Shape.Claw) Fx.Claw(e.transform.position + Vector3.up * AimHeight, _color, Line % 2 == 1);
                    else Fx.Burst(transform.position, _color, _shape == Shape.Orb ? 2.3f : 1.2f);
                    if (Volley != null && !_pierce) Volley.Victim = e;
                    _hit.Add(e);
                    if (!_pierce) { Destroy(gameObject); return; }
                }
            }
            if (_left <= 0f) Destroy(gameObject);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>직선으로 날아가 적에게 피해를 주는 투사체. 꼬리 이펙트가 따라온다. pierce 면 적을 관통한다.</summary>
    public class Projectile : MonoBehaviour
    {
        Vector3 _dir; float _left; int _dmg; PlayerStats _owner; Color _color; bool _pierce, _arrow;
        readonly HashSet<Enemy> _hit = new HashSet<Enemy>();
        const float Speed = 22f, Radius = 1.0f;

        /// <summary>투사체를 쏜다. arrow 면 빛 구슬 대신 화살 모양이 날아간다.</summary>
        public static Projectile Spawn(Vector3 pos, Vector3 dir, float range, int dmg, PlayerStats owner, Color color, bool pierce = false, bool arrow = false)
        {
            var go = arrow ? new GameObject() : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Projectile";
            go.transform.position = pos;
            if (arrow)
            {
                go.transform.rotation = Quaternion.LookRotation(dir);
                WeaponModel.BuildArrow(go.transform);
                Fx.Trail(go, Color.white);
                go.GetComponent<TrailRenderer>().widthMultiplier = 0.08f;
            }
            else
            {
                Destroy(go.GetComponent<Collider>());
                go.transform.localScale = Vector3.one * (pierce ? 0.9f : 0.65f);
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = Fx.Mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", color); r.SetPropertyBlock(mpb);
                Fx.Trail(go, color);
            }
            var p = go.AddComponent<Projectile>();
            p._dir = dir.normalized; p._left = range; p._dmg = dmg; p._owner = owner; p._color = color; p._pierce = pierce; p._arrow = arrow;
            return p;
        }

        void Update()
        {
            float step = Speed * Time.deltaTime;
            transform.position += _dir * step; _left -= step;
            foreach (var e in Enemy.All.ToArray())
            {
                if (e.Dead || _hit.Contains(e)) continue;
                Vector3 d = e.transform.position + Vector3.up * 0.3f - transform.position;
                // 가로는 Radius, 세로는 1.5배 범위
                if (new Vector2(d.x, d.z).magnitude <= Radius && Mathf.Abs(d.y) <= Radius * 1.5f)
                {
                    e.Hit(_dmg, _owner);
                    Fx.Burst(transform.position, _color, _arrow ? 1.2f : 2.3f);
                    _hit.Add(e);
                    if (!_pierce) { Destroy(gameObject); return; }
                }
            }
            if (_left <= 0f) Destroy(gameObject);
        }
    }
}

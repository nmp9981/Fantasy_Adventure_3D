using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>직선으로 날아가 적에게 피해를 주는 투사체. 꼬리 이펙트가 따라온다. pierce 면 적을 관통한다.</summary>
    public class Projectile : MonoBehaviour
    {
        Vector3 _dir; float _left; int _dmg; PlayerStats _owner; Color _color; bool _pierce;
        readonly HashSet<Enemy> _hit = new HashSet<Enemy>();
        const float Speed = 22f, Radius = 1.0f;

        public static Projectile Spawn(Vector3 pos, Vector3 dir, float range, int dmg, PlayerStats owner, Color color, bool pierce = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Projectile";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos; go.transform.localScale = Vector3.one * (pierce ? 0.9f : 0.65f);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Fx.Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", color); r.SetPropertyBlock(mpb);
            Fx.Trail(go, color);
            var p = go.AddComponent<Projectile>();
            p._dir = dir.normalized; p._left = range; p._dmg = dmg; p._owner = owner; p._color = color; p._pierce = pierce;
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
                    e.TakeDamage(_dmg, _owner);
                    Fx.Burst(transform.position, _color, 2.3f);
                    _hit.Add(e);
                    if (!_pierce) { Destroy(gameObject); return; }
                }
            }
            if (_left <= 0f) Destroy(gameObject);
        }
    }
}

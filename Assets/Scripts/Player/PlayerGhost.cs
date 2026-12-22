using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Player
{
    /// <summary>쓰러지면 그 자리에 묘비를 세우고 캐릭터를 묘비 옆에 떠 있는 유령으로 바꾼다. 부활하면 되돌린다.</summary>
    public class PlayerGhost : MonoBehaviour
    {
        /// <summary>몸에서 본 유령의 자리: 묘비 왼쪽 위.</summary>
        static readonly Vector3 Offset = new Vector3(-1.05f, 0.4f, 0f);

        /// <summary>서 있는 묘비. 살아 있으면 null.</summary>
        public GameObject Tombstone { get; private set; }

        PlayerStats _stats;
        Material _ghost, _stone;
        readonly Dictionary<Renderer, Material> _original = new Dictionary<Renderer, Material>();

        void Awake() => _stats = GetComponent<PlayerStats>();

        // HumanoidModel 이 Update 에서 정한 모습을 덮어쓴다.
        void LateUpdate()
        {
            if (!_stats.Dead)
            {
                if (Tombstone != null) Revive();
                return;
            }
            var model = transform.Find("Model");
            if (Tombstone == null) Die();
            if (model == null) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                r.enabled = true;
                if (_original.ContainsKey(r)) continue;
                _original[r] = r.sharedMaterial;
                r.sharedMaterial = _ghost;
            }
            model.position = transform.position + Offset + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * 0.12f);
            // 공중에서 쓰러지면 몸이 내려앉는 동안 묘비도 바닥을 따라간다.
            Tombstone.transform.position = Ground();
        }

        void Die()
        {
            if (_ghost == null) _ghost = new Material(Resources.Load<Shader>("Shaders/Ghost"));
            if (_stone == null) _stone = HumanoidModel.CartoonMaterial(Shader.Find("Fantasy/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit"));
            Tombstone = TombstoneModel.Build(_stone);
            Tombstone.transform.position = Ground();
        }

        /// <summary>발밑의 바닥. 광선이 닿지 않으면 캐릭터의 발 높이.</summary>
        Vector3 Ground()
        {
            var p = transform.position;
            return Physics.Raycast(p, Vector3.down, out var hit, 20f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point : p + Vector3.down;
        }

        void Revive()
        {
            foreach (var pair in _original)
                if (pair.Key != null) pair.Key.sharedMaterial = pair.Value;
            _original.Clear();
            var model = transform.Find("Model");
            if (model != null) model.localPosition = Vector3.zero;
            Destroy(Tombstone);
            Tombstone = null;
        }

        void OnDestroy()
        {
            if (Tombstone != null) Destroy(Tombstone);
        }
    }
}

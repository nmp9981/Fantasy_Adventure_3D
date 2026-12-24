using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>몬스터 머리 위 HP 바. 몬스터의 크기 변화에 영향받지 않도록 따로 두고 위치만 따라간다.</summary>
    public class EnemyHpBar : MonoBehaviour
    {
        const float Width = 1.2f, Height = 0.14f, Border = 0.04f, Gap = 0.35f;
        static Sprite _white;
        static Material _mat;

        Transform _target, _fill;
        SpriteRenderer _fillRenderer;

        /// <summary>남은 HP 비율(0~1).</summary>
        public float Ratio { get; private set; }
        public bool Visible => gameObject.activeSelf;

        public static EnemyHpBar Create(Transform target)
        {
            if (_white == null)
            {
                var tex = Texture2D.whiteTexture;
                _white = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);   // 1×1m
            }
            if (_mat == null) _mat = new Material(Resources.Load<Shader>("Damage/DamageText"));
            var go = new GameObject("EnemyHpBar");
            var bar = go.AddComponent<EnemyHpBar>();
            bar._target = target;
            Part(go.transform, "Back", new Color(0.08f, 0.05f, 0.05f, 0.9f), 90,
                 new Vector3(Width + Border * 2f, Height + Border * 2f, 1f));
            bar._fillRenderer = Part(go.transform, "Fill", Color.green, 91, new Vector3(Width, Height, 1f));
            bar._fill = bar._fillRenderer.transform;
            bar.Follow();
            return bar;
        }

        static SpriteRenderer Part(Transform parent, string name, Color color, int order, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = _white; r.sharedMaterial = _mat; r.color = color; r.sortingOrder = order;
            return r;
        }

        /// <summary>비율을 갱신하고 보인다. 왼쪽을 고정한 채 줄어든다.</summary>
        public void Set(float ratio)
        {
            Ratio = Mathf.Clamp01(ratio);
            _fill.localScale = new Vector3(Width * Ratio, Height, 1f);
            _fill.localPosition = new Vector3(-Width * (1f - Ratio) * 0.5f, 0f, 0f);
            _fillRenderer.color = Ratio > 0.5f ? new Color(0.35f, 0.9f, 0.3f)
                                : Ratio > 0.25f ? new Color(1f, 0.75f, 0.2f) : new Color(1f, 0.25f, 0.2f);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        void LateUpdate() => Follow();

        void Follow()
        {
            if (_target == null) return;
            transform.position = _target.position + Vector3.up * (_target.GetComponent<Enemy>() is Enemy e ? e.Radius + Gap : 0.5f + Gap);
            if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
        }
    }
}

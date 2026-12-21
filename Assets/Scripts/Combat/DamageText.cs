using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>데미지 글꼴 종류. Resources/Damage 의 이미지 하나씩에 대응한다.</summary>
    public enum DamageKind { Normal, Crit, Hurt, MissAttack, MissHurt }

    /// <summary>머리 위에 떠올랐다가 사라지는 데미지 숫자. 이미지 글꼴을 한 글자씩 이어 붙인다.</summary>
    public class DamageText : MonoBehaviour
    {
        const float Life = 0.8f, FadeTime = 0.3f, RiseSpeed = 1.2f, Spacing = 0.82f;

        static readonly Dictionary<DamageKind, Sprite[]> Cache = new Dictionary<DamageKind, Sprite[]>();
        static Material _mat;

        public DamageKind Kind { get; private set; }
        public int Value { get; private set; }

        SpriteRenderer[] _parts;
        float _t;

        static string FileOf(DamageKind k)
        {
            switch (k)
            {
                case DamageKind.Crit: return "Damage/crit";
                case DamageKind.Hurt: return "Damage/hurt";
                case DamageKind.MissAttack: return "Damage/miss_attack";
                case DamageKind.MissHurt: return "Damage/miss_hurt";
                default: return "Damage/normal";
            }
        }

        /// <summary>글자 높이(m).</summary>
        static float HeightOf(DamageKind k)
        {
            switch (k)
            {
                case DamageKind.Crit: return 1.0f;
                case DamageKind.Hurt: return 0.75f;
                case DamageKind.MissAttack:
                case DamageKind.MissHurt: return 0.6f;
                default: return 0.8f;
            }
        }

        static Sprite[] Sprites(DamageKind k)
        {
            if (!Cache.TryGetValue(k, out var s))
            {
                s = Resources.LoadAll<Sprite>(FileOf(k));
                // 잘라낸 조각 이름의 끝번호(_0 ~ _9) 순서로 정렬
                Array.Sort(s, (a, b) => string.CompareOrdinal(a.name.Substring(a.name.LastIndexOf('_') + 1),
                                                              b.name.Substring(b.name.LastIndexOf('_') + 1)));
                Cache[k] = s;
            }
            return s;
        }

        /// <summary>숫자를 띄운다.</summary>
        public static DamageText Show(Vector3 pos, int value, DamageKind kind)
        {
            var sprites = Sprites(kind);
            if (sprites.Length < 10) return null;
            var list = new List<Sprite>();
            foreach (char c in Mathf.Max(0, value).ToString()) list.Add(sprites[c - '0']);
            return Create(pos, list, kind, value);
        }

        /// <summary>MISS 를 띄운다. kind 는 MissAttack 또는 MissHurt.</summary>
        public static DamageText ShowMiss(Vector3 pos, DamageKind kind)
        {
            var sprites = Sprites(kind);
            return sprites.Length == 0 ? null : Create(pos, new List<Sprite> { sprites[0] }, kind, 0);
        }

        static DamageText Create(Vector3 pos, List<Sprite> sprites, DamageKind kind, int value)
        {
            if (_mat == null) _mat = new Material(Resources.Load<Shader>("Damage/DamageText"));
            var go = new GameObject("DamageText");
            // 피격 글자(숫자, MISS)는 글자 높이의 절반만큼 아래에 띄운다
            if (kind == DamageKind.Hurt || kind == DamageKind.MissHurt) pos.y -= HeightOf(kind) * 0.5f;
            go.transform.position = pos;
            var d = go.AddComponent<DamageText>();
            d.Kind = kind; d.Value = value;
            d._parts = new SpriteRenderer[sprites.Count];

            float scale = HeightOf(kind) / sprites[0].bounds.size.y;
            float width = 0f;
            foreach (var s in sprites) width += s.bounds.size.x * scale * Spacing;
            float x = -width * 0.5f;
            for (int i = 0; i < sprites.Count; i++)
            {
                var s = sprites[i];
                float w = s.bounds.size.x * scale * Spacing;
                var part = new GameObject("Glyph" + i);
                part.transform.SetParent(go.transform, false);
                part.transform.localScale = Vector3.one * scale;
                // 조각마다 기준점(pivot)이 달라서 bounds 중심으로 맞춘다
                part.transform.localPosition = new Vector3(x + w * 0.5f, 0f, 0f) - s.bounds.center * scale;
                var r = part.AddComponent<SpriteRenderer>();
                r.sprite = s; r.sharedMaterial = _mat; r.sortingOrder = 100 + i;
                d._parts[i] = r;
                x += w;
            }
            d.Face();
            return d;
        }

        void Face()
        {
            if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
        }

        void LateUpdate()
        {
            _t += Time.deltaTime;
            if (_t >= Life) { Destroy(gameObject); return; }
            transform.position += Vector3.up * RiseSpeed * Time.deltaTime;
            transform.localScale = Vector3.one * (1f + 0.35f * Mathf.Clamp01(1f - _t / 0.12f));   // 처음에 톡 튀어나온다
            var c = new Color(1f, 1f, 1f, Mathf.Clamp01((Life - _t) / FadeTime));
            foreach (var r in _parts) r.color = c;
            Face();
        }
    }
}

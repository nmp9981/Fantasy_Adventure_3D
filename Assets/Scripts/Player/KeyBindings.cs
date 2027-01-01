using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fantasy.Player
{
    /// <summary>
    /// 스킬·물약 키 배치. 이 컴퓨터에 남는다(PlayerPrefs, 바꾸는 즉시 저장).
    /// 동작은 "skill:슬롯번호", "buff:스킬id", "potion:아이템id" 이다. 한 동작은 한 키에만 놓인다.
    /// </summary>
    public static class KeyBindings
    {
        public const string PrefKey = "keys.binds";
        const string SkillHead = "skill:", BuffHead = "buff:", PotionHead = "potion:";

        /// <summary>배치할 수 있는 키. 이동·점프·공격·창 열기에 쓰는 키는 없다.</summary>
        public static readonly Key[] Bindable =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0, Key.Minus, Key.Equals,
            Key.R, Key.T, Key.Y, Key.U, Key.LeftBracket, Key.RightBracket,
            Key.F, Key.G, Key.H, Key.J, Key.L, Key.Semicolon, Key.Quote,
            Key.LeftShift, Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.Comma, Key.Period, Key.Slash,
            Key.Insert, Key.Home, Key.PageUp, Key.Delete, Key.End, Key.PageDown,
        };

        /// <summary>창이 떠 있어 배치한 키를 받지 않는 동안 true(상점의 수량 입력 등).</summary>
        public static bool Blocked;

        static Dictionary<Key, string> _map;

        static Dictionary<Key, string> Map
        {
            get
            {
                if (_map != null) return _map;
                if (!PlayerPrefs.HasKey(PrefKey)) return _map = Defaults();
                _map = new Dictionary<Key, string>();
                foreach (var pair in PlayerPrefs.GetString(PrefKey).Split(';'))
                {
                    var part = pair.Split('=');
                    if (part.Length == 2 && Enum.TryParse<Key>(part[0], out var key) && Array.IndexOf(Bindable, key) >= 0) _map[key] = part[1];
                }
                return _map;
            }
        }

        // 1차 스킬은 Z·X, 2차 스킬은 C·V.
        static Dictionary<Key, string> Defaults() => new Dictionary<Key, string>
        {
            { Key.Z, Skill(0) }, { Key.X, Skill(1) }, { Key.C, Skill(2) }, { Key.V, Skill(3) },
        };

        public static string Skill(int slot) => SkillHead + slot;
        public static string Buff(string id) => BuffHead + id;
        public static string BuffId(string action) =>
            action != null && action.StartsWith(BuffHead) ? action.Substring(BuffHead.Length) : null;
        public static string Potion(string id) => PotionHead + id;

        /// <summary>action 이 스킬이면 슬롯 번호, 아니면 -1.</summary>
        public static int SkillSlot(string action) =>
            action != null && action.StartsWith(SkillHead) && int.TryParse(action.Substring(SkillHead.Length), out var n) ? n : -1;

        /// <summary>action 이 물약이면 아이템 id, 아니면 null.</summary>
        public static string PotionId(string action) =>
            action != null && action.StartsWith(PotionHead) ? action.Substring(PotionHead.Length) : null;

        /// <summary>key 에 놓인 동작. 없으면 null.</summary>
        public static string Get(Key key) => Map.TryGetValue(key, out var a) ? a : null;

        /// <summary>action 이 놓인 키. 없으면 Key.None.</summary>
        public static Key KeyOf(string action)
        {
            foreach (var pair in Map) if (pair.Value == action) return pair.Key;
            return Key.None;
        }

        /// <summary>action 을 key 에 놓는다. 다른 키에 있었으면 옮기고, key 에 있던 동작은 빠진다.</summary>
        public static bool Set(Key key, string action)
        {
            if (Array.IndexOf(Bindable, key) < 0 || string.IsNullOrEmpty(action)) return false;
            var old = KeyOf(action);
            if (old != Key.None) Map.Remove(old);
            Map[key] = action;
            Store();
            return true;
        }

        public static void Clear(Key key) { if (Map.Remove(key)) Store(); }

        public static void ResetToDefault() { _map = Defaults(); Store(); }

        /// <summary>저장한 값을 다시 읽는다.</summary>
        public static void Reload() => _map = null;

        static void Store()
        {
            var list = new List<string>();
            foreach (var pair in Map) list.Add(pair.Key + "=" + pair.Value);
            PlayerPrefs.SetString(PrefKey, string.Join(";", list));
            PlayerPrefs.Save();
        }

        /// <summary>키에 적는 글자.</summary>
        public static string Label(Key key)
        {
            switch (key)
            {
                case Key.None: return "-";
                case Key.Minus: return "-";
                case Key.Equals: return "=";
                case Key.LeftBracket: return "[";
                case Key.RightBracket: return "]";
                case Key.Semicolon: return ";";
                case Key.Quote: return "'";
                case Key.Comma: return ",";
                case Key.Period: return ".";
                case Key.Slash: return "/";
                case Key.LeftShift: return "Shift";
                case Key.Insert: return "Ins";
                case Key.Delete: return "Del";
                case Key.PageUp: return "PgUp";
                case Key.PageDown: return "PgDn";
                default:
                    var name = key.ToString();
                    return name.StartsWith("Digit") ? name.Substring(5) : name;
            }
        }
    }
}

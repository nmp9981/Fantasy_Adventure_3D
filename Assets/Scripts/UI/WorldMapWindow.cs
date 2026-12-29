using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;

namespace Fantasy.UI
{
    /// <summary>
    /// 화면 가운데의 월드맵. 100개 맵을 점으로, 포탈 연결을 선으로 보여 주고 현재 위치를 깜빡이게 표시한다.
    /// 마을과 현재 위치, 바로 이어진 맵에는 이름을 쓰고, 점에 마우스를 올리면 레벨과 몬스터를 보여 준다. W 키로 여닫는다.
    /// </summary>
    public static class WorldMapWindow
    {
        const float MaxWidth = 1140f, Height = 900f, Top = 40f, TitleH = 44f, LegendH = 36f;

        // 지역 순서는 world_map.json 의 regions 와 같다.
        static readonly Color[] RegionColors =
        {
            new Color(0.55f, 0.85f, 0.35f), new Color(0.2f, 0.7f, 0.45f), new Color(0.95f, 0.65f, 0.3f),
            new Color(0.9f, 0.4f, 0.3f), new Color(0.65f, 0.5f, 0.9f), new Color(0.35f, 0.75f, 0.95f),
        };

        static GUIStyle _title, _label, _town, _tip;
        static Texture2D _background, _circle;

        /// <summary>HUD 좌표(높이 1024)에서 창의 자리.</summary>
        public static Rect PanelRect(float screenWidth)
        {
            float w = Mathf.Min(MaxWidth, screenWidth - 20f);
            return new Rect((screenWidth - w) / 2f, Top, w, Height);
        }

        /// <summary>창 안에서 지도를 그리는 영역. 배경 그림이 찌그러지지 않게 데이터의 가로세로 비율에 맞춘다.</summary>
        public static Rect MapArea(Rect panel)
        {
            var frame = new Rect(panel.x + 12f, panel.y + TitleH + 16f, panel.width - 24f, panel.height - TitleH - LegendH - 32f);
            var data = WorldMapData.Load();
            if (data == null) return frame;
            float scale = Mathf.Min(frame.width / data.width, frame.height / data.height);
            float w = data.width * scale, h = data.height * scale;
            return new Rect(frame.center.x - w / 2f, frame.center.y - h / 2f, w, h);
        }

        /// <summary>배치 좌표를 지도 영역의 점으로 바꾼다.</summary>
        public static Vector2 ToArea(WorldMapData data, WorldMapNode node, Rect area) =>
            new Vector2(area.x + node.x / data.width * area.width, area.y + node.y / data.height * area.height);

        /// <summary>창을 그린다. 닫기 단추를 누르면 false.</summary>
        public static bool Draw(string currentId, float screenWidth)
        {
            var data = WorldMapData.Load();
            if (data == null) return false;
            EnsureStyles();
            var panel = PanelRect(screenWidth);
            var area = MapArea(panel);
            var current = data.Find(currentId);

            Fill(panel, new Color(0.54f, 0.62f, 0.72f, 0.98f));
            Fill(new Rect(panel.x + 4, panel.y + 4, panel.width - 8, TitleH - 8), Color.white);
            GUI.Label(new Rect(panel.x + 16, panel.y + 4, panel.width - 80, TitleH - 8),
                "월드맵" + (current != null ? "  ·  현재 위치: " + current.name : ""), _title);
            bool keep = !GUI.Button(new Rect(panel.xMax - 44, panel.y + 7, 34, 30), "X");
            Fill(new Rect(panel.x + 8, panel.y + TitleH, panel.width - 16, panel.height - TitleH - 8), new Color(0.09f, 0.16f, 0.24f, 0.98f));

            if (_background == null) _background = Resources.Load<Texture2D>("Game/world_map_bg");
            if (_background != null) GUI.DrawTexture(area, _background, ScaleMode.StretchToFill);

            foreach (var link in data.links)
            {
                var a = data.Find(link.a); var b = data.Find(link.b);
                if (a == null || b == null || link.hidden || a.hidden || b.hidden) continue;
                bool near = link.a == currentId || link.b == currentId;
                Line(ToArea(data, a, area), ToArea(data, b, area), near ? 7f : 4f, new Color(0f, 0f, 0f, 0.55f));
                Line(ToArea(data, a, area), ToArea(data, b, area), near ? 4f : 2f,
                    near ? new Color(1f, 0.92f, 0.3f) : new Color(1f, 1f, 1f, 0.85f));
            }

            var mouse = Event.current.mousePosition;
            WorldMapNode hover = null;
            foreach (var node in data.maps)
            {
                if (!Shown(node, currentId)) continue;
                var at = ToArea(data, node, area);
                float size = node.town ? 26f : 16f;
                var r = new Rect(at.x - size / 2f, at.y - size / 2f, size, size);
                if (node.id == currentId)
                {
                    float pulse = 8f + Mathf.PingPong(Time.unscaledTime * 12f, 8f);
                    Disc(new Rect(r.x - pulse, r.y - pulse, size + pulse * 2, size + pulse * 2), new Color(1f, 0.92f, 0.2f, 0.45f));
                }
                Disc(new Rect(r.x - 2, r.y - 2, size + 4, size + 4), node.town ? Color.white : Color.black);
                Disc(r, node.id == currentId ? new Color(1f, 0.92f, 0.2f) : RegionColors[node.region % RegionColors.Length]);
                if (r.Contains(mouse)) hover = node;
            }

            // 이름은 점을 모두 그린 뒤에 써야 다른 점에 가리지 않는다. 마을·현재 위치를 먼저 놓고, 나머지는 빈 자리를 찾는다.
            var used = new List<Rect>();
            foreach (var node in data.maps)
                if (node.town || node.id == currentId)
                {
                    var at = ToArea(data, node, area);
                    float half = node.town ? 15f : 10f;
                    used.Add(new Rect(at.x - half, at.y - half, half * 2f, half * 2f));
                }
            foreach (bool first in new[] { true, false })
                foreach (var node in data.maps)
                {
                    bool here = node.id == currentId;
                    if ((node.town || here) != first) continue;
                    if (!Shown(node, currentId) || (!first && !Linked(data, node.id, currentId))) continue;
                    Name(ToArea(data, node, area), node.name, node.town, node.town ? 15f : 10f, used);
                }

            float x = panel.x + 20, y = panel.yMax - LegendH - 2;
            for (int i = 0; i < data.regions.Length; i++)
            {
                Disc(new Rect(x, y + 7, 14, 14), RegionColors[i % RegionColors.Length]);
                GUI.Label(new Rect(x + 20, y + 2, 120, 24), data.regions[i], _label);
                x += 145;
            }
            GUI.Label(new Rect(panel.xMax - 120, y + 2, 110, 24), "W · Esc 닫기", _label);

            if (hover != null) Tip(hover, mouse, panel);
            return keep;
        }

        /// <summary>월드맵에 점을 그리는 맵인지. 숨긴 맵도 지금 있는 곳이면 그린다.</summary>
        public static bool Shown(WorldMapNode node, string currentId) => !node.hidden || node.id == currentId;

        static bool Linked(WorldMapData data, string a, string b)
        {
            foreach (var l in data.links)
                if ((l.a == a && l.b == b) || (l.a == b && l.b == a)) return true;
            return false;
        }

        // 점의 아래, 위, 왼쪽, 오른쪽 순으로 보고, 먼저 놓은 이름·마을과 겹치지 않는 첫 자리에 쓴다.
        static void Name(Vector2 at, string text, bool town, float gap, List<Rect> used)
        {
            var style = town ? _town : _label;
            var size = style.CalcSize(new GUIContent(text));
            float w = size.x + 8f, h = size.y;
            var spots = new List<Rect>();
            for (float d = gap; d <= gap + h * 3f; d += h + 2f)
            {
                spots.Add(new Rect(at.x - w / 2f, at.y + d, w, h));
                spots.Add(new Rect(at.x - w / 2f, at.y - d - h, w, h));
                spots.Add(new Rect(at.x - d - w, at.y - h / 2f, w, h));
                spots.Add(new Rect(at.x + d, at.y - h / 2f, w, h));
            }
            var r = spots[0];
            foreach (var spot in spots)
                if (!used.Exists(o => o.Overlaps(spot))) { r = spot; break; }
            used.Add(r);
            Fill(r, new Color(0f, 0f, 0f, 0.75f));
            GUI.Label(new Rect(r.x + 4f, r.y, size.x, size.y), text, style);
        }

        static void Tip(WorldMapNode node, Vector2 mouse, Rect panel)
        {
            var text = node.name + (node.town ? "  (마을)" : "\n레벨 " + node.level + "\n" + node.monsters);
            var content = new GUIContent(text);
            float w = 260f, h = _tip.CalcHeight(content, w);
            float x = Mathf.Min(mouse.x + 18f, panel.xMax - w - 10f), y = Mathf.Min(mouse.y + 18f, panel.yMax - h - 10f);
            Fill(new Rect(x - 2, y - 2, w + 4, h + 4), Color.white);
            Fill(new Rect(x, y, w, h), new Color(0.06f, 0.08f, 0.12f, 1f));
            GUI.Label(new Rect(x, y, w, h), content, _tip);
        }

        static void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            var d = b - a;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(a, Quaternion.Euler(0f, 0f, angle), Vector3.one);
            Fill(new Rect(0f, -width / 2f, d.magnitude, width), color);
            GUI.matrix = old;
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleLeft });
            _title.normal.textColor = new Color(0.12f, 0.12f, 0.12f);
            _label = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = 15, padding = new RectOffset() });
            _label.normal.textColor = Color.white;
            _town = UiFont.AsBold(new GUIStyle(_label) { fontSize = 18 });
            _town.normal.textColor = new Color(1f, 0.92f, 0.55f);
            _tip = new GUIStyle(_label) { wordWrap = true, padding = new RectOffset(10, 10, 8, 8) };
        }

        static void Disc(Rect r, Color c)
        {
            if (_circle == null) _circle = MakeCircle(64);
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, _circle);
            GUI.color = old;
        }

        // 가장자리 한 픽셀을 흐리게 한 흰 원. 색은 그릴 때 곱한다.
        static Texture2D MakeCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            float center = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(size / 2f - d)));
                }
            tex.Apply();
            return tex;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}

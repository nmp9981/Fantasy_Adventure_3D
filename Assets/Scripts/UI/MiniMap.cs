using UnityEngine;
using Fantasy.Combat;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.UI
{
    /// <summary>
    /// 화면 왼쪽 위의 미니맵. 맵을 위에서 내려다본 모습(가로 X, 세로 Z)으로
    /// 발판(갈색)·포탈(하늘색)·몬스터(빨강)·내 위치(노랑)를 보여 준다. M 키로 여닫는다.
    /// </summary>
    public static class MiniMap
    {
        /// <summary>1920×1080 기준 크기.</summary>
        public const float Width = 450f, Height = 330f;
        const float Margin = 10f, TitleH = 40f, LegendH = 30f;

        /// <summary>화면 크기에 맞춘 미니맵 위치(화면 픽셀). 1080 높이에서 450×330 이다.</summary>
        public static Rect PanelRect(float screenWidth, float screenHeight)
        {
            float s = screenHeight / 1080f;
            return new Rect(Margin * s, Margin * s, Width * s, Height * s);
        }

        /// <summary>패널(450×330 좌표) 안에서 지도를 그리는 영역.</summary>
        public static Rect MapArea(Rect panel) =>
            new Rect(panel.x + 10f, panel.y + TitleH, panel.width - 20f, panel.height - TitleH - LegendH);

        /// <summary>월드 위치를 지도 영역 안의 점으로 바꾼다. 위쪽이 +Z, 맵 밖은 가장자리에 붙는다.</summary>
        public static Vector2 ToMap(Vector3 world, float halfWidth, float halfDepth, Rect area)
        {
            float u = Mathf.InverseLerp(-halfWidth, halfWidth, world.x);
            float v = Mathf.InverseLerp(-halfDepth, halfDepth, world.z);
            return new Vector2(area.x + u * area.width, area.yMax - v * area.height);
        }

        static GUIStyle _title, _small;

        public static void Draw(PlayerStats player)
        {
            var loader = MapLoader.Instance;
            if (loader == null || loader.Current == null) return;
            var map = loader.Current;
            EnsureStyles();

            var old = GUI.matrix;
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            var panel = PanelRect(Width, 1080f);   // 1080 기준 좌표

            Fill(panel, new Color(0.54f, 0.62f, 0.72f, 0.95f));
            Fill(new Rect(panel.x + 4, panel.y + 4, panel.width - 8, TitleH - 8), Color.white);
            GUI.Label(new Rect(panel.x + 14, panel.y + 4, panel.width - 20, TitleH - 8), map.name, _title);

            var area = MapArea(panel);
            Fill(area, new Color(0.08f, 0.09f, 0.12f, 0.95f));
            var ground = MapBuilder.Hex(map.theme.ground, Color.gray);
            Fill(new Rect(area.x + 3, area.y + 3, area.width - 6, area.height - 6), Color.Lerp(ground, Color.black, 0.35f));

            foreach (var p in map.pieces)
            {
                if (p.kind != "box" || !p.collider) continue;
                for (int i = 0; i < Mathf.Max(1, p.repeat); i++)
                {
                    float x = p.x + p.stepX * i, z = p.z + p.stepZ * i;
                    // 맵 바깥의 벽은 그리지 않는다.
                    if (Mathf.Abs(x) > map.halfWidth || Mathf.Abs(z) > map.halfDepth) continue;
                    var a = ToMap(new Vector3(x - p.sx / 2f, 0, z + p.sz / 2f), map.halfWidth, map.halfDepth, area);
                    var b = ToMap(new Vector3(x + p.sx / 2f, 0, z - p.sz / 2f), map.halfWidth, map.halfDepth, area);
                    Fill(Rect.MinMaxRect(a.x, a.y, b.x, b.y), new Color(0.78f, 0.62f, 0.42f));
                }
            }

            foreach (var p in map.portals)
                Dot(ToMap(new Vector3(p.x, 0, p.z), map.halfWidth, map.halfDepth, area), 14f, new Color(0.45f, 0.9f, 1f), area);
            foreach (var e in Enemy.All)
                if (!e.Dead) Dot(ToMap(e.transform.position, map.halfWidth, map.halfDepth, area), 9f, new Color(1f, 0.3f, 0.3f), area);
            Dot(ToMap(player.transform.position, map.halfWidth, map.halfDepth, area), 12f, new Color(1f, 0.92f, 0.2f), area);

            float ly = panel.yMax - LegendH + 4;
            Legend(panel.x + 14, ly, new Color(1f, 0.92f, 0.2f), "나");
            Legend(panel.x + 74, ly, new Color(1f, 0.3f, 0.3f), "몬스터");
            Legend(panel.x + 174, ly, new Color(0.45f, 0.9f, 1f), "포탈");
            GUI.Label(new Rect(panel.xMax - 90, ly - 2, 80, 22), "M 닫기", _small);
            GUI.matrix = old;
        }

        static void Legend(float x, float y, Color c, string text)
        {
            Fill(new Rect(x, y + 4, 11, 11), c);
            GUI.Label(new Rect(x + 17, y - 2, 70, 22), text, _small);
        }

        static void Dot(Vector2 at, float size, Color c, Rect area)
        {
            float x = Mathf.Clamp(at.x - size / 2f, area.x, area.xMax - size), y = Mathf.Clamp(at.y - size / 2f, area.y, area.yMax - size);
            Fill(new Rect(x - 1, y - 1, size + 2, size + 2), Color.black);
            Fill(new Rect(x, y, size, size), c);
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            _title.normal.textColor = new Color(0.12f, 0.12f, 0.12f);
            _small = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _small.normal.textColor = Color.white;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}

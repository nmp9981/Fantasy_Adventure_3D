using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>Q 키로 여닫는 퀘스트창. 왼쪽은 상태 탭과 목록, 오른쪽은 고른 퀘스트의 조건과 진행.</summary>
    public static class QuestWindow
    {
        /// <summary>틀 그림(655 × 446)을 몇 배로 그리는가(1024 높이 기준).</summary>
        const float Scale = 1.4f;
        const float FrameW = 655f, FrameH = 446f;
        public static readonly string[] Tabs = { "시작가능", "진행중", "완료" };
        static readonly float[] TabX = { 8f, 115f, 222f };

        /// <summary>고른 탭(Tabs 의 순서).</summary>
        public static int Tab;
        /// <summary>고른 퀘스트 id. 지금 탭에 없으면 첫 줄을 보여 준다.</summary>
        public static string Selected;

        static GUIStyle _row, _title, _level, _goal;

        /// <summary>탭에 보일 퀘스트. 진행중에는 보고만 남은 것도 들어간다.</summary>
        public static List<QuestData> InTab(QuestLog log, int tab) => log.Db.quests.FindAll(q =>
        {
            var state = log.StateOf(q);
            return tab == 0 ? state == QuestState.Available
                 : tab == 1 ? state == QuestState.Active || state == QuestState.Ready
                 : state == QuestState.Done;
        });

        public static Rect PanelRect(float screenWidth) =>
            new Rect(Mathf.Round((screenWidth - FrameW * Scale) / 2f), 130f, FrameW * Scale, FrameH * Scale);

        static Rect At(Rect panel, float x, float y, float w, float h) =>
            new Rect(panel.x + x * Scale, panel.y + y * Scale, w * Scale, h * Scale);

        public static void Draw(PlayerStats player, float screenWidth)
        {
            EnsureStyles();
            var log = player.Quests;
            var panel = PanelRect(screenWidth);
            var frame = ItemUi.Icon("quest_window");
            if (frame != null) GUI.DrawTexture(panel, frame);

            for (int i = 0; i < Tabs.Length; i++)
            {
                var tab = At(panel, TabX[i], 42, 99, 26);
                // 고르지 않은 탭은 흐리게 덮는다.
                if (i != Tab) Fill(tab, new Color(0.45f, 0.45f, 0.55f, 0.4f));
                if (GUI.Button(tab, GUIContent.none, GUIStyle.none)) Tab = i;
            }

            var list = InTab(log, Tab);
            var shown = list.Find(q => q.id == Selected) ?? (list.Count > 0 ? list[0] : null);
            var row = ItemUi.Icon("quest_row");
            for (int i = 0; i < list.Count && i < 11; i++)
            {
                var r = At(panel, 9, 80 + i * 29, 311, 23);
                if (row != null) GUI.DrawTexture(r, row);
                if (list[i] == shown) Fill(At(panel, 39, 82 + i * 29, 278, 19), new Color(0f, 0f, 0f, 0.07f));
                GUI.Label(At(panel, 49, 80 + i * 29, 260, 23), list[i].name, _row);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Selected = list[i].id;
            }
            if (shown == null) return;

            // 제목 앞의 둥근 초록 점
            var dot = At(panel, 342, 71, 7, 9);
            GUI.DrawTexture(dot, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.35f, 0.95f, 0.45f), 0f, dot.width / 2f);
            GUI.Label(At(panel, 361, 64, 270, 26), shown.name, _title);
            GUI.Label(At(panel, 361, 94, 160, 20), $"Lv.{shown.level} 이상", _level);
            for (int i = 0; i < shown.goals.Count; i++)
            {
                var goal = shown.goals[i];
                GUI.Label(At(panel, 349, 182 + i * 26, 290, 22), $"{log.Db.NameOf(goal.kind)} ({log.Count(shown, i)}/{goal.count})", _goal);
            }
        }

        static void EnsureStyles()
        {
            if (_row != null) return;
            _row = Style(24, TextAnchor.MiddleLeft, new Color(0.22f, 0.22f, 0.22f), false);
            _title = Style(29, TextAnchor.MiddleLeft, Color.white, true);
            _level = Style(23, TextAnchor.MiddleLeft, Color.white, false);
            _goal = Style(24, TextAnchor.MiddleLeft, new Color(0.22f, 0.22f, 0.22f), false);
        }

        static GUIStyle Style(int size, TextAnchor anchor, Color color, bool bold)
        {
            var st = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = false, padding = new RectOffset(0, 0, 0, 0) };
            if (bold) st = UiFont.AsBold(st);
            st.normal.textColor = st.hover.textColor = color;
            return st;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}

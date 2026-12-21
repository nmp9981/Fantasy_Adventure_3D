using UnityEngine;

namespace Fantasy.UI
{
    /// <summary>화면 글꼴 Pretendard(SIL OFL 1.1, Resources/Fonts). OnGUI 를 그리기 전에 Apply() 를 부른다.</summary>
    public static class UiFont
    {
        static Font _regular, _bold;

        public static Font Regular => _regular != null ? _regular : _regular = Resources.Load<Font>("Fonts/Pretendard-Regular");
        public static Font Bold => _bold != null ? _bold : _bold = Resources.Load<Font>("Fonts/Pretendard-Bold");

        /// <summary>IMGUI 기본 글꼴을 Pretendard 로 바꾼다. OnGUI 안에서만 부른다.</summary>
        public static void Apply()
        {
            if (Regular != null) GUI.skin.font = Regular;
        }

        /// <summary>style 을 Pretendard Bold 로 만든다. 가짜 굵게 대신 굵은 글꼴 파일을 쓴다.</summary>
        public static GUIStyle AsBold(GUIStyle style)
        {
            if (Bold == null) { style.fontStyle = FontStyle.Bold; return style; }
            style.font = Bold; style.fontStyle = FontStyle.Normal;
            return style;
        }
    }
}

using UnityEngine;
using Fantasy.Combat;

namespace Fantasy.UI
{
    /// <summary>O 키로 여는 소리 설정 창: 배경 음악 끄기·켜기, 배경 음악과 효과음의 음량.</summary>
    public static class SoundWindow
    {
        const float Width = 420f, Height = 240f, Top = 260f;
        static GUIStyle _title, _label, _button;

        /// <summary>HUD 좌표(높이 1024)에서 창의 자리.</summary>
        public static Rect PanelRect(float screenWidth) => new Rect((screenWidth - Width) / 2f, Top, Width, Height);

        /// <summary>창을 그린다. 닫기를 누르면 false.</summary>
        public static bool Draw(float screenWidth)
        {
            _title ??= UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter });
            _label ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleLeft };
            _button ??= new GUIStyle(GUI.skin.button) { fontSize = 18 };

            var p = PanelRect(screenWidth);
            var back = GUI.color;
            GUI.color = new Color(0.1f, 0.12f, 0.18f, 0.92f); GUI.DrawTexture(p, Texture2D.whiteTexture); GUI.color = back;
            GUI.Label(new Rect(p.x, p.y + 10, p.width, 32), "소리 설정", _title);

            if (GUI.Button(new Rect(p.x + 24, p.y + 56, p.width - 48, 36), SoundSettings.BgmOn ? "배경 음악 끄기" : "배경 음악 켜기", _button))
                SoundSettings.BgmOn = !SoundSettings.BgmOn;
            SoundSettings.BgmVolume = Slider(p, 108, "배경 음악", SoundSettings.BgmVolume);
            float sfx = Slider(p, 144, "효과음", SoundSettings.SfxVolume);
            SoundSettings.SfxVolume = sfx;

            if (!GUI.Button(new Rect(p.center.x - 60, p.yMax - 48, 120, 34), "닫기", _button)) return true;
            PlayerPrefs.Save();
            return false;
        }

        static float Slider(Rect p, float y, string name, float value)
        {
            GUI.Label(new Rect(p.x + 24, p.y + y, 100, 28), name, _label);
            float next = GUI.HorizontalSlider(new Rect(p.x + 130, p.y + y + 9, 200, 20), value, 0f, 1f);
            GUI.Label(new Rect(p.x + 342, p.y + y, 70, 28), Mathf.RoundToInt(next * 100f) + "%", _label);
            return next;
        }
    }
}

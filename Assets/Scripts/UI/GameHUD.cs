using UnityEngine;
using UnityEngine.InputSystem;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>직업 선택 화면과 HP/MP/EXP 표시. F5 저장, F9 불러오기. (임시 OnGUI 구현)</summary>
    public class GameHUD : MonoBehaviour
    {
        public PlayerStats player;
        string _msg; float _msgUntil;

        /// <summary>장면에 연결이 비어 있어도 플레이어를 스스로 찾는다.</summary>
        void EnsurePlayer()
        {
            if (player == null) player = FindFirstObjectByType<PlayerStats>();
        }

        void Update()
        {
            EnsurePlayer();
            var kb = Keyboard.current;
            if (kb == null || player == null || !player.Ready) return;
            if (kb.f5Key.wasPressedThisFrame) { player.Save(); Toast("저장했습니다"); }
            if (kb.f9Key.wasPressedThisFrame) Toast(player.LoadSaved() ? "불러왔습니다" : "저장 파일이 없습니다");
            if (player.Dead && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) player.Respawn();
        }

        void Toast(string m) { _msg = m; _msgUntil = Time.time + 2f; }

        void OnGUI()
        {
            EnsurePlayer();
            if (player == null) return;
            float s = Screen.height / 1024f * 1.0f; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float W = Screen.width / s;

            if (!player.Ready) { DrawSelect(W); return; }

            GUI.Box(new Rect(20, 20, 360, 118), "");
            GUI.Label(new Rect(32, 26, 340, 24), $"{player.Class.name}  Lv.{player.Level}");
            Bar(32, 54, 336, "HP", player.Hp, player.MaxHp, new Color(0.9f, 0.25f, 0.25f));
            Bar(32, 80, 336, "MP", player.Mp, player.MaxMp, new Color(0.3f, 0.5f, 0.95f));
            long need = player.Exp.NeedFor(player.Level);
            Bar(32, 106, 336, "EXP", player.CurExp, need == 0 ? 1 : need, new Color(0.95f, 0.8f, 0.2f));

            GUI.Label(new Rect(20, 144, 600, 24), "방향키 이동(↑↓ 깊이) / Space·Alt 점프 / Z·X 스킬 / 왼쪽 Ctrl 공격 / 휠 카메라 거리 / F5 저장 / F9 불러오기");
            DrawSkillBar(W);

            if (player.Dead)
            {
                GUI.Box(new Rect(W / 2 - 160, 360, 320, 130), "\n부활하시겠습니까?\n(HP·MP 50%로 부활)");
                if (GUI.Button(new Rect(W / 2 - 50, 440, 100, 36), "확인")) player.Respawn();
            }
            if (Time.time < _msgUntil) GUI.Box(new Rect(W / 2 - 100, 60, 200, 30), _msg);
        }

        /// <summary>화면 아래 가운데의 스킬 슬롯. 잠김·MP 부족·쿨다운을 어둡게/막대로 표시한다.</summary>
        void DrawSkillBar(float W)
        {
            var skills = player.GetComponent<PlayerSkills>();
            if (skills == null) return;
            const float w = 150, h = 64, gap = 10;
            int n = skills.Count;
            float x0 = W / 2 - (n * w + (n - 1) * gap) / 2f, y = 1024 - 90;
            for (int i = 0; i < n; i++)
            {
                var sk = skills.Get(i);
                var r = new Rect(x0 + i * (w + gap), y, w, h);
                bool locked = !skills.IsUnlocked(i);
                bool noMp = player.Mp < sk.mpCost;
                var old = GUI.color;
                GUI.color = locked || noMp ? new Color(1, 1, 1, 0.45f) : Color.white;
                GUI.Box(r, locked ? $"[{sk.key}] Lv.{sk.unlockLevel} 해금" : $"[{sk.key}] {sk.name}\nMP {sk.mpCost}");
                GUI.color = old;
                float cd = skills.CooldownLeft(i);
                if (cd > 0f)
                {
                    GUI.color = new Color(0, 0, 0, 0.6f);
                    GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(cd / sk.cooldown), r.height), Texture2D.whiteTexture);
                    GUI.color = old;
                    GUI.Label(new Rect(r.x + 6, r.y + h - 22, 60, 20), cd.ToString("0.0"));
                }
            }
        }

        void DrawSelect(float W)
        {
            GUI.Box(new Rect(W / 2 - 260, 200, 520, 460), "직업을 선택하세요");
            float y = 250;
            foreach (var c in player.Db.classes)
            {
                string jobs = string.Join(", ", c.jobs.ConvertAll(j => j.name));
                if (GUI.Button(new Rect(W / 2 - 240, y, 480, 70), $"{c.name}\n(전직: {jobs})"))
                    player.StartNew(c.id);
                y += 82;
            }
            if (SaveSystemHasFile() && GUI.Button(new Rect(W / 2 - 240, y + 4, 480, 40), "이어하기"))
                player.LoadSaved();
        }

        static bool SaveSystemHasFile() => Fantasy.Data.SaveSystem.Exists();

        static void Bar(float x, float y, float w, string label, float v, float max, Color c)
        {
            GUI.Label(new Rect(x, y - 3, 40, 20), label);
            var bg = new Rect(x + 40, y, w - 40, 16);
            var old = GUI.color; GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(bg, Texture2D.whiteTexture);
            GUI.color = c; GUI.DrawTexture(new Rect(bg.x, bg.y, bg.width * Mathf.Clamp01(v / max), bg.height), Texture2D.whiteTexture);
            GUI.color = Color.white; GUI.Label(new Rect(bg.x + 4, bg.y - 3, bg.width, 20), $"{(int)v}/{(int)max}");
            GUI.color = old;
        }
    }
}

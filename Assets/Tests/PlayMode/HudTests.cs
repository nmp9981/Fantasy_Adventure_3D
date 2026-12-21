using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.UI;

namespace Fantasy.Tests
{
    public class HudTests
    {
        [Test]
        public void StatusSlots_FillTheBottom_WithoutOverlap()
        {
            var slots = GameHUD.StatusSlots(1920f);
            Assert.AreEqual(6, slots.Length, "레벨, 이름, HP, MP, EXP, 빈칸");
            float x = 0f;
            foreach (var r in slots)
            {
                Assert.AreEqual(x, r.x, 0.01f);
                Assert.AreEqual(1024f, r.yMax, 0.01f, "화면 맨 아래에 붙어야 한다");
                x = r.xMax;
            }
            Assert.AreEqual(1920f, x, 0.01f);
        }

        [UnityTest]
        public IEnumerator CharacterName_IsCleaned_AndKeptInSave()
        {
            var go = new GameObject("NameTest");
            go.AddComponent<CharacterController>();
            var s = go.AddComponent<Fantasy.Player.PlayerStats>();
            yield return null;

            s.StartNew("warrior", "   ");
            Assert.AreEqual(Fantasy.Player.PlayerStats.DefaultName, s.CharacterName);
            s.StartNew("warrior", "  아주아주아주아주긴이름입니다  ");
            Assert.AreEqual(Fantasy.Player.PlayerStats.MaxNameLength, s.CharacterName.Length);
            s.StartNew("warrior", " 시그마 ");
            var save = s.ToSave();
            s.StartNew("mage");
            s.ApplySave(save);
            Assert.AreEqual("시그마", s.CharacterName);
            save.name = "";                                     // 이름이 없던 예전 저장 파일
            s.ApplySave(save);
            Assert.AreEqual(Fantasy.Player.PlayerStats.DefaultName, s.CharacterName);
            Object.DestroyImmediate(go);
        }

        /// <summary>HUD 는 화면에 직접 그려서, 창이 있는 에디터(-batchmode 없이)에서만 찍힌다.</summary>
        [UnityTest]
        public IEnumerator Screenshot_Hud()
        {
            var dir = System.Environment.GetEnvironmentVariable("FANTASY_HUD_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || Application.isBatchMode) Assert.Ignore("FANTASY_HUD_SHOT_DIR 이 없거나 배치 모드면 건너뜀");
            yield return FieldHelper.Open("forest");
            var s = FieldHelper.Stats;
            yield return new WaitForSeconds(0.3f);
            if (!s.Ready) yield return Capture(dir, "select.png");
            s.StartNew("warrior", "시그마");
            s.AddExp(3);
            s.Hp = s.MaxHp * 2 / 3; s.Mp = s.MaxMp / 2;
            yield return new WaitForSeconds(0.5f);
            yield return Capture(dir, "hud.png");
        }

        static IEnumerator Capture(string dir, string file)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}

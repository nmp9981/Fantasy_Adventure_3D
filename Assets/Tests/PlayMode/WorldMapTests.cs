using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Fantasy.Data;
using Fantasy.UI;
using Fantasy.World;

namespace Fantasy.Tests
{
    /// <summary>월드맵: 데이터가 실제 맵·포탈과 같은지, W 키로 여닫히는지.</summary>
    public class WorldMapTests
    {
        static string Pair(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "-" + b : b + "-" + a;

        [Test]
        public void Data_Has100Maps_WithTheSameLinksAsThePortals()
        {
            var data = WorldMapData.Load();
            Assert.IsNotNull(data);
            Assert.AreEqual(100, data.maps.Length);
            Assert.AreEqual(100, data.maps.Select(m => m.id).Distinct().Count());
            Assert.AreEqual(6, data.maps.Count(m => m.town));

            var portals = new HashSet<string>();
            foreach (var node in data.maps)
            {
                var asset = Resources.Load<TextAsset>("Maps/" + node.id);
                Assert.IsNotNull(asset, node.id);
                var map = JsonUtility.FromJson<MapData>(asset.text);
                Assert.AreEqual(map.name, node.name, node.id);
                foreach (var p in map.portals) portals.Add(Pair(node.id, p.target));
            }
            CollectionAssert.AreEquivalent(portals, data.links.Select(l => Pair(l.a, l.b)).ToArray());
        }

        [Test]
        public void SleepywoodArea_ShowsOnlyTheTown()
        {
            var data = WorldMapData.Load();
            var area = data.maps.Where(m => m.region == data.Find("sleepywood").region).ToArray();
            CollectionAssert.AreEqual(new[] { "sleepywood" }, area.Where(m => WorldMapWindow.Shown(m, "kerning")).Select(m => m.id).ToArray());
            Assert.IsTrue(data.maps.Except(area).All(m => !m.hidden), "다른 지역은 그대로");
            Assert.IsTrue(WorldMapWindow.Shown(data.Find("anthill"), "anthill"), "그곳에 있으면 현재 위치가 보인다");
        }

        [Test]
        public void Nodes_StayInsideTheMapArea_AndDoNotOverlap()
        {
            var data = WorldMapData.Load();
            var area = WorldMapWindow.MapArea(WorldMapWindow.PanelRect(1820f));   // 16:9 화면
            var at = data.maps.Select(m => WorldMapWindow.ToArea(data, m, area)).ToArray();
            for (int i = 0; i < at.Length; i++)
            {
                Assert.IsTrue(area.Contains(at[i]), data.maps[i].id);
                for (int j = i + 1; j < at.Length; j++)
                    Assert.Greater(Vector2.Distance(at[i], at[j]), 32f, $"{data.maps[i].id} 와 {data.maps[j].id}");
            }
        }

        [UnityTest]
        public IEnumerator WKey_OpensAndCloses_AndScreenshots()
        {
            yield return FieldHelper.Open("kerning");
            var s = FieldHelper.Stats; s.StartNew("warrior");
            var kb = InputSystem.AddDevice<Keyboard>();
            var hud = Object.FindFirstObjectByType<GameHUD>();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            IEnumerator Press(Key key)
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(key)); yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
            }

            yield return Press(Key.W);
            Assert.IsTrue(hud.WorldMapOpen);

            var dir = System.Environment.GetEnvironmentVariable("FANTASY_HUD_SHOT_DIR");
            if (!string.IsNullOrEmpty(dir) && !Application.isBatchMode)
            {
                Directory.CreateDirectory(dir);
                yield return new WaitForSeconds(0.5f);
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, "worldmap.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }

            yield return Press(Key.Escape);
            Assert.IsFalse(hud.WorldMapOpen, "Esc 로 닫힌다");
            yield return Press(Key.W);
            yield return Press(Key.W);
            Assert.IsFalse(hud.WorldMapOpen, "W 를 다시 누르면 닫힌다");
            InputSystem.RemoveDevice(kb);
        }
    }
}

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Data;
using Fantasy.World;

namespace Fantasy.Tests
{
    public class BgmTests
    {
        float _bgm, _sfx; bool _on;

        // 설정은 이 컴퓨터에 남으므로 테스트 뒤에 되돌린다.
        [SetUp] public void Keep() { _bgm = SoundSettings.BgmVolume; _sfx = SoundSettings.SfxVolume; _on = SoundSettings.BgmOn; }
        [TearDown] public void Restore() { SoundSettings.BgmVolume = _bgm; SoundSettings.SfxVolume = _sfx; SoundSettings.BgmOn = _on; }

        [UnityTest]
        public IEnumerator VolumeAndMute_ApplyToTheMusic()
        {
            yield return FieldHelper.Open("henesys");
            SoundSettings.BgmOn = true; SoundSettings.BgmVolume = 1f;
            yield return new WaitForSeconds(1.8f);
            var source = Object.FindFirstObjectByType<Bgm>().GetComponents<AudioSource>().First(a => a.isPlaying);
            Assert.AreEqual(Bgm.Volume, source.volume, 0.01f);
            SoundSettings.BgmVolume = 0.5f; yield return null; yield return null;
            Assert.AreEqual(Bgm.Volume * 0.5f, source.volume, 0.01f);
            SoundSettings.BgmOn = false; yield return null; yield return null;
            Assert.AreEqual(0f, source.volume);
            SoundSettings.BgmOn = true; yield return null; yield return null;
            Assert.AreEqual(Bgm.Volume * 0.5f, source.volume, 0.01f, "다시 켜면 설정한 음량으로 돌아온다");
            SoundSettings.SfxVolume = 3f;
            Assert.AreEqual(1f, SoundSettings.SfxVolume, "음량은 0~1 로 제한한다");
        }

        [Test]
        public void EveryMap_HasATrack()
        {
            var data = WorldMapData.Load();
            foreach (var map in data.maps)
            {
                var track = Bgm.TrackFor(map.id);
                Assert.IsNotNull(Resources.Load<AudioClip>("Bgm/" + track), map.id + " 의 곡 " + track + " 이 없다");
            }
            // 마을 6곡 + 지역 6곡
            Assert.AreEqual(12, data.maps.Select(m => Bgm.TrackFor(m.id)).Distinct().Count());
        }

        [UnityTest]
        public IEnumerator MovingBetweenMaps_ChangesTrack_OnlyWhenRegionChanges()
        {
            yield return FieldHelper.Open("henesys");
            Assert.AreEqual("henesys", Bgm.Current);
            MapLoader.Instance.Load("s03");
            Assert.AreEqual("field_0", Bgm.Current);
            var source = Object.FindFirstObjectByType<Bgm>().GetComponents<AudioSource>().First(a => a.isPlaying && a.clip.name == "field_0");
            yield return new WaitForSeconds(0.3f);
            int at = source.timeSamples;
            MapLoader.Instance.Load("s04");                       // 같은 지역이면 처음부터 다시 틀지 않는다
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual("field_0", Bgm.Current);
            Assert.GreaterOrEqual(source.timeSamples, at);
            MapLoader.Instance.Load("forest");
            Assert.AreEqual("forest", Bgm.Current);
        }
    }
}

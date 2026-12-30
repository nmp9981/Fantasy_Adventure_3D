using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Data;
using Fantasy.World;

namespace Fantasy.Tests
{
    public class BgmTests
    {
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

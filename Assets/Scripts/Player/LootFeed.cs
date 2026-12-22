using System.Collections.Generic;

namespace Fantasy.Player
{
    /// <summary>방금 얻은 것을 알리는 줄. 먼저 얻은 것이 앞에 있고, Seconds 가 지나면 사라진다.</summary>
    public class LootFeed
    {
        public const float Seconds = 1f;
        readonly List<(string text, float at)> _lines = new List<(string, float)>();

        /// <summary>now 시각에 줄 하나를 더한다.</summary>
        public void Add(string text, float now)
        {
            Trim(now);
            _lines.Add((text, now));
        }

        /// <summary>now 시각에 아직 보여야 하는 줄. 먼저 얻은 순서다.</summary>
        public List<string> At(float now)
        {
            Trim(now);
            return _lines.ConvertAll(l => l.text);
        }

        public void Clear() => _lines.Clear();

        void Trim(float now) => _lines.RemoveAll(l => now - l.at >= Seconds);
    }
}

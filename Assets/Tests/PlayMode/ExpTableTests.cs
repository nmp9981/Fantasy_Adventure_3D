using NUnit.Framework;
using Fantasy.Data;

namespace Fantasy.Tests
{
    public class ExpTableTests
    {
        [Test]
        public void UpToLv19_FollowsTheSheet_ThenGrowsFivePercent()
        {
            var table = ExpTable.Load(100);
            Assert.IsTrue(table.FromFile, "Resources/Game/exp.json 을 읽는다");
            var sheet = new long[] { 12, 20, 36, 60, 92, 130, 180, 270, 480, 720, 1100, 1480, 1880, 2470, 2840, 3266, 3755, 4318, 4965 };
            long total = 0;
            for (int level = 1; level <= sheet.Length; level++)
            {
                Assert.AreEqual(sheet[level - 1], table.NeedFor(level), $"Lv.{level}");
                if (level < 19) total += table.NeedFor(level);
            }
            Assert.AreEqual(23109, total, "표의 Lv.19 누적 경험치");
            for (int level = 20; level < 100; level++)
                Assert.AreEqual(table.NeedFor(level - 1) * 105 / 100, table.NeedFor(level), $"Lv.{level}");
            Assert.AreEqual(0, table.NeedFor(100), "만렙");
        }
    }
}

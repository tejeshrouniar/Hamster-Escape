using HamsterEscape.Data;
using HamsterEscape.Interaction;
using NUnit.Framework;

namespace HamsterEscape.Tests.EditMode
{
    public sealed class CardboardPatternTests
    {
        [Test]
        public void Parse_ValidRows_MapsStatesAndTopToBottomY()
        {
            string[] rows =
            {
                "R.A",
                "NW."
            };

            CardboardPattern.Cell[] cells = CardboardPattern.Parse(rows, out int width, out int height);

            Assert.AreEqual(3, width);
            Assert.AreEqual(2, height);

            // Bottom row (y=0): N, W, Removed
            Assert.AreEqual(CardboardTileState.Normal, cells[0].State);
            Assert.AreEqual(CardboardTileState.Wet, cells[1].State);
            Assert.AreEqual(CardboardTileState.Removed, cells[2].State);

            // Top row (y=1): R, Removed, Taped('A')
            Assert.AreEqual(CardboardTileState.Reinforced, cells[3].State);
            Assert.AreEqual(CardboardTileState.Removed, cells[4].State);
            Assert.AreEqual(CardboardTileState.Taped, cells[5].State);
            Assert.AreEqual('A', cells[5].TapeGroup);
        }

        [Test]
        public void ChewProgress_CompletesAndDecays()
        {
            var progress = new ChewProgress();
            Assert.IsFalse(progress.TickChew(0.325f, 0.65f));
            Assert.AreEqual(0.5f, progress.Normalized, 0.01f);

            progress.TickDecay(0.125f, 0.25f);
            Assert.AreEqual(0f, progress.Normalized, 0.01f);

            Assert.IsTrue(progress.TickChew(0.65f, 0.65f));
            Assert.IsTrue(progress.IsComplete);
        }
    }
}

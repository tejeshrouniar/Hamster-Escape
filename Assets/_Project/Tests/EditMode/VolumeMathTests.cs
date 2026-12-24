using HamsterEscape.Utilities;
using NUnit.Framework;

namespace HamsterEscape.Tests.EditMode
{
    public sealed class VolumeMathTests
    {
        [Test]
        public void LinearToDecibels_ZeroAndBelowThreshold_ReturnsMinDecibels()
        {
            Assert.AreEqual(VolumeMath.MinDecibels, VolumeMath.LinearToDecibels(0f), 0.001f);
            Assert.AreEqual(VolumeMath.MinDecibels, VolumeMath.LinearToDecibels(-0.5f), 0.001f);
            Assert.AreEqual(VolumeMath.MinDecibels, VolumeMath.LinearToDecibels(0.0001f), 0.001f);
        }

        [Test]
        public void LinearToDecibels_One_ReturnsZero()
        {
            Assert.AreEqual(0f, VolumeMath.LinearToDecibels(1f), 0.001f);
            Assert.AreEqual(0f, VolumeMath.LinearToDecibels(2f), 0.001f);
        }

        [Test]
        public void LinearToDecibels_Half_ReturnsApproxMinusSix()
        {
            Assert.AreEqual(-6.0206f, VolumeMath.LinearToDecibels(0.5f), 0.01f);
        }

        [Test]
        public void LinearToDecibels_NaNOrInfinity_ReturnsMinDecibels()
        {
            Assert.AreEqual(VolumeMath.MinDecibels, VolumeMath.LinearToDecibels(float.NaN), 0.001f);
            Assert.AreEqual(VolumeMath.MinDecibels, VolumeMath.LinearToDecibels(float.PositiveInfinity), 0.001f);
        }
    }
}

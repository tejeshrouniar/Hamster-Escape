using HamsterEscape.Puzzle;
using NUnit.Framework;

namespace HamsterEscape.Tests.EditMode
{
    public sealed class WheelChargeModelTests
    {
        [Test]
        public void Tick_ChargesInFourSecondsAndLatches()
        {
            var model = new WheelChargeModel(chargeSeconds: 4f, graceSeconds: 1f, decayPerSecond: 0.25f);

            Assert.IsFalse(model.Tick(2f, isRunning: true));
            Assert.AreEqual(0.5f, model.NormalizedCharge, 0.001f);
            Assert.IsFalse(model.IsLatched);

            Assert.IsTrue(model.Tick(2f, isRunning: true));
            Assert.AreEqual(1f, model.NormalizedCharge, 0.001f);
            Assert.IsTrue(model.IsLatched);

            // Once latched, stays latched even if not running.
            Assert.IsFalse(model.Tick(5f, isRunning: false));
            Assert.AreEqual(1f, model.NormalizedCharge, 0.001f);
        }

        [Test]
        public void Tick_GracePeriodHoldsChargeBeforeDecaying()
        {
            var model = new WheelChargeModel(chargeSeconds: 4f, graceSeconds: 1f, decayPerSecond: 0.5f);

            model.Tick(2f, isRunning: true);
            Assert.AreEqual(0.5f, model.NormalizedCharge, 0.001f);

            // Within 1 s grace -> no decay.
            model.Tick(0.8f, isRunning: false);
            Assert.AreEqual(0.5f, model.NormalizedCharge, 0.001f);

            // Past grace -> decays.
            model.Tick(0.5f, isRunning: false);
            Assert.Less(model.NormalizedCharge, 0.5f);
        }
    }
}

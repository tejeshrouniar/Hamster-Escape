using HamsterEscape.Utilities;
using NUnit.Framework;
using UnityEngine;

namespace HamsterEscape.Tests.EditMode
{
    public sealed class SafeAreaMathTests
    {
        [Test]
        public void ComputeNormalizedAnchors_ValidInsetRect_ReturnsNormalizedBounds()
        {
            var rect = new Rect(100f, 50f, 1720f, 980f);
            SafeAreaMath.ComputeNormalizedAnchors(rect, 1920, 1080, out Vector2 min, out Vector2 max);

            Assert.AreEqual(100f / 1920f, min.x, 0.0001f);
            Assert.AreEqual(50f / 1080f, min.y, 0.0001f);
            Assert.AreEqual(1820f / 1920f, max.x, 0.0001f);
            Assert.AreEqual(1030f / 1080f, max.y, 0.0001f);
        }

        [Test]
        public void ComputeNormalizedAnchors_ZeroOrInvalid_FallsBackToFullScreen()
        {
            SafeAreaMath.ComputeNormalizedAnchors(Rect.zero, 0, 0, out Vector2 min, out Vector2 max);
            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);
        }
    }
}

using HamsterEscape.Core;
using HamsterEscape.Utilities;
using NUnit.Framework;

namespace HamsterEscape.Tests.EditMode
{
    public sealed class PromptFormatterTests
    {
        [Test]
        public void Format_KeyboardMouse_ReplacesAllTokens()
        {
            string result = PromptFormatter.Format("Hold {Chew} or {Jump} with {Move}/{Aim}, {Interact}, {Pause}", InputDeviceKind.KeyboardMouse);
            Assert.AreEqual("Hold [J / Left click] or [Space] with [A/D or arrows]/[WASD], [E], [Esc]", result);
        }

        [Test]
        public void Format_Gamepad_ReplacesAllTokens()
        {
            string result = PromptFormatter.Format("Hold {Chew} or {Jump} with {Move}/{Aim}, {Interact}, {Pause}", InputDeviceKind.Gamepad);
            Assert.AreEqual("Hold [X] or [A] with [Left stick]/[Left stick], [Y], [Start]", result);
        }

        [Test]
        public void Format_Touch_ReplacesAllTokens()
        {
            string result = PromptFormatter.Format("Hold {Chew} or {Jump} with {Move}/{Aim}, {Interact}, {Pause}", InputDeviceKind.Touch);
            Assert.AreEqual("Hold [Chew] or [Jump] with [Stick]/[Stick], [Interact], [Pause]", result);
        }

        [Test]
        public void Format_EmptyOrNull_ReturnsEmpty()
        {
            Assert.AreEqual(string.Empty, PromptFormatter.Format(null, InputDeviceKind.KeyboardMouse));
            Assert.AreEqual(string.Empty, PromptFormatter.Format(string.Empty, InputDeviceKind.Touch));
        }
    }
}

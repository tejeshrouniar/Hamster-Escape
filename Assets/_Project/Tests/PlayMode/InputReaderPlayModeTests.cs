using System.Collections;
using HamsterEscape.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HamsterEscape.Tests.PlayMode
{
    public sealed class InputReaderPlayModeTests
    {
        private GameObject _go;
        private InputReader _reader;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestInputReader");
            _reader = _go.AddComponent<InputReader>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null)
            {
                Object.Destroy(_go);
            }

            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator DisableGameplay_ReturnsNeutralValuesAndClearsTouchState()
        {
            _reader.EnableGameplay();
            _reader.SetTouchMove(new Vector2(1f, 0f));
            _reader.SetTouchChew(true);
            _reader.SetTouchJump(true);

            Assert.AreEqual(InputDeviceKind.Touch, _reader.ActiveDevice);
            Assert.IsTrue(_reader.ChewHeld);
            Assert.IsTrue(_reader.JumpHeld);
            Assert.Greater(_reader.Move.x, 0.5f);

            _reader.DisableGameplay();
            yield return null;

            Assert.AreEqual(Vector2.zero, _reader.Move);
            Assert.IsFalse(_reader.ChewHeld);
            Assert.IsFalse(_reader.JumpHeld);
            Assert.IsFalse(_reader.JumpPressed);
            Assert.IsFalse(_reader.InteractPressed);
            Assert.IsFalse(_reader.PausePressed);
        }

        [Test]
        public void SetActiveDevice_RaisesEventOnlyOnChange()
        {
            int count = 0;
            InputDeviceKind last = InputDeviceKind.KeyboardMouse;
            _reader.ActiveDeviceChanged += device =>
            {
                count++;
                last = device;
            };

            _reader.SetActiveDevice(InputDeviceKind.KeyboardMouse);
            Assert.AreEqual(0, count);

            _reader.SetActiveDevice(InputDeviceKind.Gamepad);
            Assert.AreEqual(1, count);
            Assert.AreEqual(InputDeviceKind.Gamepad, last);

            _reader.SetActiveDevice(InputDeviceKind.Gamepad);
            Assert.AreEqual(1, count);
        }
    }
}

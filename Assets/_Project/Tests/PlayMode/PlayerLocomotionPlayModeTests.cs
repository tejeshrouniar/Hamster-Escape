using System.Collections;
using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HamsterEscape.Tests.PlayMode
{
    public sealed class PlayerLocomotionPlayModeTests
    {
        private sealed class FakeInput : IGameInput
        {
            public Vector2 Move { get; set; }
            public bool JumpHeld { get; set; }
            public bool JumpPressed { get; set; }
            public bool ChewHeld { get; set; }
            public bool InteractPressed { get; set; }
            public InputDeviceKind ActiveDevice => InputDeviceKind.KeyboardMouse;
        }

        private GameObject _floor;
        private GameObject _playerGo;
        private PlayerController _controller;
        private PlayerConfig _config;
        private FakeInput _input;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<PlayerConfig>();
            _input = new FakeInput();

            _floor = new GameObject("Floor");
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0)
            {
                _floor.layer = groundLayer;
            }

            _floor.transform.position = new Vector3(0f, -0.5f, 0f);
            var floorCol = _floor.AddComponent<BoxCollider2D>();
            floorCol.size = new Vector2(20f, 1f);

            _playerGo = new GameObject("TestKittu");
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
            {
                _playerGo.layer = playerLayer;
            }

            _playerGo.transform.position = new Vector3(0f, 0.25f, 0f);
            _controller = _playerGo.AddComponent<PlayerController>();
            _controller.SetTopDownMode(false);
            _controller.SetConfig(_config);
            _controller.SetInput(_input);
        }

        [TearDown]
        public void TearDown()
        {
            if (_playerGo != null)
            {
                Object.Destroy(_playerGo);
            }

            if (_floor != null)
            {
                Object.Destroy(_floor);
            }

            if (_config != null)
            {
                Object.Destroy(_config);
            }

            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator ColliderFitsInsideHalfUnitTunnelWithClearance()
        {
            var col = _playerGo.GetComponent<BoxCollider2D>();
            Assert.Less(col.size.y, 0.5f);
            Assert.GreaterOrEqual(0.5f - col.size.y, 0.10f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MoveRight_AdvancesPlayerPositionAndFacing()
        {
            float startX = _playerGo.transform.position.x;
            _input.Move = Vector2.right;

            for (int i = 0; i < 15; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.Greater(_playerGo.transform.position.x, startX + 0.2f);
            Assert.AreEqual(1, _controller.Facing);
        }

        [UnityTest]
        public IEnumerator Jump_LeavesGroundAndMovesUpward()
        {
            for (int i = 0; i < 5; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            float startY = _playerGo.transform.position.y;
            _input.JumpPressed = true;
            _input.JumpHeld = true;
            yield return null;
            _input.JumpPressed = false;

            for (int i = 0; i < 8; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.Greater(_playerGo.transform.position.y, startY + 0.3f);
        }
    }
}

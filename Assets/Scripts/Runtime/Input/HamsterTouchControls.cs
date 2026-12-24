using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HamsterEscape
{
    /// <summary>
    /// Virtual touch-control state. The on-screen joystick and buttons write into these
    /// fields; <see cref="InputReader" /> reports them as overrides so touch input flows
    /// through the same <c>Gameplay</c> actions as keyboard/gamepad — without needing a
    /// custom <see cref="InputDevice" /> or the internal <see cref="FourCC" /> type.
    /// </summary>
    public static class HamsterTouchControls
    {
        public const uint JumpBit = 1u << 0;
        public const uint InteractBit = 1u << 1;
        public const uint PauseBit = 1u << 2;

        public static Vector2 Move { get; private set; }
        public static bool Jump { get; private set; }
        public static bool Interact { get; private set; }
        public static bool Pause { get; private set; }

        public static void SetMove(Vector2 value)
        {
            Move = Vector2.ClampMagnitude(value, 1f);
        }

        public static void SetJump(bool held)
        {
            Jump = held;
        }

        public static void SetInteract(bool held)
        {
            Interact = held;
        }

        public static void SetPause(bool held)
        {
            Pause = held;
        }

        public static void ResetAll()
        {
            Move = Vector2.zero;
            Jump = false;
            Interact = false;
            Pause = false;
        }
    }
}

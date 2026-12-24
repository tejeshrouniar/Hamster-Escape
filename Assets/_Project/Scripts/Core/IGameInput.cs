using UnityEngine;

namespace HamsterEscape.Core
{
    /// <summary>
    /// Read-only gameplay input contract injected into PlayerController and used by PlayMode tests.
    /// </summary>
    public interface IGameInput
    {
        Vector2 Move { get; }
        bool JumpHeld { get; }
        bool JumpPressed { get; }
        bool ChewHeld { get; }
        bool InteractPressed { get; }
        InputDeviceKind ActiveDevice { get; }
    }
}

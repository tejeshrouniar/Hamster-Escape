using HamsterEscape.Data;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Implemented by objects (such as fallen PushableBoxes) that respond to player respawn (T-205).
    /// </summary>
    public interface IRespawnListener
    {
        void OnPlayerRespawn(RespawnReason reason);
    }
}

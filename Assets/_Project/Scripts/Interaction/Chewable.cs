using HamsterEscape.Data;
using UnityEngine;

namespace HamsterEscape.Interaction
{
    /// <summary>
    /// Base class for anything Kittu can chew (CardboardTile, TapeCorner, ChewableTrigger).
    /// </summary>
    public abstract class Chewable : MonoBehaviour
    {
        public abstract bool CanChew { get; }
        public abstract bool IsBlocked { get; }
        public abstract int Priority { get; }

        public abstract float GetChewDuration(PlayerConfig config);
        public abstract void OnChewProgress(float normalizedProgress);
        public abstract void OnChewCompleted();
    }
}

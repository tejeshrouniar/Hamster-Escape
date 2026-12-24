using UnityEngine;

namespace HamsterEscape
{
    /// <summary>Trigger checkpoint. Touching it makes it the respawn point; visuals switch to the lit variant.</summary>
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private int order;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private SpriteSlot visual;
        [SerializeField] private Sprite[] fallbackOffFrames;
        [SerializeField] private Sprite[] fallbackOnFrames;

        private bool _activated;

        public int Order => order;
        public bool IsActivated => _activated;
        public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position + new Vector3(0f, 0.03f, 0f);

        public void Configure(int checkpointOrder, Transform spawn, SpriteSlot slot, Sprite[] offFrames, Sprite[] onFrames)
        {
            order = checkpointOrder;
            spawnPoint = spawn;
            visual = slot;
            fallbackOffFrames = offFrames;
            fallbackOnFrames = onFrames;
        }

        public void SetActivated(bool activated)
        {
            _activated = activated;
            if (visual != null)
                visual.SetSlot(activated ? AssetKeys.CheckpointOn : AssetKeys.CheckpointOff, activated ? fallbackOnFrames : fallbackOffFrames);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            if (order <= gm.ActiveCheckpointOrder) return;
            gm.ReachCheckpoint(this);
        }
    }
}

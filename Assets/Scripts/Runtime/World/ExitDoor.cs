using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Exit pet door. Interact without the key to get a reminder; with the key it unlocks and completes the level.
    /// </summary>
    public class ExitDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] private SpriteSlot visual;
        [SerializeField] private Sprite[] fallbackClosedFrames;
        [SerializeField] private Sprite[] fallbackOpenFrames;
        [SerializeField] private string lockedPrompt = "Locked - find the brass key!";
        [SerializeField] private string unlockPrompt = "Unlock the pet door and escape!";

        private bool _unlocked;

        public bool IsUnlocked => _unlocked;
        public Vector3 InteractionPoint => transform.position + new Vector3(0f, 1f, 0f);

        public void Configure(SpriteSlot slot, Sprite[] closedFrames, Sprite[] openFrames)
        {
            visual = slot;
            fallbackClosedFrames = closedFrames;
            fallbackOpenFrames = openFrames;
        }

        public string GetPrompt(PlayerController player)
        {
            if (_unlocked) return "";
            var gm = GameManager.Instance;
            if (gm == null) return "";
            return gm.HasKey ? unlockPrompt : lockedPrompt;
        }

        public bool CanInteract(PlayerController player)
        {
            return !_unlocked && enabled && gameObject.activeInHierarchy;
        }

        public void Interact(PlayerController player)
        {
            if (_unlocked) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;

            if (!gm.HasKey)
            {
                AudioManager.Play(SfxId.UiClick, 0.8f);
                gm.ShowToast("It's locked! The brass key is up on the high platform.", 2.0f);
                return;
            }

            _unlocked = true;
            if (visual != null)
                visual.SetSlot(AssetKeys.ExitDoorOpen, fallbackOpenFrames);
            AudioManager.Play(SfxId.Unlock, 0.9f);
            gm.CompleteLevel();
        }
    }
}

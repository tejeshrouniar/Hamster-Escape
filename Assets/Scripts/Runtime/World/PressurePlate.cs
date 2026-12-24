using System;
using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Floor pressure plate. Polls its sensor box in FixedUpdate for the hamster OR the pushable cheese weight.
    /// Standing on it keeps it pressed; linked gates open while pressed.
    /// </summary>
    public class PressurePlate : MonoBehaviour
    {
        [SerializeField] private Vector2 sensorSize = new Vector2(0.9f, 0.42f);
        [SerializeField] private Vector2 sensorOffset = new Vector2(0f, 0.22f);
        [SerializeField] private SpriteSlot visual;
        [SerializeField] private Sprite[] fallbackUpFrames;
        [SerializeField] private Sprite[] fallbackDownFrames;
        [SerializeField] private PuzzleGate[] linkedGates;

        private bool _isPressed;
        private bool _initialized;

        public bool IsPressed => _isPressed;
        public event Action<PressurePlate, bool> PressedChanged;

        public void Configure(SpriteSlot slot, Sprite[] upFrames, Sprite[] downFrames, PuzzleGate[] gates)
        {
            visual = slot;
            fallbackUpFrames = upFrames;
            fallbackDownFrames = downFrames;
            linkedGates = gates;
            _initialized = true;
        }

        private void Start()
        {
            _initialized = true;
            Refresh(true);
        }

        private void FixedUpdate()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Completed) return;
            Refresh(false);
        }

        /// <summary>Re-evaluates the sensor. Returns the current pressed state.</summary>
        public bool Refresh(bool silent)
        {
            Vector2 center = (Vector2)transform.position + sensorOffset;
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, sensorSize, 0f);
            bool nowPressed = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i];
                if (col == null) continue;
                if (col.GetComponentInParent<PushableWeight>() != null ||
                    col.GetComponentInParent<PlayerController>() != null)
                {
                    nowPressed = true;
                    break;
                }
            }
            SetPressed(nowPressed, silent);
            return _isPressed;
        }

        private void SetPressed(bool pressed, bool silent)
        {
            if (_isPressed == pressed) return;
            _isPressed = pressed;
            if (visual != null)
                visual.SetSlot(pressed ? AssetKeys.PlateDown : AssetKeys.PlateUp, pressed ? fallbackDownFrames : fallbackUpFrames);
            if (!silent)
                AudioManager.Play(SfxId.Plate, 0.8f);
            PressedChanged?.Invoke(this, pressed);
            if (linkedGates != null)
            {
                for (int i = 0; i < linkedGates.Length; i++)
                    if (linkedGates[i] != null) linkedGates[i].RefreshFromPlates();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.5f);
            Gizmos.DrawWireCube(transform.position + (Vector3)sensorOffset, sensorSize);
        }
    }
}

using HamsterEscape.Core;
using UnityEngine;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// Heavy 3D roll-up gate powered open by Wheel3D.
    /// </summary>
    public sealed class Gate3D : MonoBehaviour
    {
        [SerializeField] private Vector3 _openOffset = new Vector3(0f, 2.2f, 0f);
        [SerializeField] private float _openDuration = 1.1f;

        private Vector3 _closedPos;
        private bool _isOpen;
        private float _t;

        public bool IsOpen => _isOpen;

        public void OpenGate()
        {
            if (_isOpen) return;
            _isOpen = true;
            GameManager.Instance?.NotifyCaption("[the heavy gate grinds open!]");
        }

        private void Awake()
        {
            _closedPos = transform.position;
        }

        private void Update()
        {
            if (!_isOpen || _t >= 1f) return;
            _t = Mathf.Clamp01(_t + Time.deltaTime / Mathf.Max(0.1f, _openDuration));
            float ease = _t * _t * (3f - 2f * _t);
            transform.position = Vector3.Lerp(_closedPos, _closedPos + _openOffset, ease);

            if (_t >= 1f)
            {
                Collider col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }
        }
    }
}

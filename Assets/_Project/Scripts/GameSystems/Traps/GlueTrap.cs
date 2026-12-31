using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Sticky glue trap! Stepping on or hopping low over it while unbridged IMMEDIATELY sticks
    /// &amp; kills Kittu with Death #6 (Forbidden Snack). Push the sponge pad over it to neutralize safely!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class GlueTrap : HazardBase
    {
        [SerializeField] private bool _isBridged;
        [SerializeField] private Renderer _glueRenderer;
        [SerializeField] private Material _bridgedMat;

        private Material _unbridgedMat;

        public bool IsBridged => _isBridged;

        public void ConfigureVisual(Renderer glueRenderer, Material bridgedMat)
        {
            _glueRenderer = glueRenderer;
            _bridgedMat = bridgedMat;
            if (_glueRenderer != null && _unbridgedMat == null)
            {
                _unbridgedMat = _glueRenderer.sharedMaterial;
            }
        }

        public void SetBridged(bool bridged)
        {
            _isBridged = bridged;
            if (_glueRenderer == null) return;
            if (bridged && _bridgedMat != null)
            {
                _glueRenderer.sharedMaterial = _bridgedMat;
            }
            else if (!bridged && _unbridgedMat != null)
            {
                _glueRenderer.sharedMaterial = _unbridgedMat;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.ForbiddenSnack;
            GetComponent<Collider>().isTrigger = true;
            if (_glueRenderer != null && _unbridgedMat == null)
            {
                _unbridgedMat = _glueRenderer.sharedMaterial;
            }
        }

        private void OnEnable()
        {
            if (TryGetComponent(out Collider col)) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other) => TryCatch(other);
        private void OnTriggerStay(Collider other) => TryCatch(other);

        private void TryCatch(Collider other)
        {
            if (_isBridged || Time.timeScale <= 0f) return;
            if (other.TryGetComponent(out SqueakPlayer player) && !player.IsLocked)
            {
                KillPlayer(player, player.transform.position);
            }
        }
    }
}

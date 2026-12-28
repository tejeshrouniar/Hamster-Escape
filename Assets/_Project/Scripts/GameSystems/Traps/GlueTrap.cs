using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class GlueTrap : HazardBase
    {
        [SerializeField] private bool _isBridged;
        [SerializeField] private Renderer _glueRenderer;
        [SerializeField] private Material _bridgedMat;

        public bool IsBridged => _isBridged;

        public void ConfigureVisual(Renderer glueRenderer, Material bridgedMat)
        {
            _glueRenderer = glueRenderer;
            _bridgedMat = bridgedMat;
        }

        public void SetBridged(bool bridged)
        {
            _isBridged = bridged;
            if (bridged && _glueRenderer != null && _bridgedMat != null)
            {
                _glueRenderer.sharedMaterial = _bridgedMat;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.ForbiddenSnack;
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isBridged) return;
            if (other.TryGetComponent(out SqueakPlayer player))
            {
                KillPlayer(player, player.transform.position);
            }
        }
    }
}

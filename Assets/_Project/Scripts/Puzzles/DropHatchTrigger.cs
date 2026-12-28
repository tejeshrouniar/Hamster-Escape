using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Zone 1B -> Zone 2A Drop Hatch: teleports Kittu smoothly down into the dark Crawlspace (Y=-2m)
    /// and updates the checkpoint &amp; plays whoosh SFX.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class DropHatchTrigger : MonoBehaviour
    {
        [SerializeField] private Transform _destPoint;
        [SerializeField] private AudioClip _whooshClip;

        public void Configure(Transform destPoint, AudioClip whooshClip = null)
        {
            _destPoint = destPoint;
            _whooshClip = whooshClip;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_destPoint == null || !other.TryGetComponent(out GameSystems.SqueakPlayer player)) return;
            if (player.TryGetComponent(out CharacterController cc)) cc.enabled = false;
            player.transform.position = _destPoint.position;
            player.SetCheckpoint(_destPoint.position);
            if (cc != null) cc.enabled = true;
            if (_whooshClip != null) AudioSource.PlayClipAtPoint(_whooshClip, _destPoint.position, 0.85f);
        }
    }
}

using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Crinkly foil chip bag zone (Scene 3B). Normal movement spikes FearMeter;
    /// holding SNEAK/DUCK (C / Ctrl) suppresses noise cleanly!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class StealthNoiseZone : MonoBehaviour
    {
        [SerializeField] private FearMeter _fearMeter;
        [SerializeField] private float _noiseSpikeRate = 0.55f;

        public void Configure(FearMeter fearMeter, float noiseSpikeRate = 0.55f)
        {
            _fearMeter = fearMeter;
            _noiseSpikeRate = noiseSpikeRate;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (_fearMeter == null) _fearMeter = FindAnyObjectByType<FearMeter>();
        }

        private void OnTriggerStay(Collider other)
        {
            if (_fearMeter == null || _fearMeter.IsDisabled) return;
            if (!other.TryGetComponent(out GameSystems.SqueakPlayer player)) return;
            if (player.IsLocked || player.IsSneaking) return;
            _fearMeter.AddNoiseFear(_noiseSpikeRate * Time.deltaTime);
        }
    }
}

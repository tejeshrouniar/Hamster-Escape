using HamsterEscape.Core;
using UnityEngine;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// Simple 3D trigger objective for the third-person horror prototype (Seed, Checkpoint, Exit).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HorrorObjective3D : MonoBehaviour
    {
        public enum Kind { Seed, Snack, Checkpoint, Exit }

        [SerializeField] private Kind _kind = Kind.Seed;
        [SerializeField] private Horror3DHud _hud;
        [SerializeField] private float _energyRestore = 42f;
        [SerializeField] private string _snackLabel = "Yum! Energy restored!";
        private bool _triggered;

        public void Configure(Kind kind, Horror3DHud hud, float energyRestore = 42f, string snackLabel = "Yum! Energy restored!")
        {
            _kind = kind;
            _hud = hud;
            _energyRestore = energyRestore;
            _snackLabel = snackLabel;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            if (_kind == Kind.Seed || _kind == Kind.Snack)
            {
                transform.Rotate(0f, 65f * Time.deltaTime, 0f, Space.World);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered && _kind != Kind.Checkpoint)
            {
                return;
            }

            if (!other.TryGetComponent(out Hamster3DController player))
            {
                return;
            }

            _triggered = true;
            switch (_kind)
            {
                case Kind.Seed:
                    _hud?.AddSeed();
                    if (player.TryGetComponent(out HamsterNeeds3D seedNeeds)) seedNeeds.Feed(25f, 3.0f);
                    GameManager.Instance?.NotifyCaption("Found a sunflower seed! +Energy");
                    gameObject.SetActive(false);
                    break;
                case Kind.Snack:
                    if (player.TryGetComponent(out HamsterNeeds3D snackNeeds)) snackNeeds.Feed(_energyRestore, 5.0f);
                    GameManager.Instance?.NotifyCaption(_snackLabel);
                    gameObject.SetActive(false);
                    break;
                case Kind.Checkpoint:
                    player.SetCheckpoint(transform.position + Vector3.up * 0.25f);
                    GameManager.Instance?.NotifyCaption("Safe lantern reached.");
                    break;
                case Kind.Exit:
                    _hud?.ShowEscaped();
                    GameManager.Instance?.NotifyCaption("You escaped the dark box!");
                    break;
            }
        }
    }
}

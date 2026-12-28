using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Fires Act 2 / Act 3 / Act 4 cutscenes once when Kittu enters the zone.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class CutsceneTrigger : MonoBehaviour
    {
        public enum Beat { Act2Intro, Act3Kitchen, Act4Chase, Act4Ending }

        [SerializeField] private Beat _beat = Beat.Act2Intro;
        [SerializeField] private GameSystems.CutsceneManager _manager;
        private bool _fired;

        public void Configure(Beat beat, GameSystems.CutsceneManager manager)
        {
            _beat = beat;
            _manager = manager;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (_manager == null) _manager = FindAnyObjectByType<GameSystems.CutsceneManager>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_fired || !other.TryGetComponent(out GameSystems.SqueakPlayer _)) return;
            _fired = true;
            if (_manager == null) _manager = FindAnyObjectByType<GameSystems.CutsceneManager>();
            if (_manager == null) return;
            switch (_beat)
            {
                case Beat.Act2Intro: _manager.TriggerAct2Intro(); break;
                case Beat.Act3Kitchen: _manager.TriggerAct3Kitchen(); break;
                case Beat.Act4Chase: _manager.TriggerAct4Chase(); break;
                case Beat.Act4Ending: _manager.TriggerEndingCutscene(); break;
            }
        }
    }
}

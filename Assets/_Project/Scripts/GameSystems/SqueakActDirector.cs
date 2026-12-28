using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Choreographs every Act's real cinematic cutscene (letterbox bars, ZERO tutorial/HUD clutter
    /// during cutscenes, real music &amp; SFX playback, animated props, wall-safe interior camera shots)
    /// and then smoothly reveals the clean Escape-focused gameplay HUD!
    /// </summary>
    public sealed class SqueakActDirector : MonoBehaviour
    {
        public enum ActKind { Act1Opening, Act2Shift, Act3Kitchen, Act4Ending }

        [Header("Act Setup")]
        [SerializeField] private ActKind _act = ActKind.Act1Opening;
        [SerializeField] private string _objectiveText = "ESCAPE: Chew the soft wall & reach the doorway!";
        [SerializeField] private string _titleCardText = "KITTU: THE ESCAPEE";
        [SerializeField] private bool _playCutsceneOnStart = true;
        [SerializeField] private float _flickerBulbIntensity;

        [Header("Scene Actors")]
        [SerializeField] private SqueakCameraRig _cameraRig;
        [SerializeField] private SqueakPlayer _player;
        [SerializeField] private Transform _handActor;
        [SerializeField] private Transform _ceilingFanBlades;
        [SerializeField] private Transform _partyHat;
        [SerializeField] private GameObject _ownerGroup;
        [SerializeField] private Transform _roombaActor;
        [SerializeField] private Light _flickerLight;

        [Header("Audio")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioClip _actMusic;
        [SerializeField] private AudioClip _thunderClip;
        [SerializeField] private AudioClip _squeakHappyClip;
        [SerializeField] private AudioClip _squeakScaredClip;
        [SerializeField] private AudioClip _handSlamClip;
        [SerializeField] private AudioClip _sadKazooClip;
        [SerializeField] private AudioClip _roombaBonkClip;
        [SerializeField] private AudioClip _waterDripClip;

        [Header("UI Layers (Hidden During Cutscenes!)")]
        [SerializeField] private GameObject _gameplayHudRoot;
        [SerializeField] private GameObject _letterboxRoot;
        [SerializeField] private Text _subtitleText;
        [SerializeField] private Text _objectiveUiText;
        [SerializeField] private Text _titleCardUiText;
        [SerializeField] private GameObject _titleCardRoot;
        [SerializeField] private GameObject _creditsRoot;
        [SerializeField] private Button _skipCutsceneBtn;
        [SerializeField] private SqueakOutAndroidHud _deathHud;

        private bool _skip;
        private Vector3 _handStartPos;

        public void Configure(
            ActKind act, string objectiveText, string titleCardText,
            SqueakCameraRig camRig, SqueakPlayer player,
            GameObject gameplayHudRoot, GameObject letterboxRoot,
            Text subtitleText, Text objectiveUiText, Text titleCardUiText,
            GameObject titleCardRoot, GameObject creditsRoot, Button skipBtn,
            Transform handActor = null, Transform ceilingFanBlades = null,
            Transform partyHat = null, GameObject ownerGroup = null,
            Transform roombaActor = null, Light flickerLight = null,
            AudioSource musicSource = null, AudioSource sfxSource = null,
            AudioClip actMusic = null, AudioClip thunderClip = null,
            AudioClip squeakHappyClip = null, AudioClip squeakScaredClip = null,
            AudioClip handSlamClip = null, AudioClip sadKazooClip = null,
            AudioClip roombaBonkClip = null, AudioClip waterDripClip = null,
            bool playCutsceneOnStart = true)
        {
            _act = act;
            _playCutsceneOnStart = playCutsceneOnStart;
            _objectiveText = objectiveText;
            _titleCardText = titleCardText;
            _cameraRig = camRig;
            _player = player;
            _gameplayHudRoot = gameplayHudRoot;
            _letterboxRoot = letterboxRoot;
            _subtitleText = subtitleText;
            _objectiveUiText = objectiveUiText;
            _titleCardUiText = titleCardUiText;
            _titleCardRoot = titleCardRoot;
            _creditsRoot = creditsRoot;
            _skipCutsceneBtn = skipBtn;
            _handActor = handActor;
            _ceilingFanBlades = ceilingFanBlades;
            _partyHat = partyHat;
            _ownerGroup = ownerGroup;
            _roombaActor = roombaActor;
            _flickerLight = flickerLight;
            _musicSource = musicSource;
            _sfxSource = sfxSource;
            _actMusic = actMusic;
            _thunderClip = thunderClip;
            _squeakHappyClip = squeakHappyClip;
            _squeakScaredClip = squeakScaredClip;
            _handSlamClip = handSlamClip;
            _sadKazooClip = sadKazooClip;
            _roombaBonkClip = roombaBonkClip;
            _waterDripClip = waterDripClip;
            if (_handActor != null) _handStartPos = _handActor.position;
            if (_flickerLight != null) _flickerBulbIntensity = _flickerLight.intensity;
        }

        public void RequestSkip()
        {
            _skip = true;
        }

        private void Start()
        {
            if (_handActor != null) _handStartPos = _handActor.position;
            if (_flickerLight != null) _flickerBulbIntensity = _flickerLight.intensity;
            if (_objectiveUiText != null) _objectiveUiText.text = _objectiveText;

            if (_skipCutsceneBtn != null)
            {
                _skipCutsceneBtn.onClick.RemoveAllListeners();
                _skipCutsceneBtn.onClick.AddListener(RequestSkip);
            }

            if (_musicSource != null && _actMusic != null)
            {
                _musicSource.clip = _actMusic;
                _musicSource.loop = _act != ActKind.Act4Ending;
                _musicSource.volume = 0.42f;
                _musicSource.Play();
            }

            if (!_playCutsceneOnStart)
            {
                EndCutsceneToPlay();
                return;
            }

            switch (_act)
            {
                case ActKind.Act1Opening: StartCoroutine(RunAct1Opening()); break;
                case ActKind.Act2Shift: StartCoroutine(RunAct2Shift()); break;
                case ActKind.Act3Kitchen: StartCoroutine(RunAct3Kitchen()); break;
                case ActKind.Act4Ending: StartCoroutine(RunAct4Ending()); break;
            }
        }

        private void Update()
        {
            if (_ceilingFanBlades != null)
            {
                _ceilingFanBlades.Rotate(0f, 175f * Time.deltaTime, 0f, Space.Self);
            }

            if (_flickerLight != null && _flickerBulbIntensity > 0.01f)
            {
                float wave = Mathf.Sin(Time.time * 18.7f) * Mathf.Sin(Time.time * 6.3f);
                _flickerLight.intensity = wave > 0.72f ? _flickerBulbIntensity * 0.42f : _flickerBulbIntensity;
            }
        }

        private void BeginCutscene()
        {
            _skip = false;
            if (_player != null) _player.SetLocked(true);
            // Hide ALL gameplay UI, controls, tutorial texts & badges during cutscenes!
            if (_gameplayHudRoot != null) _gameplayHudRoot.SetActive(false);
            if (_letterboxRoot != null) _letterboxRoot.SetActive(true);
            if (_skipCutsceneBtn != null) _skipCutsceneBtn.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void EndCutsceneToPlay()
        {
            SetSubtitle(string.Empty);
            if (_titleCardRoot != null) _titleCardRoot.SetActive(false);
            if (_letterboxRoot != null) _letterboxRoot.SetActive(false);
            if (_skipCutsceneBtn != null) _skipCutsceneBtn.gameObject.SetActive(false);
            // Show clean Escape-focused gameplay HUD only AFTER cutscene ends!
            if (_gameplayHudRoot != null) _gameplayHudRoot.SetActive(true);
            if (_cameraRig != null) _cameraRig.ExitCutscene();
            if (_player != null) _player.SetLocked(false);
            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void PlaySfx(AudioClip clip, float vol = 0.85f)
        {
            if (_sfxSource != null && clip != null) _sfxSource.PlayOneShot(clip, vol);
        }

        private void SetSubtitle(string s)
        {
            if (_subtitleText != null) _subtitleText.text = s;
        }

        private IEnumerator HoldShot(Vector3 camPos, Vector3 lookAt, string subtitle, float duration, Action<float> onTick = null)
        {
            SetSubtitle(subtitle);
            float t = 0f;
            while (t < duration && !_skip)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.1f, duration));
                if (_cameraRig != null) _cameraRig.SetCutsceneShot(camPos, lookAt, 0.22f, true);
                onTick?.Invoke(u);
                yield return null;
            }
        }

        private IEnumerator RunAct1Opening()
        {
            BeginCutscene();
            PlaySfx(_squeakHappyClip, 0.65f);
            // Shot 1 stays cozy inside the roofed start tunnel (y < 3.07, z < 3.2).
            yield return HoldShot(new Vector3(1.55f, 1.15f, -1.45f), new Vector3(0f, 0.34f, 0.2f),
                "Day 4. The Flesh Spider returns.", 3.2f,
                u => { if (_handActor != null) _handActor.position = _handStartPos + new Vector3(Mathf.Sin(u * 6f) * 1.1f, -u * 1.2f, 0f); });

            PlaySfx(_thunderClip, 0.85f);
            PlaySfx(_squeakScaredClip, 0.7f);
            // Shots 2 & 3 sit inside the open sunlit courtyard past z=3.4 so Start_Div/Start_Roof never block!
            yield return HoldShot(new Vector3(-2.8f, 2.20f, 5.2f), new Vector3(0f, 1.85f, 11.2f),
                "Today, it tries to fold me like a taco.", 3.1f,
                u => { if (_handActor != null) _handActor.position = _handStartPos + new Vector3(Mathf.Sin(u * 7f) * 1.4f, -1.2f, 0f); });

            yield return HoldShot(new Vector3(0f, 2.95f, 4.8f), new Vector3(0f, 0.85f, 16.5f),
                "I must escape this cardboard prison.", 2.9f);

            if (!_skip && _titleCardRoot != null)
            {
                if (_titleCardUiText != null) _titleCardUiText.text = _titleCardText;
                _titleCardRoot.SetActive(true);
                SetSubtitle(string.Empty);
                yield return new WaitForSeconds(1.9f);
            }

            EndCutsceneToPlay();
        }

        private IEnumerator RunAct2Shift()
        {
            BeginCutscene();
            PlaySfx(_waterDripClip, 0.8f);
            yield return HoldShot(new Vector3(1.6f, 1.1f, -1.4f), new Vector3(0f, 0.4f, 1.2f),
                "The sky is gone.", 3.0f);
            PlaySfx(_waterDripClip, 0.9f);
            // Step past Start_Div (z=3.4) to clearly reveal the leaky bottle & wet floor!
            yield return HoldShot(new Vector3(-2.0f, 1.85f, 5.2f), new Vector3(0.4f, 1.2f, 10.6f),
                "The walls are sweating. It knows I'm running.", 3.5f);
            EndCutsceneToPlay();
        }

        private IEnumerator RunAct3Kitchen()
        {
            BeginCutscene();
            // Frame Kenney Blender + blood pool clearly from inside the open kitchen (z > 3.6)!
            yield return HoldShot(new Vector3(4.5f, 2.25f, 5.2f), new Vector3(0f, 1.1f, 10.8f),
                "This isn't a home...", 3.2f);
            PlaySfx(_handSlamClip, 0.95f);
            yield return HoldShot(new Vector3(-4.4f, 2.45f, 5.5f), new Vector3(0f, 1.45f, 11.2f),
                "It's a meat factory.", 3.6f,
                u => { if (_handActor != null && u > 0.35f) _handActor.position = _handStartPos + Vector3.down * Mathf.Lerp(0f, 3.0f, (u - 0.35f) * 1.8f); });
            _cameraRig?.AddShake(0.32f, 0.4f);
            EndCutsceneToPlay();
        }

        private IEnumerator RunAct4Ending()
        {
            BeginCutscene();
            if (_ownerGroup != null) _ownerGroup.SetActive(false);
            if (_partyHat != null) _partyHat.gameObject.SetActive(false);

            Vector3 p = _player != null ? _player.transform.position : Vector3.zero;
            Vector3 hatStart = p + Vector3.up * 2.8f;

            yield return HoldShot(new Vector3(2.1f, 1.55f, -3.0f), p + Vector3.up * 0.45f,
                "This is it. Flatten me. Make me a taco.", 3.8f,
                u => { if (_handActor != null) _handActor.position = _handStartPos + Vector3.down * (u * 2.0f); });

            if (_partyHat != null) _partyHat.gameObject.SetActive(true);
            PlaySfx(_squeakHappyClip, 0.7f);
            yield return HoldShot(new Vector3(1.5f, 1.15f, -2.3f), p + Vector3.up * 0.55f,
                "[gentle boop!]", 2.6f,
                u => { if (_partyHat != null) _partyHat.position = Vector3.Lerp(hatStart, p + Vector3.up * 0.56f, u * u); });

            if (_ownerGroup != null) _ownerGroup.SetActive(true);
            yield return HoldShot(new Vector3(0f, 2.35f, -5.0f), new Vector3(0f, 1.75f, 2.8f),
                "HAPPY 1ST BIRTHDAY, KITTU!", 4.5f);

            // Deadpan crash-zoom right onto Pip's face + single flat kazoo!
            if (!_skip)
            {
                if (_musicSource != null) _musicSource.Stop();
                PlaySfx(_sadKazooClip, 0.95f);
                if (_cameraRig != null) _cameraRig.SetCutsceneShot(p + new Vector3(0f, 0.52f, 1.45f), p + Vector3.up * 0.34f, 1f, false);
                SetSubtitle("...Wait. You guys aren't going to eat me?");
                float tKaz = 0f;
                while (tKaz < 4.0f && !_skip) { tKaz += Time.deltaTime; yield return null; }
            }

            if (!_skip && _creditsRoot != null)
            {
                _creditsRoot.SetActive(true);
                SetSubtitle(string.Empty);
                float tCr = 0f;
                while (tCr < 4.2f && !_skip) { tCr += Time.deltaTime; yield return null; }
                _creditsRoot.SetActive(false);
            }

            if (!_skip && _roombaActor != null)
            {
                Vector3 rs = _roombaActor.position;
                bool bonked = false;
                yield return HoldShot(new Vector3(-2.8f, 1.35f, -2.6f), new Vector3(-0.6f, 0.35f, 0f),
                    "[*BONK.*]", 3.0f,
                    u =>
                    {
                        _roombaActor.position = rs + Vector3.right * (u * 1.45f);
                        if (!bonked && u >= 0.65f) { bonked = true; PlaySfx(_roombaBonkClip, 0.85f); PlaySfx(_squeakScaredClip, 0.65f); }
                    });
            }

            if (_ownerGroup != null) _ownerGroup.SetActive(true);
            if (_partyHat != null) _partyHat.gameObject.SetActive(true);
            if (_creditsRoot != null) _creditsRoot.SetActive(false);
            if (_letterboxRoot != null) _letterboxRoot.SetActive(false);
            if (_skipCutsceneBtn != null) _skipCutsceneBtn.gameObject.SetActive(false);
            SetSubtitle("HAPPY 1ST BIRTHDAY, KITTU!");
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_cameraRig != null) _cameraRig.ExitCutscene();
            if (_player != null) _player.SetLocked(false);
        }
    }
}

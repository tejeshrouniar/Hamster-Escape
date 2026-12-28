using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Full 5-cutscene story director for KITTU THE HAMSTER (Level_Main):
    /// Scene 1: Opening Cutscene (12s, Zone 1A) + "KITTU THE HAMSTER" Title Card
    /// Scene 2: Act 2 Intro Cutscene (8s, Zone 2A)
    /// Scene 3: Kitchen Reveal Cutscene (10s, Zone 3A)
    /// Scene 4: Pre-Launch Chase (8s, Zone 4A)
    /// Scene 5: Goofy Birthday Ending (18s, Zone 4B) + 8s Credits + 3s Roomba Stinger!
    /// Drives SqueakCameraRig with wall-safe anti-clipping and hides GameplayHUD during every cutscene.
    /// </summary>
    public sealed class CutsceneManager : MonoBehaviour
    {
        [Header("Core Refs")]
        [SerializeField] private SqueakCameraRig _cameraRig;
        [SerializeField] private SqueakPlayer _player;
        [SerializeField] private GameObject _gameplayHudRoot;
        [SerializeField] private GameObject _letterboxRoot;
        [SerializeField] private Text _subtitleText;
        [SerializeField] private GameObject _titleCardRoot;
        [SerializeField] private Text _titleCardText;
        [SerializeField] private GameObject _creditsRoot;
        [SerializeField] private Button _skipButton;

        [Header("Actors")]
        [SerializeField] private Transform _hand1A;
        [SerializeField] private Transform _hand3A;
        [SerializeField] private Transform _hand4A;
        [SerializeField] private Transform _ceilingMobile1B;
        [SerializeField] private Transform _endingPartyHat;
        [SerializeField] private GameObject _endingOwnerGroup;
        [SerializeField] private Transform _endingRoomba;
        [SerializeField] private Transform _endingBowlCenter;
        [SerializeField] private Transform _cam1WideReveal;
        [SerializeField] private Transform _cam2CrashZoom;

        [Header("Audio")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioClip _musAct1;
        [SerializeField] private AudioClip _musAct2;
        [SerializeField] private AudioClip _musAct3;
        [SerializeField] private AudioClip _musAct4;
        [SerializeField] private AudioClip _sfxThunder;
        [SerializeField] private AudioClip _sfxSqueakHappy;
        [SerializeField] private AudioClip _sfxSqueakScared;
        [SerializeField] private AudioClip _sfxWaterDrip;
        [SerializeField] private AudioClip _sfxHandSlam;
        [SerializeField] private AudioClip _sfxSadKazoo;
        [SerializeField] private AudioClip _sfxRoombaBonk;

        private bool _skip;
        private bool _playing;
        private bool _played2, _played3, _played4, _playedEnd;

        public void Configure(
            SqueakCameraRig camRig, SqueakPlayer player,
            GameObject gameplayHudRoot, GameObject letterboxRoot, Text subtitleText,
            GameObject titleCardRoot, Text titleCardText, GameObject creditsRoot, Button skipBtn,
            Transform hand1A, Transform hand3A, Transform hand4A, Transform ceilingMobile1B,
            Transform partyHat, GameObject ownerGroup, Transform roomba, Transform bowlCenter,
            Transform cam1Wide, Transform cam2Crash,
            AudioSource musicSrc, AudioSource sfxSrc,
            AudioClip mus1, AudioClip mus2, AudioClip mus3, AudioClip mus4,
            AudioClip thunder, AudioClip squeakOk, AudioClip squeakFear,
            AudioClip drip, AudioClip slam, AudioClip kazoo, AudioClip bonk)
        {
            _cameraRig = camRig; _player = player;
            _gameplayHudRoot = gameplayHudRoot; _letterboxRoot = letterboxRoot;
            _subtitleText = subtitleText; _titleCardRoot = titleCardRoot; _titleCardText = titleCardText;
            _creditsRoot = creditsRoot; _skipButton = skipBtn;
            _hand1A = hand1A; _hand3A = hand3A; _hand4A = hand4A; _ceilingMobile1B = ceilingMobile1B;
            _endingPartyHat = partyHat; _endingOwnerGroup = ownerGroup; _endingRoomba = roomba; _endingBowlCenter = bowlCenter;
            _cam1WideReveal = cam1Wide; _cam2CrashZoom = cam2Crash;
            _musicSource = musicSrc; _sfxSource = sfxSrc;
            _musAct1 = mus1; _musAct2 = mus2; _musAct3 = mus3; _musAct4 = mus4;
            _sfxThunder = thunder; _sfxSqueakHappy = squeakOk; _sfxSqueakScared = squeakFear;
            _sfxWaterDrip = drip; _sfxHandSlam = slam; _sfxSadKazoo = kazoo; _sfxRoombaBonk = bonk;
        }

        private void Start()
        {
            if (_skipButton != null)
            {
                _skipButton.onClick.RemoveAllListeners();
                _skipButton.onClick.AddListener(() => _skip = true);
            }
            if (_endingOwnerGroup != null) _endingOwnerGroup.SetActive(false);
            if (_endingPartyHat != null) _endingPartyHat.gameObject.SetActive(false);
            if (_musicSource != null && _musAct1 != null)
            {
                _musicSource.clip = _musAct1; _musicSource.loop = true; _musicSource.volume = 0.42f; _musicSource.Play();
            }

            StartCoroutine(PlayOpeningCutscene());
        }

        private void Update()
        {
            if (_ceilingMobile1B != null) _ceilingMobile1B.Rotate(0f, 165f * Time.deltaTime, 0f, Space.Self);
        }

        public void TriggerAct2Intro() { if (!_played2 && !_playing) { _played2 = true; StartCoroutine(PlayAct2Intro()); } }
        public void TriggerAct3Kitchen() { if (!_played3 && !_playing) { _played3 = true; StartCoroutine(PlayAct3Kitchen()); } }
        public void TriggerAct4Chase() { if (!_played4 && !_playing) { _played4 = true; StartCoroutine(PlayAct4Chase()); } }
        public void TriggerEndingCutscene() { if (!_playedEnd) { _playedEnd = true; StopAllCoroutines(); StartCoroutine(PlayEndingCutscene()); } }

        private void BeginCutscene()
        {
            _playing = true; _skip = false;
            if (_player != null) _player.SetLocked(true);
            if (_gameplayHudRoot != null) _gameplayHudRoot.SetActive(false);
            if (_letterboxRoot != null) _letterboxRoot.SetActive(true);
            if (_skipButton != null) _skipButton.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        private void EndCutscene(bool keepHudHidden = false)
        {
            _playing = false;
            if (_subtitleText != null) _subtitleText.text = string.Empty;
            if (_titleCardRoot != null) _titleCardRoot.SetActive(false);
            if (_letterboxRoot != null) _letterboxRoot.SetActive(false);
            if (_skipButton != null) _skipButton.gameObject.SetActive(false);
            if (!keepHudHidden && _gameplayHudRoot != null) _gameplayHudRoot.SetActive(true);
            if (_cameraRig != null) _cameraRig.ExitCutscene();
            if (_player != null) _player.SetLocked(false);
            if (!Application.isMobilePlatform && !keepHudHidden)
            {
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            }
        }

        private void PlaySfx(AudioClip c, float v = 0.85f) { if (_sfxSource != null && c != null) _sfxSource.PlayOneShot(c, v); }

        private IEnumerator Shot(Vector3 pos, Vector3 lookAt, string sub, float dur, Action<float> tick = null)
        {
            if (_subtitleText != null) _subtitleText.text = sub;
            float t = 0f;
            while (t < dur && !_skip)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.1f, dur));
                _cameraRig?.SetCutsceneShot(pos, lookAt, 0.22f, true);
                tick?.Invoke(u);
                yield return null;
            }
        }

        private IEnumerator PlayOpeningCutscene()
        {
            BeginCutscene();
            Vector3 handStart = _hand1A != null ? _hand1A.position : new Vector3(3.5f, 4.5f, 2.8f);
            PlaySfx(_sfxSqueakHappy, 0.6f);
            yield return Shot(new Vector3(0.9f, 1.3f, 1.4f), new Vector3(1.6f, 0.35f, 3.0f),
                "Okay. No more morning pets.", 3.2f);
            PlaySfx(_sfxThunder, 0.85f); PlaySfx(_sfxSqueakScared, 0.7f);
            yield return Shot(new Vector3(1.4f, 2.0f, 1.0f), new Vector3(3.6f, 1.8f, 2.8f),
                "That big hand is definitely trying to flatten me.", 3.2f,
                u => { if (_hand1A != null) _hand1A.position = handStart + Vector3.down * (u * 1.4f); });
            yield return Shot(new Vector3(0.7f, 2.9f, 0.8f), new Vector3(6.8f, 0.9f, 3.2f),
                "Time to break out of the castle.", 3.0f,
                u => { if (_hand1A != null) _hand1A.position = Vector3.Lerp(handStart + Vector3.down * 1.4f, handStart, u); });
            if (!_skip && _titleCardRoot != null)
            {
                if (_titleCardText != null) _titleCardText.text = "KITTU THE HAMSTER";
                _titleCardRoot.SetActive(true);
                if (_subtitleText != null) _subtitleText.text = string.Empty;
                float t = 0f; while (t < 2.2f && !_skip) { t += Time.deltaTime; yield return null; }
            }
            EndCutscene();
        }

        private IEnumerator PlayAct2Intro()
        {
            BeginCutscene();
            if (_musicSource != null && _musAct2 != null) { _musicSource.clip = _musAct2; _musicSource.loop = true; _musicSource.Play(); }
            PlaySfx(_sfxWaterDrip, 0.9f);
            yield return Shot(new Vector3(19.5f, -0.5f, 1.6f), new Vector3(23.8f, -1.6f, 2.5f),
                "Great. I fell behind the boxes.", 2.6f);
            PlaySfx(_sfxWaterDrip, 0.9f);
            yield return Shot(new Vector3(20.6f, -0.3f, 4.4f), new Vector3(23.8f, 0.4f, 2.5f),
                "My spare bottle is leaking everywhere—and this floor is turning to soup.", 2.8f);
            yield return Shot(new Vector3(21.5f, -0.2f, 4.5f), new Vector3(26.2f, -1.2f, 4.0f),
                "Stick to the dry shelf. Push the soda cap down the chute to block the spout.", 2.6f);
            EndCutscene();
        }

        private IEnumerator PlayAct3Kitchen()
        {
            BeginCutscene();
            if (_musicSource != null && _musAct3 != null) { _musicSource.clip = _musAct3; _musicSource.loop = true; _musicSource.Play(); }
            Vector3 hStart = _hand3A != null ? _hand3A.position : new Vector3(61.5f, 8.0f, 3.0f);
            yield return Shot(new Vector3(56.4f, 5.4f, 4.8f), new Vector3(60.6f, 4.3f, 2.6f),
                "Wait... is that red juice inside a glass tornado machine?!", 3.4f);
            PlaySfx(_sfxHandSlam, 0.9f);
            yield return Shot(new Vector3(57.2f, 5.8f, 5.1f), new Vector3(61.5f, 4.5f, 2.6f),
                "They aren't just trying to squash me. They're trying to make a Kittu smoothie!", 3.3f,
                u => { if (_hand3A != null) _hand3A.position = hStart + Vector3.down * (Mathf.Sin(u * Mathf.PI) * 2.5f); });
            yield return Shot(new Vector3(56.8f, 5.5f, 4.6f), new Vector3(63.6f, 4.1f, 2.8f),
                "Cover that jar with the jam lid and drop the wooden spoon across. Stay off the red button.", 3.3f);
            EndCutscene();
        }

        private IEnumerator PlayAct4Chase()
        {
            BeginCutscene();
            if (_musicSource != null && _musAct4 != null) { _musicSource.clip = _musAct4; _musicSource.loop = true; _musicSource.Play(); }
            yield return Shot(new Vector3(86.2f, 5.5f, 2.4f), new Vector3(96.0f, 5.0f, 3.0f),
                "One brittle flap. One thick tunnel. One last wheel.", 3.2f);
            PlaySfx(_sfxHandSlam, 0.85f);
            yield return Shot(new Vector3(88.5f, 6.2f, 3.8f), new Vector3(96.8f, 5.2f, 3.0f),
                "Hit the green zone and fly out of here!", 3.0f);
            EndCutscene();
        }

        private IEnumerator PlayEndingCutscene()
        {
            BeginCutscene();
            Vector3 bowl = _endingBowlCenter != null ? _endingBowlCenter.position : new Vector3(114.4f, 4.5f, 3.0f);
            Vector3 widePos = _cam1WideReveal != null ? _cam1WideReveal.position : bowl + new Vector3(-2.6f, 2.4f, -3.6f);
            Vector3 zoomPos = _cam2CrashZoom != null ? _cam2CrashZoom.position : bowl + new Vector3(-1.3f, 0.7f, -1.1f);

            if (_endingOwnerGroup != null) _endingOwnerGroup.SetActive(false);
            if (_endingPartyHat != null) _endingPartyHat.gameObject.SetActive(false);

            yield return Shot(widePos, bowl + Vector3.up * 0.45f,
                "Well... at least I died surrounded by carrots.", 3.6f);

            if (_endingPartyHat != null)
            {
                _endingPartyHat.gameObject.SetActive(true);
                Vector3 hatStart = bowl + Vector3.up * 3.0f;
                PlaySfx(_sfxSqueakHappy, 0.7f);
                yield return Shot(widePos + new Vector3(0.8f, -0.8f, 0.8f), bowl + Vector3.up * 0.55f,
                    "[gentle boop!]", 2.4f,
                    u => { _endingPartyHat.position = Vector3.Lerp(hatStart, bowl + Vector3.up * 0.85f, u * u); });
            }

            if (_endingOwnerGroup != null) _endingOwnerGroup.SetActive(true);
            yield return Shot(widePos, bowl + new Vector3(1.2f, 1.3f, 1.2f),
                "HAPPY 1ST BIRTHDAY, KITTU!", 4.2f);

            if (!_skip)
            {
                if (_musicSource != null) _musicSource.Stop();
                PlaySfx(_sfxSadKazoo, 0.95f);
                yield return Shot(zoomPos, bowl + Vector3.up * 0.45f,
                    "...Wait. The red juice wasn't me? ...You just wanted to give me a party hat?", 4.4f);
            }

            if (!_skip && _creditsRoot != null)
            {
                if (_musicSource != null && _musAct1 != null) { _musicSource.clip = _musAct1; _musicSource.Play(); }
                _creditsRoot.SetActive(true);
                if (_subtitleText != null) _subtitleText.text = string.Empty;
                float tCr = 0f; while (tCr < 6.0f && !_skip) { tCr += Time.deltaTime; yield return null; }
                _creditsRoot.SetActive(false);
            }

            if (!_skip && _endingRoomba != null)
            {
                Vector3 rs = _endingRoomba.position;
                bool bonked = false;
                yield return Shot(widePos, bowl + new Vector3(0.6f, 0.3f, -0.8f), "[*BONK.*]", 3.0f,
                    u =>
                    {
                        _endingRoomba.position = Vector3.Lerp(rs, bowl + new Vector3(0.8f, 0f, -0.9f), u);
                        if (!bonked && u >= 0.72f) { bonked = true; PlaySfx(_sfxRoombaBonk, 0.85f); PlaySfx(_sfxSqueakScared, 0.65f); }
                    });
            }

            if (_endingOwnerGroup != null) _endingOwnerGroup.SetActive(true);
            if (_endingPartyHat != null) _endingPartyHat.gameObject.SetActive(true);
            if (_creditsRoot != null) _creditsRoot.SetActive(false);
            EndCutscene(keepHudHidden: true);
        }
    }
}

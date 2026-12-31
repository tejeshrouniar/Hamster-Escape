using System;
using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Reusable 4-phase stylized death animation driver (Anticipation -> Impact -> Hero Gag -> Settle)
    /// paired with the URP DeathFX shaders in Assets/Shaders/DeathFX/.
    /// Caches base local rotations on bones &amp; skull (preserving Blender -90 deg X FBX roots),
    /// prevents #1 z-fighting, caps sink depth on #2/#4, and restricts skull+bone explosions to
    /// #3 Orbital Splat, #8 Smoothie, #9 Heart Attack, and #10 Mouse Trap Snap!
    /// </summary>
    public sealed class DeathAnimationPlayer : MonoBehaviour
    {
        [SerializeField] private DeathId _deathId = DeathId.PancakeProtocol;
        [SerializeField] private Transform _animRoot;
        [SerializeField] private GameObject _impactDecal;
        [SerializeField] private Transform[] _boneBurstPieces;
        [SerializeField] private Transform _skullPiece;
        [SerializeField] private float _totalDuration = 2.3f;
        [SerializeField] private bool _loopPreview;
        [SerializeField] private bool _playOnEnable;
        [SerializeField] private float _phaseOffset;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private Vector3 _basePos;
        private Vector3 _baseScale = Vector3.one;
        private Quaternion _baseRot = Quaternion.identity;
        private Vector3 _decalBaseLocalPos;
        private Vector3[] _boneBasePos;
        private Quaternion[] _boneBaseRot;
        private Vector3[] _boneBaseScale;
        private Vector3 _skullBasePos;
        private Quaternion _skullBaseRot = Quaternion.identity;
        private Vector3 _skullBaseScale = Vector3.one;
        private bool _skullCached;
        private float _elapsed;
        private bool _playing;
        private Action _onFinished;

        // Exact property names verified verbatim against Assets/Shaders/DeathFX/*.shader
        private static readonly int ScaleYId = Shader.PropertyToID("_ScaleY");
        private static readonly int NormalFlattenId = Shader.PropertyToID("_NormalFlatten");
        private static readonly int RoughnessId = Shader.PropertyToID("_Roughness");
        private static readonly int DarkenId = Shader.PropertyToID("_Darken");
        private static readonly int VelocityStretchId = Shader.PropertyToID("_VelocityStretch");
        private static readonly int StretchDirId = Shader.PropertyToID("_StretchDir");
        private static readonly int ClipFadeId = Shader.PropertyToID("_ClipFade");
        private static readonly int FogColorId = Shader.PropertyToID("_FogColor");
        private static readonly int SootTintId = Shader.PropertyToID("_SootTint");
        private static readonly int FlickerHzId = Shader.PropertyToID("_FlickerHz");
        private static readonly int CheekScaleId = Shader.PropertyToID("_CheekScale");
        private static readonly int ToastFactorId = Shader.PropertyToID("_ToastFactor");
        private static readonly int AngularVelId = Shader.PropertyToID("_AngularVel");
        private static readonly int SwirlAmountId = Shader.PropertyToID("_SwirlAmount");
        private static readonly int GoreBlendId = Shader.PropertyToID("_GoreBlend");
        private static readonly int ShockAmountId = Shader.PropertyToID("_ShockAmount");
        private static readonly int BlastRedId = Shader.PropertyToID("_BlastRed");
        private static readonly int SquashZId = Shader.PropertyToID("_SquashZ");
        private static readonly int PulseHzId = Shader.PropertyToID("_PulseHz");
        private static readonly int SootRimId = Shader.PropertyToID("_SootRim");
        private static readonly int EarFlapId = Shader.PropertyToID("_EarFlap");

        private static readonly Vector4 UpStretchDir = new Vector4(0f, 1f, 0f, 0f);
        private static readonly Color LightVoidFogColor = new Color(0.76f, 0.75f, 0.72f, 1.0f);

        public DeathId DeathId => _deathId;
        public float TotalDuration => _totalDuration;
        public bool LoopPreview => _loopPreview;

        public void Configure(
            DeathId deathId, Transform animRoot, float totalDuration = 2.3f,
            bool loopPreview = false, GameObject impactDecal = null,
            Transform[] boneBurstPieces = null, Transform skullPiece = null)
        {
            _deathId = deathId;
            _animRoot = animRoot;
            _totalDuration = Mathf.Max(0.8f, totalDuration);
            _loopPreview = loopPreview;
            _impactDecal = impactDecal;
            _boneBurstPieces = boneBurstPieces;
            if (skullPiece != null) _skullPiece = skullPiece;
            _renderers = null;
            _boneBasePos = null;
            _skullCached = false;
            CacheReferences();
        }

        public void SetLoopPreview(bool loop, float phaseOffset = 0f)
        {
            _loopPreview = loop;
            _phaseOffset = phaseOffset;
            if (loop)
            {
                _playing = true;
                _elapsed = Mathf.Repeat(phaseOffset, Mathf.Max(0.2f, _totalDuration));
            }
        }

        public void PlayOnce(Action onFinished = null)
        {
            CacheReferences();
            _loopPreview = false;
            _onFinished = onFinished;
            _elapsed = 0f;
            _playing = true;
            ApplyFrame(0f);
        }

        private void Awake()
        {
            CacheReferences();
        }

        private void OnEnable()
        {
            if (_loopPreview || _playOnEnable)
            {
                _elapsed = _loopPreview ? Mathf.Repeat(_phaseOffset, Mathf.Max(0.2f, _totalDuration)) : 0f;
                _playing = true;
            }
        }

        private void CacheReferences()
        {
            if (_animRoot == null)
            {
                _animRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
            }

            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = _animRoot.GetComponentsInChildren<Renderer>(true);
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _basePos = _animRoot.localPosition;
            _baseScale = _animRoot.localScale;
            _baseRot = _animRoot.localRotation;

            if (_impactDecal != null)
            {
                _decalBaseLocalPos = _impactDecal.transform.localPosition;
                if (_decalBaseLocalPos.y < 0.018f)
                {
                    _decalBaseLocalPos.y = 0.018f;
                    _impactDecal.transform.localPosition = _decalBaseLocalPos;
                }
            }

            if (_boneBurstPieces != null && (_boneBasePos == null || _boneBasePos.Length != _boneBurstPieces.Length))
            {
                _boneBasePos = new Vector3[_boneBurstPieces.Length];
                _boneBaseRot = new Quaternion[_boneBurstPieces.Length];
                _boneBaseScale = new Vector3[_boneBurstPieces.Length];
                for (int i = 0; i < _boneBurstPieces.Length; i++)
                {
                    Transform bt = _boneBurstPieces[i];
                    if (bt == null) continue;
                    _boneBasePos[i] = bt.localPosition;
                    _boneBaseRot[i] = bt.localRotation;
                    _boneBaseScale[i] = bt.localScale;
                }
            }

            if (_skullPiece != null && !_skullCached)
            {
                _skullBasePos = _skullPiece.localPosition;
                _skullBaseRot = _skullPiece.localRotation;
                _skullBaseScale = _skullPiece.localScale;
                _skullCached = true;
            }
        }

        private void Update()
        {
            if (!_playing && !_loopPreview) return;
            float dt = _loopPreview ? Time.deltaTime : Time.unscaledDeltaTime;
            _elapsed += dt;
            float u = Mathf.Clamp01(_elapsed / Mathf.Max(0.2f, _totalDuration));
            ApplyFrame(u);

            if (_elapsed >= _totalDuration)
            {
                if (_loopPreview)
                {
                    _elapsed = 0f;
                }
                else
                {
                    _playing = false;
                    Action cb = _onFinished;
                    _onFinished = null;
                    cb?.Invoke();
                }
            }
        }

        private void ApplyFrame(float u)
        {
            if (_animRoot == null) return;
            Vector3 p = _basePos;
            Vector3 s = _baseScale;
            Quaternion r = _baseRot;

            float a = Mathf.Clamp01(u / 0.18f);
            float imp = Mathf.Clamp01((u - 0.18f) / 0.14f);
            float gag = Mathf.Clamp01((u - 0.32f) / 0.48f);
            float set = Mathf.Clamp01((u - 0.80f) / 0.20f);

            switch (_deathId)
            {
                case DeathId.PancakeProtocol:
                {
                    // #1 Flattened: slammed flat above decal (0.036 vs 0.018) for zero z-fighting!
                    HideBonesAndSkull();
                    if (u < 0.20f)
                    {
                        float k = u / 0.20f;
                        p.y += Mathf.Sin(k * Mathf.PI) * 0.12f;
                        SetDecal(false);
                    }
                    else
                    {
                        float slam = Mathf.Clamp01((u - 0.20f) / 0.12f);
                        p.y = _basePos.y + 0.036f;
                        float flatY = Mathf.Lerp(1.0f, 0.24f, slam * slam);
                        float spread = Mathf.Lerp(1.0f, 1.38f, slam * slam);
                        s = new Vector3(_baseScale.x * spread, _baseScale.y * flatY, _baseScale.z * spread);
                        SetDecal(true);
                    }

                    SetFloatProp(ScaleYId, u < 0.20f ? 1.0f : Mathf.Lerp(1.0f, 0.12f, imp));
                    SetFloatProp(NormalFlattenId, u < 0.20f ? 0.0f : imp);
                    break;
                }
                case DeathId.SoggyCollapse:
                {
                    // #2 Soggy Soup: capped sink (-0.18m) keeps soggy silhouette readable above water!
                    HideBonesAndSkull();
                    SetDecal(false);
                    float wobble = Mathf.Sin(u * 26f) * 18f * (1f - u * 0.4f);
                    p.y -= Mathf.Min(0.18f, 0.22f * u * u);
                    r = Quaternion.Euler(u * 22f, u * 300f, wobble) * _baseRot;
                    s *= Mathf.Lerp(1f, 0.62f, set * set);
                    SetFloatProp(DarkenId, Mathf.Lerp(0.08f, 0.62f, Mathf.Clamp01(u * 2f)));
                    SetFloatProp(RoughnessId, Mathf.Lerp(0.45f, 0.10f, Mathf.Clamp01(u * 2f)));
                    break;
                }
                case DeathId.OrbitalSplat:
                {
                    // #3 Orbital Splat: crouch -> rocket launch stretch (+Y) -> SPLAT + blood + bones & skull!
                    SetVectorProp(StretchDirId, UpStretchDir);
                    if (u < 0.16f)
                    {
                        s.y *= Mathf.Lerp(1f, 0.65f, u / 0.16f);
                        s.x *= Mathf.Lerp(1f, 1.25f, u / 0.16f);
                        SetDecal(false);
                        HideBonesAndSkull();
                    }
                    else if (u < 0.52f)
                    {
                        float f = (u - 0.16f) / 0.36f;
                        p.y += Mathf.Sin(f * Mathf.PI) * 1.25f;
                        p.z += f * 0.35f;
                        r = Quaternion.Euler(f * 720f, f * 360f, 0f) * _baseRot;
                        s = new Vector3(_baseScale.x * 0.78f, _baseScale.y * 1.48f, _baseScale.z * 0.78f);
                        SetDecal(false);
                        HideBonesAndSkull();
                    }
                    else
                    {
                        float b = Mathf.Clamp01((u - 0.52f) / 0.48f);
                        p.y = _basePos.y + 0.045f;
                        p.z += 0.35f;
                        r = Quaternion.Euler(90f, 0f, 0f) * _baseRot;
                        s = new Vector3(_baseScale.x * 1.45f, _baseScale.y * 1.40f, _baseScale.z * 0.10f);
                        SetDecal(true);
                        AnimateBonesAndSkull(b, true, 0.68f, 0.52f);
                    }

                    SetFloatProp(VelocityStretchId, u > 0.16f && u < 0.52f ? 2.4f : 1.0f);
                    break;
                }
                case DeathId.IntoTheVoid:
                {
                    // #4 Into the Void: capped sink (-0.22m) and light fog fade keeps silhouette readable!
                    HideBonesAndSkull();
                    SetDecal(false);
                    SetColorProp(FogColorId, LightVoidFogColor);
                    float tilt = Mathf.SmoothStep(0f, 95f, Mathf.Clamp01(u * 1.5f));
                    p.y -= Mathf.Min(0.22f, 0.28f * u * u);
                    r = Quaternion.Euler(tilt, u * 180f, 0f) * _baseRot;
                    s *= Mathf.Lerp(1f, 0.40f, u);
                    SetFloatProp(ClipFadeId, Mathf.Lerp(0.05f, 0.88f, u));
                    break;
                }
                case DeathId.CrispyNugget:
                {
                    // #5 Crispy Kittu: electrocution jitter + X-ray skeleton flicker + soot (no gore bones!).
                    HideBonesAndSkull();
                    SetDecal(false);
                    float jolt = u < 0.65f ? Mathf.Sin(u * 90f) * 0.06f : 0f;
                    p.x += jolt;
                    p.y += u < 0.32f ? Mathf.Sin(a * Mathf.PI) * 0.25f : 0f;
                    r = Quaternion.Euler(gag * 85f, 0f, set * 12f) * _baseRot;
                    SetFloatProp(FlickerHzId, u < 0.65f ? 16f : 2f);
                    SetFloatProp(SootTintId, Mathf.Lerp(0.1f, 0.72f, u));
                    break;
                }
                case DeathId.ForbiddenSnack:
                {
                    // #6 Glue Board: stuck & struggling with puffed cheeks!
                    HideBonesAndSkull();
                    SetDecal(false);
                    float puff = u < 0.18f ? 1f : (u < 0.70f ? Mathf.Lerp(1f, 1.48f, imp) + Mathf.Sin(gag * 14f) * 0.08f : 1.32f);
                    s = new Vector3(_baseScale.x * puff, _baseScale.y * Mathf.Lerp(1f, 1.15f, imp), _baseScale.z * puff);
                    if (u > 0.65f)
                    {
                        float flop = Mathf.Clamp01((u - 0.65f) / 0.25f);
                        r = Quaternion.Euler(0f, 0f, Mathf.SmoothStep(0f, 92f, flop)) * _baseRot;
                        p.y += 0.12f * flop;
                    }

                    SetFloatProp(CheekScaleId, Mathf.Lerp(1.0f, 2.3f, u < 0.18f ? 0f : imp));
                    break;
                }
                case DeathId.PopcornMode:
                {
                    // #7 Popcorn Mode: overheating hops & caramel toast ramp (no gore bones!).
                    HideBonesAndSkull();
                    SetDecal(false);
                    float hops = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3.5f)) * (1f - set * 0.75f);
                    p.y += hops * 0.52f;
                    p.x += Mathf.Sin(u * 40f) * 0.04f * (1f - set);
                    r = Quaternion.Euler(u * 180f, 0f, Mathf.Sin(u * 18f) * 18f) * _baseRot;
                    s *= 1f + hops * 0.18f;
                    SetFloatProp(ToastFactorId, Mathf.Lerp(0.05f, 0.95f, u));
                    break;
                }
                case DeathId.StrawberrySmoothie:
                {
                    // #8 Smoothie: spin violently into vivid crimson swirl vortex + blood + bones & skull!
                    float spin = u < 0.14f ? 0f : Mathf.Pow((u - 0.14f) / 0.86f, 1.35f) * 1800f;
                    p.y += Mathf.Sin(u * 18f) * 0.10f + (u > 0.18f ? 0.18f * (1f - set) : 0f);
                    r = Quaternion.Euler(Mathf.Sin(u * 14f) * 16f, spin, 0f) * _baseRot;
                    float redMix = Mathf.Clamp01((u - 0.12f) / 0.28f);
                    SetFloatProp(GoreBlendId, redMix);
                    SetFloatProp(SwirlAmountId, Mathf.Lerp(0.25f, 0.95f, redMix));
                    SetFloatProp(AngularVelId, Mathf.Lerp(240f, 1200f, redMix));
                    bool splat = u > 0.34f;
                    SetDecal(splat);
                    if (splat)
                    {
                        AnimateBonesAndSkull(Mathf.Clamp01((u - 0.34f) / 0.66f), true, 0.78f, 0.62f);
                    }
                    else
                    {
                        HideBonesAndSkull();
                    }

                    break;
                }
                case DeathId.HeartAttack:
                {
                    // #9 Heart Attack: FREEZE & SHAKE -> BULGING RED HEARTBEAT GLOW -> BOOM! Blood, bones & skull!
                    if (u < 0.28f)
                    {
                        float k = u / 0.28f;
                        float hop = Mathf.Sin(k * Mathf.PI) * 0.42f;
                        p.y += hop;
                        p.x += Mathf.Sin(u * 120f) * 0.065f;
                        p.z += Mathf.Cos(u * 105f) * 0.035f;
                        s *= 1f + Mathf.Lerp(0.08f, 0.28f, k);
                        SetFloatProp(ShockAmountId, 1.0f);
                        SetFloatProp(BlastRedId, 0.0f);
                        SetDecal(false);
                        HideBonesAndSkull();
                    }
                    else if (u < 0.42f)
                    {
                        float k = (u - 0.28f) / 0.14f;
                        float beat = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f));
                        float swell = Mathf.Lerp(1.26f, 1.62f, k) + beat * 0.20f;
                        p.y += 0.28f + beat * 0.14f;
                        p.x += Mathf.Sin(u * 150f) * 0.085f;
                        s = new Vector3(_baseScale.x * swell, _baseScale.y * swell, _baseScale.z * swell);
                        SetFloatProp(ShockAmountId, beat > 0.45f ? 0.9f : 0.2f);
                        SetFloatProp(BlastRedId, Mathf.Lerp(0.25f, 1.0f, k));
                        SetDecal(false);
                        HideBonesAndSkull();
                    }
                    else
                    {
                        float b = Mathf.Clamp01((u - 0.42f) / 0.58f);
                        p.y = _basePos.y + 0.042f;
                        r = Quaternion.Euler(90f, 0f, 0f) * _baseRot;
                        s = new Vector3(_baseScale.x * 1.48f, _baseScale.y * 1.38f, _baseScale.z * 0.09f);
                        SetFloatProp(ShockAmountId, 0.0f);
                        SetFloatProp(BlastRedId, 0.95f);
                        SetDecal(true);
                        AnimateBonesAndSkull(b, true, 0.85f, 0.72f);
                    }

                    break;
                }
                case DeathId.Bookmark:
                {
                    // #10 Mouse Trap Snap: violent ribbon crunch + blood decal + bone & skull pop!
                    float crunch = u < 0.16f ? 1f : Mathf.Lerp(1f, 0.09f, imp);
                    s = new Vector3(_baseScale.x * Mathf.Lerp(1.42f, 1f, crunch), _baseScale.y * Mathf.Lerp(1.12f, 1f, crunch), _baseScale.z * crunch);
                    p.y += u < 0.16f ? 0.06f : 0.05f;
                    r = Quaternion.Euler(0f, Mathf.Sin(gag * Mathf.PI * 2f) * 12f, u > 0.24f ? 14f : 0f) * _baseRot;
                    SetFloatProp(SquashZId, crunch);
                    bool snapped = u >= 0.20f;
                    SetDecal(snapped);
                    if (snapped)
                    {
                        AnimateBonesAndSkull(Mathf.Clamp01((u - 0.20f) / 0.80f), true, 0.65f, 0.55f);
                    }
                    else
                    {
                        HideBonesAndSkull();
                    }

                    break;
                }
                case DeathId.ToxicSpill:
                {
                    // #11 Toxic Spill: wobbly radioactive rim faint (no gore bones!).
                    HideBonesAndSkull();
                    SetDecal(false);
                    float sway = Mathf.Sin(u * 10f) * 18f * (1f - set);
                    r = Quaternion.Euler(Mathf.SmoothStep(0f, 88f, gag), u * 140f, sway) * _baseRot;
                    p.y += gag * 0.10f;
                    SetFloatProp(PulseHzId, u < 0.7f ? 4.5f : 1.5f);
                    break;
                }
                case DeathId.WindBlasted:
                {
                    // #12 Wind Blasted: pinwheel tumble backward with ear flutter (no gore bones!).
                    HideBonesAndSkull();
                    SetDecal(false);
                    float blast = Mathf.Clamp01((u - 0.16f) / 0.55f);
                    p.z -= blast * 0.75f;
                    p.y += Mathf.Sin(blast * Mathf.PI) * 0.32f;
                    r = Quaternion.Euler(-blast * 360f, 0f, Mathf.Sin(u * 30f) * 14f) * _baseRot;
                    SetFloatProp(EarFlapId, Mathf.Lerp(0.1f, 1.0f, blast));
                    SetFloatProp(SootRimId, Mathf.Lerp(0.15f, 0.55f, blast));
                    break;
                }
            }

            _animRoot.localPosition = p;
            _animRoot.localScale = s;
            _animRoot.localRotation = r;
        }

        private void SetDecal(bool show)
        {
            if (_impactDecal == null) return;
            if (_impactDecal.activeSelf != show) _impactDecal.SetActive(show);
            if (show) _impactDecal.transform.localPosition = _decalBaseLocalPos;
        }

        private void HideBonesAndSkull()
        {
            AnimateBonesAndSkull(0f, false, 0f, 0f);
        }

        private void AnimateBonesAndSkull(float b, bool visible, float radiusMax, float arcHeight)
        {
            const float gravity = 11.8f;
            const float restitution = 0.44f;
            const float floorBounceLossXZ = 0.62f;

            float simTime = Mathf.Clamp01(b) * 1.45f;

            if (_boneBurstPieces != null)
            {
                int count = _boneBurstPieces.Length;
                for (int i = 0; i < count; i++)
                {
                    Transform bt = _boneBurstPieces[i];
                    if (bt == null) continue;
                    if (bt.gameObject.activeSelf != visible) bt.gameObject.SetActive(visible);
                    if (!visible) continue;

                    Quaternion baseRot = (_boneBaseRot != null && i < _boneBaseRot.Length) ? _boneBaseRot[i] : Quaternion.identity;
                    Vector3 baseScale = (_boneBaseScale != null && i < _boneBaseScale.Length) ? _boneBaseScale[i] : Vector3.one;
                    float ang = i * (Mathf.PI * 2f / Mathf.Max(1, count));
                    float speedMul = 0.85f + (i % 3) * 0.16f;
                    float initVy = Mathf.Sqrt(2f * gravity * Mathf.Max(0.18f, arcHeight * (0.85f + (i % 2) * 0.25f)));
                    float initHoriz = (radiusMax * speedMul) / 0.82f;

                    EvalBallisticBounce(
                        simTime, initHoriz, initVy, gravity, restitution, floorBounceLossXZ,
                        0.058f, 440f + (i % 3) * 95f,
                        out float distXZ, out float posY, out float spinDeg);

                    bt.localPosition = new Vector3(Mathf.Cos(ang) * distXZ, posY, Mathf.Sin(ang) * distXZ);
                    bt.localRotation = Quaternion.Euler(spinDeg, ang * Mathf.Rad2Deg, spinDeg * 0.68f) * baseRot;
                    bt.localScale = baseScale;
                }
            }

            if (_skullPiece != null)
            {
                if (_skullPiece.gameObject.activeSelf != visible) _skullPiece.gameObject.SetActive(visible);
                if (visible)
                {
                    float skullVy = Mathf.Sqrt(2f * gravity * Mathf.Max(0.26f, arcHeight + 0.30f));
                    float skullHoriz = (radiusMax * 0.36f) / 0.88f;

                    EvalBallisticBounce(
                        simTime, skullHoriz, skullVy, gravity * 0.92f, 0.48f, 0.66f,
                        0.115f, 380f,
                        out float driftXZ, out float skullY, out float skullSpin);

                    _skullPiece.localPosition = new Vector3(_skullBasePos.x, skullY, _skullBasePos.z + driftXZ);
                    _skullPiece.localRotation = Quaternion.Euler(Mathf.Sin(skullSpin * 0.05f) * 20f, skullSpin, 0f) * _skullBaseRot;
                    _skullPiece.localScale = _skullBaseScale;
                }
            }
        }

        /// <summary>
        /// Deterministic closed-form multi-bounce trajectory with gravity, restitution,
        /// horizontal bounce friction, and angular spin damping (safe for looping previews!).
        /// </summary>
        private static void EvalBallisticBounce(
            float simTime, float initHorizSpeed, float initVy, float gravity,
            float restitution, float xzDamp, float restY, float initSpinDegPerSec,
            out float distXZ, out float posY, out float spinDeg)
        {
            float tLeft = Mathf.Max(0f, simTime);
            float vy = initVy;
            float vx = initHorizSpeed;
            float spinVel = initSpinDegPerSec;
            distXZ = 0f;
            posY = restY;
            spinDeg = 0f;

            for (int bounce = 0; bounce < 4 && tLeft > 0f; bounce++)
            {
                float flightTime = (2f * vy) / Mathf.Max(1f, gravity);
                if (flightTime < 0.02f)
                {
                    // Settle roll & spin gently to rest on the floor.
                    float rollDrag = 4.5f;
                    distXZ += vx * (1f - Mathf.Exp(-rollDrag * tLeft)) / rollDrag;
                    spinDeg += spinVel * (1f - Mathf.Exp(-rollDrag * tLeft)) / rollDrag;
                    posY = restY;
                    return;
                }

                if (tLeft <= flightTime)
                {
                    distXZ += vx * tLeft;
                    posY = restY + Mathf.Max(0f, vy * tLeft - 0.5f * gravity * tLeft * tLeft);
                    spinDeg += spinVel * tLeft;
                    return;
                }

                distXZ += vx * flightTime;
                spinDeg += spinVel * flightTime;
                tLeft -= flightTime;
                vy *= restitution;
                vx *= xzDamp;
                spinVel *= restitution * 1.1f;
            }

            if (tLeft > 0f)
            {
                float rollDrag = 5.0f;
                distXZ += vx * (1f - Mathf.Exp(-rollDrag * tLeft)) / rollDrag;
                spinDeg += spinVel * (1f - Mathf.Exp(-rollDrag * tLeft)) / rollDrag;
            }

            posY = restY;
        }

        private void SetFloatProp(int propId, float value)
        {
            if (_renderers == null || _mpb == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(propId, value);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void SetColorProp(int propId, Color value)
        {
            if (_renderers == null || _mpb == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(propId, value);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void SetVectorProp(int propId, Vector4 value)
        {
            if (_renderers == null || _mpb == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetVector(propId, value);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}

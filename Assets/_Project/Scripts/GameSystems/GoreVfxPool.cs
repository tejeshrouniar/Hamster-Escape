using System.Collections.Generic;
using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Zero-leak object pool for crimson blood decals, droplets, cartoon bones &amp; skulls,
    /// electric sparks, soot, fiery smoke puffs, toxic green puffs, dust puffs, cardboard crumbs,
    /// and water splashes. Ground-snaps bounces to the actual plinth/floor Y instead of hardcoding!
    /// </summary>
    public sealed class GoreVfxPool : MonoBehaviour
    {
        private struct PooledChunk
        {
            public Transform transform;
            public Renderer renderer;
            public Vector3 velocity;
            public Vector3 angularVel;
            public Quaternion baseLocalRot;
            public float groundY;
            public float life;
            public float maxLife;
            public float gravity;
            public bool active;
        }

        [Header("Materials (Shared Assets — Zero Runtime Material Allocation)")]
        [SerializeField] private Material _bloodDecalMat;
        [SerializeField] private Material _bloodChunkMat;
        [SerializeField] private Material _boneMat;
        [SerializeField] private Material _fluffMat;
        [SerializeField] private Material _sootMat;
        [SerializeField] private Material _crumbMat;
        [SerializeField] private Material _sparkMat;
        [SerializeField] private Material _waterMat;
        [SerializeField] private Material _softPuffMat;
        [SerializeField] private Material _toxicPuffMat;
        [SerializeField] private Material _fireSmokeMat;

        [Header("Pooled Reusable ParticleSystems (Optional)")]
        [SerializeField] private ParticleSystem _bloodMistPs;
        [SerializeField] private ParticleSystem _dustShockwavePs;
        [SerializeField] private ParticleSystem _smokePs;
        [SerializeField] private ParticleSystem _sparksPs;

        [Header("Mesh Prefabs & Sizing")]
        [SerializeField] private GameObject _bonePrefab;
        [SerializeField] private GameObject _skullPrefab;
        [SerializeField] private int _decalPoolSize = 20;
        [SerializeField] private int _chunkPoolSize = 110;
        [SerializeField] private int _bonePoolSize = 24;
        [SerializeField] private int _skullPoolSize = 6;

        private readonly List<GameObject> _decals = new List<GameObject>();
        private readonly List<PooledChunk> _chunks = new List<PooledChunk>();
        private readonly List<PooledChunk> _bones = new List<PooledChunk>();
        private readonly List<PooledChunk> _skulls = new List<PooledChunk>();
        private MaterialPropertyBlock _mpb;
        private int _decalCursor;
        private int _chunkCursor;
        private int _boneCursor;
        private int _skullCursor;
        private bool _initialized;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static readonly Color BloodFallbackCol = new Color(0.88f, 0.03f, 0.06f, 1f);
        private static readonly Color BoneFallbackCol = new Color(0.96f, 0.93f, 0.86f, 1f);
        private static readonly Color FluffFallbackCol = new Color(0.95f, 0.84f, 0.65f, 1f);
        private static readonly Color SootFallbackCol = new Color(0.14f, 0.12f, 0.14f, 1f);
        private static readonly Color CrumbFallbackCol = new Color(0.78f, 0.57f, 0.32f, 1f);
        private static readonly Color SparkFallbackCol = new Color(0.55f, 0.95f, 1.0f, 1f);
        private static readonly Color WaterFallbackCol = new Color(0.32f, 0.72f, 0.88f, 1f);
        private static readonly Color DustFallbackCol = new Color(0.82f, 0.78f, 0.72f, 0.85f);
        private static readonly Color ToxicFallbackCol = new Color(0.36f, 0.92f, 0.30f, 0.90f);
        private static readonly Color FireSmokeFallbackCol = new Color(1.0f, 0.48f, 0.12f, 0.90f);

        public void SetBonePrefab(GameObject bonePrefab)
        {
            _bonePrefab = bonePrefab;
        }

        public void SetSkullPrefab(GameObject skullPrefab)
        {
            _skullPrefab = skullPrefab;
        }

        public void SetEffectMaterials(
            Material softPuffMat, Material toxicPuffMat = null,
            Material fireSmokeMat = null, Material sparkMat = null)
        {
            if (softPuffMat != null) _softPuffMat = softPuffMat;
            if (toxicPuffMat != null) _toxicPuffMat = toxicPuffMat;
            if (fireSmokeMat != null) _fireSmokeMat = fireSmokeMat;
            if (sparkMat != null) _sparkMat = sparkMat;
        }

        public void ConfigureParticleSystems(
            ParticleSystem bloodMist = null,
            ParticleSystem dustShockwave = null,
            ParticleSystem smoke = null,
            ParticleSystem sparks = null)
        {
            if (bloodMist != null) _bloodMistPs = bloodMist;
            if (dustShockwave != null) _dustShockwavePs = dustShockwave;
            if (smoke != null) _smokePs = smoke;
            if (sparks != null) _sparksPs = sparks;
        }

        private static void EmitPs(ParticleSystem ps, Vector3 worldPos, int count)
        {
            if (ps == null || count <= 0) return;
            ps.transform.position = worldPos;
            ps.Emit(count);
        }

        private void Awake()
        {
            EnsurePools();
        }

        public void SpawnBloodDeathBurst(Vector3 pos, bool includeSoot = false, float? groundY = null)
        {
            EnsurePools();
            float gy = ResolveGroundY(pos, groundY);
            SpawnBloodDecal(pos, Random.Range(1.4f, 2.1f), gy);
            EmitPs(_bloodMistPs, pos + Vector3.up * 0.22f, 18);
            if (includeSoot) EmitPs(_smokePs, pos + Vector3.up * 0.26f, 12);
            EmitChunks(pos + Vector3.up * 0.2f, 22, _bloodChunkMat, BloodFallbackCol, 5.2f, 12f, 1.35f, 0.095f, gy);
            EmitChunks(pos + Vector3.up * 0.2f, 8, _fluffMat, FluffFallbackCol, 3.6f, 9f, 1.2f, 0.08f, gy);
            if (includeSoot) EmitChunks(pos + Vector3.up * 0.25f, 14, _sootMat, SootFallbackCol, 4.0f, 8f, 1.4f, 0.09f, gy);
        }

        public void SpawnRedSmoothieBurst(Vector3 pos, float? groundY = null)
        {
            EnsurePools();
            float gy = ResolveGroundY(pos, groundY);
            SpawnBloodDecal(pos, 2.35f, gy);
            EmitPs(_bloodMistPs, pos + Vector3.up * 0.26f, 26);
            EmitChunks(pos + Vector3.up * 0.25f, 34, _bloodChunkMat, BloodFallbackCol, 6.4f, 12f, 1.55f, 0.11f, gy);
        }

        public void SpawnBoneAndBloodBurst(Vector3 pos, int boneCount = 10, float? groundY = null)
        {
            float gy = ResolveGroundY(pos, groundY);
            SpawnSkullAndBonesBurst(pos, gy, boneCount, false, true);
        }

        public void SpawnSkullAndBonesBurst(
            Vector3 pos, float groundY, int boneCount = 8, bool spawnSkull = true, bool spawnBlood = true)
        {
            EnsurePools();
            if (spawnBlood)
            {
                SpawnBloodDecal(pos, 2.25f, groundY);
                EmitPs(_bloodMistPs, pos + Vector3.up * 0.24f, 22);
                EmitChunks(pos + Vector3.up * 0.25f, 28, _bloodChunkMat, BloodFallbackCol, 6.0f, 12f, 1.5f, 0.105f, groundY);
            }

            if (_bones.Count > 0)
            {
                for (int i = 0; i < boneCount; i++)
                {
                    int idx = _boneCursor;
                    _boneCursor = (_boneCursor + 1) % _bones.Count;
                    PooledChunk b = _bones[idx];
                    b.transform.position = pos + Vector3.up * 0.35f + Random.insideUnitSphere * 0.12f;
                    b.transform.rotation = Random.rotation * b.baseLocalRot;
                    b.transform.localScale = Vector3.one * Random.Range(0.75f, 1.25f);
                    Vector3 dir = new Vector3(Random.Range(-1f, 1f), Random.Range(0.65f, 1.5f), Random.Range(-1f, 1f)).normalized;
                    b.velocity = dir * Random.Range(3.2f, 6.2f);
                    b.angularVel = new Vector3(Random.Range(-420f, 420f), Random.Range(-360f, 360f), Random.Range(-320f, 320f));
                    b.groundY = groundY + 0.06f;
                    b.life = 2.0f;
                    b.maxLife = 2.0f;
                    b.gravity = 12f;
                    b.active = true;
                    b.transform.gameObject.SetActive(true);
                    _bones[idx] = b;
                }
            }

            if (spawnSkull && _skulls.Count > 0)
            {
                int idx = _skullCursor;
                _skullCursor = (_skullCursor + 1) % _skulls.Count;
                PooledChunk sk = _skulls[idx];
                sk.transform.position = pos + Vector3.up * 0.42f;
                sk.transform.rotation = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 360f), Random.Range(-15f, 15f)) * sk.baseLocalRot;
                sk.transform.localScale = Vector3.one * 1.15f;
                sk.velocity = new Vector3(Random.Range(-1.1f, 1.1f), 5.6f, Random.Range(-1.1f, 1.1f));
                sk.angularVel = new Vector3(Random.Range(-240f, 240f), Random.Range(-380f, 380f), Random.Range(-180f, 180f));
                sk.groundY = groundY + 0.12f;
                sk.life = 2.4f;
                sk.maxLife = 2.4f;
                sk.gravity = 11f;
                sk.active = true;
                sk.transform.gameObject.SetActive(true);
                _skulls[idx] = sk;
            }
        }

        public void SpawnBloodDecal(Vector3 worldPos, float size, float? groundY = null)
        {
            EnsurePools();
            if (_decals.Count == 0) return;
            float gy = ResolveGroundY(worldPos, groundY);
            GameObject d = _decals[_decalCursor];
            _decalCursor = (_decalCursor + 1) % _decals.Count;
            d.transform.position = new Vector3(worldPos.x, gy + 0.018f, worldPos.z);
            d.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            d.transform.localScale = new Vector3(size, size, 1f);
            if (_bloodDecalMat == null && d.TryGetComponent(out Renderer r))
            {
                ApplyTint(r, BloodFallbackCol);
            }

            d.SetActive(true);
        }

        public void SpawnCardboardCrumbs(Vector3 pos, int count = 8, float? groundY = null)
        {
            EnsurePools();
            EmitChunks(pos, count, _crumbMat, CrumbFallbackCol, 2.8f, 11f, 0.7f, 0.07f, ResolveGroundY(pos, groundY));
        }

        public void SpawnSparks(Vector3 pos, int count = 8, float? groundY = null)
        {
            EnsurePools();
            EmitPs(_sparksPs, pos, count);
            EmitChunks(pos, count, _sparkMat, SparkFallbackCol, 4.6f, 7f, 0.38f, 0.065f, ResolveGroundY(pos, groundY));
        }

        public void SpawnWaterSplash(Vector3 pos, int count = 10, float? groundY = null)
        {
            EnsurePools();
            EmitChunks(pos, count, _waterMat, WaterFallbackCol, 3.2f, 11f, 0.65f, 0.085f, ResolveGroundY(pos, groundY));
        }

        public void SpawnCrispySparksAndSoot(Vector3 pos, float? groundY = null)
        {
            EnsurePools();
            float gy = ResolveGroundY(pos, groundY);
            EmitPs(_sparksPs, pos + Vector3.up * 0.25f, 20);
            EmitPs(_smokePs, pos + Vector3.up * 0.30f, 14);
            EmitChunks(pos + Vector3.up * 0.25f, 20, _sparkMat, SparkFallbackCol, 5.2f, 6.5f, 0.45f, 0.07f, gy);
            EmitChunks(pos + Vector3.up * 0.28f, 16, _sootMat ?? _softPuffMat, SootFallbackCol, 3.0f, 2.8f, 1.2f, 0.14f, gy);
        }

        public void SpawnPopcornSmokeBurst(Vector3 pos, float? groundY = null)
        {
            EnsurePools();
            float gy = ResolveGroundY(pos, groundY);
            EmitPs(_smokePs, pos + Vector3.up * 0.26f, 18);
            EmitChunks(pos + Vector3.up * 0.25f, 16, _fireSmokeMat ?? _softPuffMat, FireSmokeFallbackCol, 3.8f, -1.4f, 1.0f, 0.15f, gy);
            EmitChunks(pos + Vector3.up * 0.22f, 12, _sootMat ?? _softPuffMat, SootFallbackCol, 3.2f, -0.8f, 1.2f, 0.16f, gy);
        }

        public void SpawnToxicPuffBurst(Vector3 pos, float? groundY = null)
        {
            EnsurePools();
            float gy = ResolveGroundY(pos, groundY);
            EmitPs(_smokePs, pos + Vector3.up * 0.24f, 14);
            EmitChunks(pos + Vector3.up * 0.22f, 18, _toxicPuffMat ?? _softPuffMat, ToxicFallbackCol, 2.8f, -1.2f, 1.15f, 0.15f, gy);
        }

        public void SpawnDustPuffBurst(Vector3 pos, int count = 14, float? groundY = null)
        {
            EnsurePools();
            float gy = ResolveGroundY(pos, groundY);
            EmitPs(_dustShockwavePs, pos + Vector3.up * 0.08f, Mathf.Max(8, count));
            EmitChunks(pos + Vector3.up * 0.18f, count, _softPuffMat ?? _fluffMat, DustFallbackCol, 3.2f, 0.8f, 0.9f, 0.14f, gy);
        }

        private float ResolveGroundY(Vector3 pos, float? explicitGroundY)
        {
            if (explicitGroundY.HasValue) return explicitGroundY.Value;
            Vector3 origin = pos + Vector3.up * 0.55f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 3.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                Transform ht = hit.transform;
                if (ht != null && ht.GetComponentInParent<SqueakPlayer>() == null && ht.GetComponentInParent<DeathAnimationPlayer>() == null)
                {
                    return hit.point.y;
                }
            }

            return 0.02f;
        }

        private void EmitChunks(
            Vector3 origin, int count, Material mat, Color fallbackColor,
            float speed, float gravity, float life, float size, float groundY)
        {
            if (_chunks.Count == 0) return;
            for (int i = 0; i < count; i++)
            {
                int idx = _chunkCursor;
                _chunkCursor = (_chunkCursor + 1) % _chunks.Count;
                PooledChunk c = _chunks[idx];
                c.transform.position = origin + Random.insideUnitSphere * 0.14f;
                c.transform.localScale = Vector3.one * Random.Range(size * 0.65f, size * 1.45f);
                Vector3 dir = new Vector3(Random.Range(-1f, 1f), Random.Range(0.45f, 1.4f), Random.Range(-1f, 1f)).normalized;
                c.velocity = dir * Random.Range(speed * 0.45f, speed);
                c.groundY = groundY + 0.03f;
                c.life = Random.Range(life * 0.65f, life);
                c.maxLife = c.life;
                c.gravity = gravity;
                c.active = true;
                if (c.renderer != null)
                {
                    if (mat != null)
                    {
                        c.renderer.sharedMaterial = mat;
                        c.renderer.SetPropertyBlock(null);
                    }
                    else
                    {
                        ApplyTint(c.renderer, fallbackColor);
                    }
                }

                c.transform.gameObject.SetActive(true);
                _chunks[idx] = c;
            }
        }

        private void ApplyTint(Renderer r, Color col)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, col);
            _mpb.SetColor(ColorId, col);
            r.SetPropertyBlock(_mpb);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            StepList(_chunks, dt, false);
            StepList(_bones, dt, true);
            StepList(_skulls, dt, true);
        }

        private static void StepList(List<PooledChunk> list, float dt, bool keepSize)
        {
            for (int i = 0; i < list.Count; i++)
            {
                PooledChunk c = list[i];
                if (!c.active) continue;
                c.life -= dt;
                if (c.life <= 0f)
                {
                    c.active = false;
                    c.transform.gameObject.SetActive(false);
                    list[i] = c;
                    continue;
                }

                c.velocity.y -= c.gravity * dt;
                Vector3 nextPos = c.transform.position + c.velocity * dt;
                if (nextPos.y < c.groundY)
                {
                    nextPos.y = c.groundY;
                    c.velocity.x *= 0.56f;
                    c.velocity.z *= 0.56f;
                    float bounceY = Mathf.Abs(c.velocity.y) * (keepSize ? 0.42f : 0.28f);
                    c.velocity.y = bounceY > 0.35f ? bounceY : 0f;
                    c.angularVel *= 0.52f;
                }

                c.transform.position = nextPos;
                if (keepSize)
                {
                    c.transform.Rotate(c.angularVel.x * dt, c.angularVel.y * dt, c.angularVel.z * dt, Space.Self);
                    if (nextPos.y <= c.groundY + 0.004f && c.velocity.y <= 0.05f)
                    {
                        float rollDamp = Mathf.Exp(-5.0f * dt);
                        c.velocity.x *= rollDamp;
                        c.velocity.z *= rollDamp;
                        c.angularVel *= rollDamp;
                    }
                }
                else
                {
                    c.transform.Rotate(240f * dt, 180f * dt, 0f, Space.Self);
                    if (c.life < c.maxLife * 0.35f) c.transform.localScale *= 0.92f;
                }

                list[i] = c;
            }
        }

        private void EnsurePools()
        {
            if (_initialized) return;
            _initialized = true;
            _mpb = new MaterialPropertyBlock();

            for (int i = 0; i < _decalPoolSize; i++)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"BloodDecal_{i}";
                q.transform.SetParent(transform, false);
                Destroy(q.GetComponent<Collider>());
                Renderer r = q.GetComponent<Renderer>();
                if (_bloodDecalMat != null) r.sharedMaterial = _bloodDecalMat;
                else ApplyTint(r, BloodFallbackCol);
                q.SetActive(false);
                _decals.Add(q);
            }

            for (int i = 0; i < _chunkPoolSize; i++)
            {
                GameObject ch = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ch.name = $"GoreChunk_{i}";
                ch.transform.SetParent(transform, false);
                Destroy(ch.GetComponent<Collider>());
                Renderer r = ch.GetComponent<Renderer>();
                if (_bloodChunkMat != null) r.sharedMaterial = _bloodChunkMat;
                ch.SetActive(false);
                _chunks.Add(new PooledChunk
                {
                    transform = ch.transform,
                    renderer = r,
                    baseLocalRot = Quaternion.identity,
                    groundY = 0.05f,
                    active = false
                });
            }

            for (int i = 0; i < _bonePoolSize; i++)
            {
                GameObject bn;
                if (_bonePrefab != null)
                {
                    bn = Instantiate(_bonePrefab, transform);
                }
                else
                {
                    bn = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    bn.transform.SetParent(transform, false);
                    bn.transform.localScale = new Vector3(0.08f, 0.18f, 0.08f);
                    Renderer r = bn.GetComponent<Renderer>();
                    if (_boneMat != null) r.sharedMaterial = _boneMat;
                    else ApplyTint(r, BoneFallbackCol);
                }

                bn.name = $"BoneChunk_{i}";
                foreach (Collider c in bn.GetComponentsInChildren<Collider>(true)) Destroy(c);
                bn.SetActive(false);
                _bones.Add(new PooledChunk
                {
                    transform = bn.transform,
                    renderer = bn.GetComponentInChildren<Renderer>(true),
                    baseLocalRot = bn.transform.localRotation,
                    groundY = 0.06f,
                    active = false
                });
            }

            for (int i = 0; i < _skullPoolSize; i++)
            {
                GameObject sk;
                if (_skullPrefab != null)
                {
                    sk = Instantiate(_skullPrefab, transform);
                }
                else
                {
                    sk = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sk.transform.SetParent(transform, false);
                    sk.transform.localScale = Vector3.one * 0.24f;
                    Renderer r = sk.GetComponent<Renderer>();
                    if (_boneMat != null) r.sharedMaterial = _boneMat;
                    else ApplyTint(r, BoneFallbackCol);
                }

                sk.name = $"SkullChunk_{i}";
                foreach (Collider c in sk.GetComponentsInChildren<Collider>(true)) Destroy(c);
                sk.SetActive(false);
                _skulls.Add(new PooledChunk
                {
                    transform = sk.transform,
                    renderer = sk.GetComponentInChildren<Renderer>(true),
                    baseLocalRot = sk.transform.localRotation,
                    groundY = 0.12f,
                    active = false
                });
            }
        }
    }
}

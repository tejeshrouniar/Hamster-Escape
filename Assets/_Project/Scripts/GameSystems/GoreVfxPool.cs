using System.Collections.Generic;
using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Mobile-optimized object pool for vivid crimson blood splat PNG decals,
    /// blood droplets, fluff puffs, soot, cardboard crumbs, electric sparks, and water drops.
    /// </summary>
    public sealed class GoreVfxPool : MonoBehaviour
    {
        private struct PooledChunk
        {
            public Transform transform;
            public Vector3 velocity;
            public float life;
            public float maxLife;
            public float gravity;
            public bool active;
        }

        [SerializeField] private Material _bloodDecalMat;
        [SerializeField] private Material _bloodChunkMat;
        [SerializeField] private Material _fluffMat;
        [SerializeField] private Material _sootMat;
        [SerializeField] private Material _crumbMat;
        [SerializeField] private Material _sparkMat;
        [SerializeField] private Material _waterMat;
        [SerializeField] private int _decalPoolSize = 18;
        [SerializeField] private int _chunkPoolSize = 96;

        private readonly List<GameObject> _decals = new List<GameObject>();
        private readonly List<PooledChunk> _chunks = new List<PooledChunk>();
        private int _decalCursor;
        private int _chunkCursor;
        private bool _initialized;

        public void Configure(
            Material bloodDecalMat, Material bloodChunkMat, Material fluffMat,
            Material sootMat, Material crumbMat, Material sparkMat, Material waterMat)
        {
            _bloodDecalMat = bloodDecalMat;
            _bloodChunkMat = bloodChunkMat;
            _fluffMat = fluffMat;
            _sootMat = sootMat;
            _crumbMat = crumbMat;
            _sparkMat = sparkMat;
            _waterMat = waterMat;
        }

        private void Awake()
        {
            EnsurePools();
        }

        public void SpawnBloodDeathBurst(Vector3 pos, bool includeSoot = false)
        {
            EnsurePools();
            SpawnBloodDecal(pos);
            EmitChunks(pos + Vector3.up * 0.28f, 20, _bloodChunkMat, 5.2f, 12f, 0.95f, 0.13f);
            EmitChunks(pos + Vector3.up * 0.22f, 9, _fluffMat, 3.8f, 9f, 1.0f, 0.15f);
            if (includeSoot) EmitChunks(pos + Vector3.up * 0.28f, 10, _sootMat, 3.4f, 5f, 0.85f, 0.16f);
        }

        public void SpawnBloodDecal(Vector3 pos)
        {
            EnsurePools();
            if (_decals.Count == 0) return;
            GameObject d = _decals[_decalCursor];
            _decalCursor = (_decalCursor + 1) % _decals.Count;
            d.transform.position = new Vector3(pos.x, 0.025f, pos.z);
            d.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            float s = Random.Range(1.1f, 1.85f);
            d.transform.localScale = new Vector3(s, s, 1f);
            d.SetActive(true);
        }

        public void SpawnCardboardCrumbs(Vector3 pos, int count = 6)
        {
            EnsurePools();
            EmitChunks(pos, count, _crumbMat, 2.8f, 10f, 0.55f, 0.075f);
        }

        public void SpawnSparks(Vector3 pos, int count = 8)
        {
            EnsurePools();
            EmitChunks(pos, count, _sparkMat, 4.6f, 7f, 0.35f, 0.065f);
        }

        public void SpawnWaterSplash(Vector3 pos, int count = 10)
        {
            EnsurePools();
            EmitChunks(pos, count, _waterMat, 3.2f, 11f, 0.65f, 0.085f);
        }

        private void EmitChunks(Vector3 origin, int count, Material mat, float speed, float gravity, float life, float size)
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
                c.life = Random.Range(life * 0.65f, life);
                c.maxLife = c.life;
                c.gravity = gravity;
                c.active = true;
                if (mat != null && c.transform.TryGetComponent(out Renderer r)) r.sharedMaterial = mat;
                c.transform.gameObject.SetActive(true);
                _chunks[idx] = c;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            for (int i = 0; i < _chunks.Count; i++)
            {
                PooledChunk c = _chunks[i];
                if (!c.active) continue;
                c.life -= dt;
                if (c.life <= 0f)
                {
                    c.active = false;
                    c.transform.gameObject.SetActive(false);
                    _chunks[i] = c;
                    continue;
                }

                c.velocity.y -= c.gravity * dt;
                Vector3 nextPos = c.transform.position + c.velocity * dt;
                if (nextPos.y < 0.04f)
                {
                    nextPos.y = 0.04f;
                    c.velocity.x *= 0.45f;
                    c.velocity.z *= 0.45f;
                    c.velocity.y = Mathf.Abs(c.velocity.y) * 0.25f;
                }

                c.transform.position = nextPos;
                c.transform.Rotate(240f * dt, 180f * dt, 0f, Space.Self);
                if (c.life < c.maxLife * 0.35f) c.transform.localScale *= 0.92f;
                _chunks[i] = c;
            }
        }

        private void EnsurePools()
        {
            if (_initialized) return;
            _initialized = true;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_bloodDecalMat == null) _bloodDecalMat = MakeMat(lit, new Color(0.76f, 0.03f, 0.06f, 0.96f));
            if (_bloodChunkMat == null) _bloodChunkMat = MakeMat(lit, new Color(0.84f, 0.04f, 0.07f, 1f));
            if (_fluffMat == null) _fluffMat = MakeMat(lit, new Color(0.95f, 0.84f, 0.65f, 1f));
            if (_sootMat == null) _sootMat = MakeMat(lit, new Color(0.10f, 0.09f, 0.10f, 1f));
            if (_crumbMat == null) _crumbMat = MakeMat(lit, new Color(0.78f, 0.57f, 0.32f, 1f));
            if (_sparkMat == null) _sparkMat = MakeMat(lit, new Color(0.45f, 0.95f, 1.0f, 1f));
            if (_waterMat == null) _waterMat = MakeMat(lit, new Color(0.32f, 0.72f, 0.88f, 1f));

            for (int i = 0; i < _decalPoolSize; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"BloodDecal_{i}";
                q.transform.SetParent(transform, false);
                Destroy(q.GetComponent<Collider>());
                q.GetComponent<Renderer>().sharedMaterial = _bloodDecalMat;
                q.SetActive(false);
                _decals.Add(q);
            }

            for (int i = 0; i < _chunkPoolSize; i++)
            {
                var ch = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ch.name = $"GoreChunk_{i}";
                ch.transform.SetParent(transform, false);
                Destroy(ch.GetComponent<Collider>());
                ch.GetComponent<Renderer>().sharedMaterial = _bloodChunkMat;
                ch.SetActive(false);
                _chunks.Add(new PooledChunk { transform = ch.transform, active = false });
            }
        }

        private static Material MakeMat(Shader s, Color c)
        {
            var m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            return m;
        }
    }
}

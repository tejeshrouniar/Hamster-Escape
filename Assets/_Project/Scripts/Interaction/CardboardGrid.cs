using System;
using System.Collections.Generic;
using HamsterEscape.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace HamsterEscape.Interaction
{
    /// <summary>
    /// Builds and manages a grid of 0.5x0.5 CardboardTile instances from ASCII pattern rows.
    /// </summary>
    public sealed class CardboardGrid : MonoBehaviour
    {
        public const float CellSize = 0.5f;

        [SerializeField] private string[] _patternRows;
        [SerializeField] private bool _tapePeelable = true;
        [SerializeField] private bool _buildOnAwake = true;
        [SerializeField] private float _tileDepth = 0.95f;
        [SerializeField] private GameObject _tileVisualPrefab;
        [SerializeField] private Material _normalMaterial;
        [SerializeField] private Material _wetMaterial;
        [SerializeField] private Material _tapedMaterial;
        [SerializeField] private Material _reinforcedMaterial;

        private readonly List<CardboardTile> _tiles = new List<CardboardTile>();
        private int _width;
        private int _height;
        private bool _built;

        public int Width => _width;
        public int Height => _height;
        public IReadOnlyList<CardboardTile> Tiles => _tiles;

        public event Action<int, int> TileRemoved;
        public event Action<char> TapePeeled;

        private void Awake()
        {
            if (_buildOnAwake && !_built && _patternRows != null && _patternRows.Length > 0)
            {
                Build();
            }
        }

        public void Configure(
            string[] patternRows,
            Material normalMat,
            Material wetMat,
            Material tapedMat,
            Material reinforcedMat,
            bool tapePeelable = true)
        {
            _patternRows = patternRows;
            _normalMaterial = normalMat;
            _wetMaterial = wetMat;
            _tapedMaterial = tapedMat;
            _reinforcedMaterial = reinforcedMat;
            _tapePeelable = tapePeelable;
            _built = false;
        }

        public void Build()
        {
            if (_built)
            {
                return;
            }

            ClearExisting();

            CardboardPattern.Cell[] cells = CardboardPattern.Parse(_patternRows, out _width, out _height);
            int cardboardLayer = LayerMask.NameToLayer("Cardboard");
            if (cardboardLayer < 0)
            {
                cardboardLayer = 0;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                CardboardPattern.Cell cell = cells[i];
                if (cell.State == CardboardTileState.Removed)
                {
                    continue;
                }

                GameObject tileGo = new GameObject($"Tile_{cell.X}_{cell.Y}");
                tileGo.layer = cardboardLayer;
                tileGo.transform.SetParent(transform, false);
                tileGo.transform.localPosition = new Vector3(
                    cell.X * CellSize + CellSize * 0.5f,
                    cell.Y * CellSize + CellSize * 0.5f,
                    0f);

                var col = tileGo.AddComponent<BoxCollider2D>();
                col.size = new Vector2(CellSize, CellSize);

                GameObject visual;
                if (_tileVisualPrefab != null)
                {
                    visual = Instantiate(_tileVisualPrefab, tileGo.transform, false);
                }
                else
                {
                    visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    visual.transform.SetParent(tileGo.transform, false);
                    Collider col3D = visual.GetComponent<Collider>();
                    if (col3D != null)
                    {
                        Destroy(col3D);
                    }
                }

                visual.name = "Visual";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localScale = new Vector3(CellSize, CellSize, _tileDepth);

                var sg = visual.GetComponent<SortingGroup>();
                if (sg == null)
                {
                    sg = visual.AddComponent<SortingGroup>();
                }

                sg.sortingLayerName = "Gameplay";
                sg.sortingOrder = Mathf.RoundToInt(-tileGo.transform.position.y * 10f);

                var tile = tileGo.AddComponent<CardboardTile>();
                tile.Initialize(this, cell.X, cell.Y, cell.State, cell.TapeGroup, _tapePeelable);
                _tiles.Add(tile);
            }

            _built = true;
        }

        public Material GetMaterialForState(CardboardTileState state)
        {
            switch (state)
            {
                case CardboardTileState.Wet:
                    return _wetMaterial != null ? _wetMaterial : _normalMaterial;
                case CardboardTileState.Taped:
                    return _tapedMaterial != null ? _tapedMaterial : _normalMaterial;
                case CardboardTileState.Reinforced:
                    return _reinforcedMaterial != null ? _reinforcedMaterial : _normalMaterial;
                default:
                    return _normalMaterial;
            }
        }

        public void PeelTapeGroup(char group, bool makeWet = false)
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                CardboardTile tile = _tiles[i];
                if (tile != null && tile.State == CardboardTileState.Taped && tile.TapeGroup == group)
                {
                    tile.SetState(makeWet ? CardboardTileState.Wet : CardboardTileState.Normal);
                }
            }

            TapePeeled?.Invoke(group);
        }

        public void SoakWorldRect(Rect worldRect)
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                CardboardTile tile = _tiles[i];
                if (tile != null && !tile.IsRemoved && worldRect.Contains((Vector2)tile.transform.position))
                {
                    tile.Soak();
                }
            }
        }

        public void NotifyTileRemoved(int x, int y)
        {
            TileRemoved?.Invoke(x, y);
        }

        private void ClearExisting()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            _tiles.Clear();
            _built = false;
        }
    }
}

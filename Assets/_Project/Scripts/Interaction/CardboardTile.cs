using HamsterEscape.Data;
using UnityEngine;

namespace HamsterEscape.Interaction
{
    /// <summary>
    /// Individual 0.5x0.5 chewable cardboard cell on a CardboardGrid.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CardboardTile : Chewable
    {
        private CardboardGrid _grid;
        private int _cellX;
        private int _cellY;
        private CardboardTileState _state = CardboardTileState.Normal;
        private char _tapeGroup;
        private bool _tapeIsPeelable;

        private BoxCollider2D _collider;
        private Renderer _renderer;
        private Vector3 _baseScale = Vector3.one;

        public CardboardTileState State => _state;
        public char TapeGroup => _tapeGroup;
        public bool IsRemoved => _state == CardboardTileState.Removed;

        public override bool CanChew
        {
            get
            {
                if (_state == CardboardTileState.Normal || _state == CardboardTileState.Wet)
                {
                    return true;
                }

                return _state == CardboardTileState.Taped && _tapeIsPeelable;
            }
        }

        public override bool IsBlocked
        {
            get
            {
                if (_state == CardboardTileState.Reinforced)
                {
                    return true;
                }

                return _state == CardboardTileState.Taped && !_tapeIsPeelable;
            }
        }

        public override int Priority
        {
            get
            {
                if (_state == CardboardTileState.Taped && _tapeIsPeelable)
                {
                    return 20;
                }

                if (_state == CardboardTileState.Normal || _state == CardboardTileState.Wet)
                {
                    return 10;
                }

                // Blocked tiles (Reinforced, unpeelable Taped) never beat chewable tiles in the same overlap.
                return 0;
            }
        }

        private void Awake()
        {
            _collider = GetComponent<BoxCollider2D>();
            _renderer = GetComponentInChildren<Renderer>(true);
            _baseScale = transform.localScale;
        }

        public void Initialize(CardboardGrid grid, int x, int y, CardboardTileState state, char tapeGroup, bool peelableTape)
        {
            _grid = grid;
            _cellX = x;
            _cellY = y;
            _state = state;
            _tapeGroup = tapeGroup;
            _tapeIsPeelable = peelableTape;

            if (_collider == null)
            {
                _collider = GetComponent<BoxCollider2D>();
            }

            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<Renderer>(true);
            }

            _baseScale = transform.localScale;
            ApplyStateVisual();
        }

        public void SetState(CardboardTileState newState)
        {
            _state = newState;
            if (newState != CardboardTileState.Taped)
            {
                _tapeGroup = '\0';
                _tapeIsPeelable = false;
            }

            ApplyStateVisual();
        }

        public override float GetChewDuration(PlayerConfig config)
        {
            if (config == null)
            {
                return 0.65f;
            }

            switch (_state)
            {
                case CardboardTileState.Wet:
                    return config.WetChewSeconds;
                case CardboardTileState.Taped:
                    return config.TapePeelSeconds;
                default:
                    return config.NormalChewSeconds;
            }
        }

        public override void OnChewProgress(float normalizedProgress)
        {
            if (_state == CardboardTileState.Removed)
            {
                return;
            }

            float shrink = 1f - Mathf.Clamp01(normalizedProgress) * 0.14f;
            float wobble = Mathf.Sin(normalizedProgress * 30f) * 0.03f * normalizedProgress;
            transform.localScale = new Vector3(
                _baseScale.x * (shrink + wobble),
                _baseScale.y * (shrink - wobble),
                _baseScale.z);
        }

        public override void OnChewCompleted()
        {
            transform.localScale = _baseScale;

            if (_state == CardboardTileState.Taped && _tapeIsPeelable)
            {
                // A small hamster peels only the single taped box being chewed,
                // not every taped box in the entire level. (TapeCorner / WaterSoaker handle group peels.)
                SetState(CardboardTileState.Normal);
                return;
            }

            if (_state == CardboardTileState.Normal || _state == CardboardTileState.Wet)
            {
                SetState(CardboardTileState.Removed);
                if (_grid != null)
                {
                    _grid.NotifyTileRemoved(_cellX, _cellY);
                }
            }
        }

        public void Soak()
        {
            if (_state == CardboardTileState.Normal)
            {
                SetState(CardboardTileState.Wet);
            }
            else if (_state == CardboardTileState.Taped)
            {
                if (_grid != null)
                {
                    _grid.PeelTapeGroup(_tapeGroup, makeWet: true);
                }
                else
                {
                    SetState(CardboardTileState.Wet);
                }
            }
        }

        private void ApplyStateVisual()
        {
            bool solid = _state != CardboardTileState.Removed;
            if (_collider != null)
            {
                _collider.enabled = solid;
            }

            if (_renderer != null)
            {
                _renderer.enabled = solid;
                if (solid && _grid != null)
                {
                    Material mat = _grid.GetMaterialForState(_state);
                    if (mat != null)
                    {
                        _renderer.sharedMaterial = mat;
                    }
                }
            }

            transform.localScale = _baseScale;
        }
    }
}

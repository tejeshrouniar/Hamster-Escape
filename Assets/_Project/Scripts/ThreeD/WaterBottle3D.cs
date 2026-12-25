using System.Collections;
using HamsterEscape.Core;
using UnityEngine;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// 3D hanging water bottle puzzle:
    /// Chew its cradle (CardboardWall3D) or interact to tip the bottle, pouring water onto
    /// a sealed unchewable CardboardWall3D to soften it so Kittu can chew straight through!
    /// </summary>
    public sealed class WaterBottle3D : MonoBehaviour
    {
        [SerializeField] private Transform _bottleVisual;
        [SerializeField] private CardboardWall3D _cradle;
        [SerializeField] private CardboardWall3D _sealedTargetWall;
        [SerializeField] private Material _wetMaterial;
        [SerializeField] private float _tipAngle = 68f;

        private bool _hasTipped;

        public bool HasTipped => _hasTipped;

        public void Configure(Transform bottleVisual, CardboardWall3D cradle, CardboardWall3D sealedTargetWall, Material wetMaterial)
        {
            _bottleVisual = bottleVisual;
            _cradle = cradle;
            _sealedTargetWall = sealedTargetWall;
            _wetMaterial = wetMaterial;
        }

        private void Update()
        {
            if (!_hasTipped && _cradle != null && _cradle.IsBroken)
            {
                _hasTipped = true;
                StartCoroutine(TipAndSoak());
            }
        }

        private IEnumerator TipAndSoak()
        {
            GameManager.Instance?.NotifyCaption("[water splashes onto the sealed wall!]");

            if (_bottleVisual != null)
            {
                Quaternion start = _bottleVisual.localRotation;
                Quaternion end = start * Quaternion.Euler(0f, 0f, _tipAngle);
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * 2.2f;
                    _bottleVisual.localRotation = Quaternion.Slerp(start, end, t * t);
                    yield return null;
                }
            }

            if (_sealedTargetWall != null)
            {
                _sealedTargetWall.Configure(0.28f, unchewable: false);
                Renderer r = _sealedTargetWall.GetComponent<Renderer>();
                if (r != null && _wetMaterial != null)
                {
                    r.sharedMaterial = _wetMaterial;
                }
            }

            GameManager.Instance?.NotifyCaption("The cardboard is soaked! Chew right through!");
        }
    }
}

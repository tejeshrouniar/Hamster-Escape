using UnityEngine;
using UnityEngine.Rendering;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Updates a SortingGroup's sortingOrder based on world Y position so lower objects draw in front.
    /// </summary>
    [RequireComponent(typeof(SortingGroup))]
    public sealed class YSorter : MonoBehaviour
    {
        [SerializeField] private int _offset;
        [SerializeField] private float _precision = 10f;

        private SortingGroup _sortingGroup;

        private void Awake()
        {
            _sortingGroup = GetComponent<SortingGroup>();
        }

        private void LateUpdate()
        {
            if (_sortingGroup != null)
            {
                _sortingGroup.sortingOrder = Mathf.RoundToInt(-transform.position.y * _precision) + _offset;
            }
        }
    }
}

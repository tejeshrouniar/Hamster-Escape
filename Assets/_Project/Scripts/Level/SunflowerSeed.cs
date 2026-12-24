using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Collectible sunflower seed (3 per level).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class SunflowerSeed : MonoBehaviour
    {
        [SerializeField] private LevelController _levelController;
        [SerializeField] private float _bobAmplitude = 0.08f;
        [SerializeField] private float _bobSpeed = 3.2f;
        [SerializeField] private float _spinSpeed = 65f;

        private Vector3 _basePos;
        private bool _collected;

        private void Awake()
        {
            _basePos = transform.position;
        }

        public void SetController(LevelController controller)
        {
            _levelController = controller;
        }

        private void Update()
        {
            if (_collected)
            {
                return;
            }

            float yOffset = Mathf.Sin(Time.time * _bobSpeed) * _bobAmplitude;
            transform.position = new Vector3(_basePos.x, _basePos.y + yOffset, _basePos.z);
            transform.Rotate(0f, _spinSpeed * Time.deltaTime, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected)
            {
                return;
            }

            if (other.GetComponent<PlayerController>() != null)
            {
                _collected = true;
                if (_levelController != null)
                {
                    _levelController.CollectSeed();
                }

                gameObject.SetActive(false);
            }
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Smoothly rotates hinged diorama props (Wooden_Spoon_Bridge, Dictionary_Bridge,
    /// Switch_Cover_Flap, Wheel_Seesaw_Base, MouseTrap_Bar, Marker_Pen_Ramp) around their exact hinge pivot!
    /// </summary>
    public sealed class HingedTrapProp : MonoBehaviour
    {
        [SerializeField] private Vector3 _startLocalEuler;
        [SerializeField] private Vector3 _targetLocalEuler;
        [SerializeField] private float _duration = 0.55f;
        [SerializeField] private AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private GameObject[] _disableWhenDone;
        [SerializeField] private Collider _enableBridgeColliderOnDone;
        [SerializeField] private AudioClip _triggerClip;

        public UnityEvent OnHingeFinished = new UnityEvent();
        private bool _triggered;

        public bool IsTriggered => _triggered;

        public void Configure(
            Vector3 startLocalEuler, Vector3 targetLocalEuler, float duration = 0.55f,
            GameObject[] disableWhenDone = null, Collider enableBridgeCol = null, AudioClip triggerClip = null)
        {
            _startLocalEuler = startLocalEuler;
            _targetLocalEuler = targetLocalEuler;
            _duration = duration;
            _disableWhenDone = disableWhenDone;
            _enableBridgeColliderOnDone = enableBridgeCol;
            _triggerClip = triggerClip;
            transform.localRotation = Quaternion.Euler(_startLocalEuler);
            if (_enableBridgeColliderOnDone != null) _enableBridgeColliderOnDone.enabled = false;
        }

        private void Awake()
        {
            transform.localRotation = Quaternion.Euler(_startLocalEuler);
        }

        public void TriggerHinge()
        {
            if (_triggered) return;
            _triggered = true;
            if (_triggerClip != null) AudioSource.PlayClipAtPoint(_triggerClip, transform.position, 0.90f);
            StartCoroutine(AnimateHinge());
        }

        private IEnumerator AnimateHinge()
        {
            Quaternion a = Quaternion.Euler(_startLocalEuler);
            Quaternion b = Quaternion.Euler(_targetLocalEuler);
            float t = 0f;
            while (t < _duration)
            {
                t += Time.deltaTime;
                float u = _curve.Evaluate(Mathf.Clamp01(t / Mathf.Max(0.05f, _duration)));
                transform.localRotation = Quaternion.Slerp(a, b, u);
                yield return null;
            }

            transform.localRotation = b;
            if (_disableWhenDone != null)
            {
                for (int i = 0; i < _disableWhenDone.Length; i++)
                {
                    if (_disableWhenDone[i] != null) _disableWhenDone[i].SetActive(false);
                }
            }

            if (_enableBridgeColliderOnDone != null) _enableBridgeColliderOnDone.enabled = true;
            OnHingeFinished?.Invoke();
        }
    }
}

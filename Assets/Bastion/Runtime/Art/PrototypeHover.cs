using UnityEngine;

namespace Bastion.Runtime.Art
{
    public sealed class PrototypeHover : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float amplitude = 0.12f;
        [SerializeField, Min(0f)] private float frequency = 1.4f;

        private Vector3 _origin;

        private void OnEnable()
        {
            _origin = transform.localPosition;
        }

        private void Update()
        {
            transform.localPosition = _origin + Vector3.up * (Mathf.Sin(Time.time * frequency) * amplitude);
        }

        private void OnDisable()
        {
            transform.localPosition = _origin;
        }
    }
}

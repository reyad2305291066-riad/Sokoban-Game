using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Gentle ambient drift & float for low-poly clouds surrounding the sunlit puzzle island.
    /// </summary>
    public class CloudDrift : MonoBehaviour
    {
        public float bobAmplitude = 0.14f;
        public float bobSpeed = 0.55f;
        public float driftAmplitude = 0.35f;
        public float driftSpeed = 0.22f;
        public float phaseOffset;

        private Vector3 _anchor;

        private void Start()
        {
            _anchor = transform.position;
        }

        public void SetAnchor(Vector3 pos, float phase)
        {
            _anchor = pos;
            phaseOffset = phase;
            transform.position = pos;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float y = Mathf.Sin(t * bobSpeed + phaseOffset) * bobAmplitude;
            float x = Mathf.Cos(t * driftSpeed + phaseOffset * 1.3f) * driftAmplitude;
            transform.position = _anchor + new Vector3(x, y, -x * 0.4f);
        }
    }
}

using UnityEngine;

namespace ShiftPrototype
{
    [RequireComponent(typeof(Camera))]
    public class ShiftCamera : MonoBehaviour
    {
        public Transform target;
        public float followSpeed = 8f;
        Vector3 Destination => new Vector3(target.position.x + 2f, 3.2f, -10f);

        private Camera cam;
        // follow position without shake
        private Vector3 basePosition;
        private float baseSize;
        private float shakeStrength, shakeDuration, shakeStart = -10f;
        float punchAmount, punchDuration, punchStart = -10f;

        void Awake()
        {
            cam = GetComponent<Camera>();
            basePosition = transform.position;
            baseSize = cam.orthographicSize;
        }

        public void Snap()
        {
            if (target == null) return;
            basePosition = Destination;
            transform.position = basePosition;
        }
        
        // uses unscaled time, so it keeps the speed during slow-mo
        public void Shake(float strength, float duration)
        {
            shakeStrength = strength;
            shakeDuration = duration;
            shakeStart = Time.unscaledTime;
        }
        
        // uses unscaled time, so it keeps the speed during slow-mo
        public void Punch(float amount, float duration)
        {
            punchAmount = amount;
            punchDuration = duration;
            punchStart = Time.unscaledTime;
        }
        void LateUpdate()
        {
            if (target != null)
                basePosition = Vector3.Lerp(transform.position, Destination, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));

            Vector3 offset = Vector3.zero;
            float shakeTime = Time.unscaledTime - shakeStart;
            if (shakeTime < shakeDuration)
            {
                float fade = 1f - shakeTime / shakeDuration;
                offset = (Vector3)(Random.insideUnitCircle * shakeStrength * fade * fade);
            }
            transform.position = basePosition + offset;

            if (cam.orthographic)
            {
                float punchTime = Time.unscaledTime - punchStart;
                float kick = punchTime < punchDuration ? 1f - punchTime / punchDuration : 0f;
                cam.orthographicSize = baseSize - punchAmount * kick * kick;
            }
            
        }
        public void SetEra(bool ruins)
        {
            GetComponent<Camera>().backgroundColor = ruins ? new Color(0.06f, 0.15f, 0.13f) : new Color(0.08f, 0.10f, 0.17f);
        }
    }
}

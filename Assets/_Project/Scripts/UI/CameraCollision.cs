using UnityEngine;

namespace StealthGame
{
    public class CameraCollision : MonoBehaviour
    {
        public Transform pivot;
        public Vector3 defaultLocalPosition = new Vector3(0f, 0.7f, -4f);
        public float probeRadius = 0.25f;
        public LayerMask collisionMask = ~0;
        public float buffer = 0.2f;
        public float minDistance = 0.6f;
        public float smooth = 20f;

        private Vector3 currentLocal;

        private void Awake()
        {
            currentLocal = defaultLocalPosition;
        }

        private void LateUpdate()
        {
            if (pivot == null) return;

            Vector3 desiredWorld = pivot.TransformPoint(defaultLocalPosition);
            Vector3 from = pivot.position;
            Vector3 dir = desiredWorld - from;
            float maxDist = dir.magnitude;
            if (maxDist < 0.001f) return;
            Vector3 ndir = dir / maxDist;

            Vector3 targetLocal;
            if (Physics.SphereCast(from, probeRadius, ndir, out RaycastHit hit, maxDist, collisionMask, QueryTriggerInteraction.Ignore))
            {
                float safeDist = Mathf.Max(minDistance, hit.distance - buffer);
                Vector3 safeWorld = from + ndir * safeDist;
                targetLocal = pivot.InverseTransformPoint(safeWorld);
            }
            else
            {
                targetLocal = defaultLocalPosition;
            }

            currentLocal = Vector3.Lerp(currentLocal, targetLocal, Time.deltaTime * smooth);
            transform.localPosition = currentLocal;
        }
    }
}

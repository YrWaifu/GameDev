using UnityEngine;

namespace StealthGame
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float followLerp = 14f;

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.Lerp(transform.position, target.position, Time.deltaTime * followLerp);
        }
    }
}

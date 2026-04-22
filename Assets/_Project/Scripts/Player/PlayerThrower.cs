using UnityEngine;

namespace StealthGame
{
    public class PlayerThrower : MonoBehaviour
    {
        [Header("Hold Placement")]
        public Camera playerCamera;
        public Vector3 holdOffset = new Vector3(0.35f, -0.25f, 0.7f);

        private ThrowableObject held;

        private void Awake()
        {
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        }

        private void LateUpdate()
        {
            if (held == null || playerCamera == null) return;
            Vector3 camPos = playerCamera.transform.position;
            Vector3 targetPos = camPos +
                                playerCamera.transform.right * holdOffset.x +
                                playerCamera.transform.up * holdOffset.y +
                                playerCamera.transform.forward * holdOffset.z;
            held.transform.position = Vector3.Lerp(held.transform.position, targetPos, Time.deltaTime * 22f);
            held.transform.rotation = Quaternion.Slerp(held.transform.rotation, playerCamera.transform.rotation, Time.deltaTime * 22f);
        }

        public void Hold(ThrowableObject obj)
        {
            held = obj;
        }

        public void Release()
        {
            held = null;
        }
    }
}

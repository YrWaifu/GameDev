using System.Collections;
using UnityEngine;

namespace StealthGame
{
    public class DoorController : MonoBehaviour, IInteractable, IPoweredSystem
    {
        [Header("Animation")]
        public Vector3 openOffset = new Vector3(0f, 3.3f, 0f);
        public float moveSpeed = 4f;

        [Header("State")]
        public bool startLocked = false;
        public bool isLocked;
        public bool isOpen;

        [Header("Noise")]
        public float openNoise = 10f;

        private NoiseEmitter emitter;
        private Vector3 closedPos;
        private Vector3 openPos;
        private Coroutine anim;

        public string SystemName => "Door";
        public bool IsPowered => isOpen;

        private void Awake()
        {
            closedPos = transform.position;
            openPos = closedPos + openOffset;
            isLocked = startLocked;
            emitter = GetComponent<NoiseEmitter>();
            if (emitter == null) emitter = gameObject.AddComponent<NoiseEmitter>();
        }

        public void Power(bool on)
        {
            if (on && !isOpen) SetOpen(true);
            else if (!on && isOpen) SetOpen(false);
        }

        public void Interact(GameObject player)
        {
            if (isLocked) return;
            SetOpen(!isOpen);
        }

        public string GetPrompt() => isLocked ? "LOCKED" : (isOpen ? "E - CLOSE DOOR" : "E - OPEN DOOR");

        public bool CanInteract(GameObject player) => !isLocked;

        public void SetLocked(bool locked)
        {
            isLocked = locked;
        }

        public void SetOpen(bool open)
        {
            isOpen = open;
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(AnimateDoor(open ? openPos : closedPos));

            if (emitter != null) emitter.Emit(openNoise);
            if (GameSounds.Instance != null)
            {
                GameSounds.PlayAt(GameSounds.Instance.doorClip, transform.position, 0.8f);
            }
        }

        private IEnumerator AnimateDoor(Vector3 target)
        {
            while (Vector3.Distance(transform.position, target) > 0.01f)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
                yield return null;
            }
            transform.position = target;
        }
    }
}

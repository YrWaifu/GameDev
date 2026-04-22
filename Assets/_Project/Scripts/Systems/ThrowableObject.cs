using UnityEngine;

namespace StealthGame
{
    [RequireComponent(typeof(Rigidbody))]
    public class ThrowableObject : MonoBehaviour, IInteractable
    {
        [Header("Noise")]
        public float collisionNoise = 15f;
        public float minCollisionSpeed = 2f;
        public float collisionCooldown = 0.2f;

        [Header("Visual")]
        public Renderer mainRenderer;
        public Color highlightColor = new Color(1f, 1f, 0.4f);
        public Color normalEmission = new Color(0.15f, 0.15f, 0f);

        private Rigidbody rb;
        private Collider col;
        private NoiseEmitter emitter;
        private MaterialPropertyBlock mpb;
        private float lastCollisionTime;

        private bool isHeld;
        private PlayerInteractor holder;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            if (mainRenderer == null) mainRenderer = GetComponent<Renderer>();
            emitter = GetComponent<NoiseEmitter>();
            if (emitter == null) emitter = gameObject.AddComponent<NoiseEmitter>();
            mpb = new MaterialPropertyBlock();
            ApplyEmission(normalEmission);
        }

        public void SetHighlight(bool on)
        {
            if (isHeld) return;
            ApplyEmission(on ? highlightColor * 0.8f : normalEmission);
        }

        private void ApplyEmission(Color c)
        {
            if (mainRenderer == null) return;
            mainRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", c);
            mainRenderer.SetPropertyBlock(mpb);
        }

        public void OnPickedUp(PlayerInteractor player)
        {
            isHeld = true;
            holder = player;
            rb.isKinematic = true;
            rb.detectCollisions = false;
            if (col != null) col.enabled = false;
            ApplyEmission(highlightColor * 0.5f);
        }

        public void Throw(Vector3 releasePos, Vector3 force)
        {
            isHeld = false;
            holder = null;
            transform.position = releasePos;
            rb.isKinematic = false;
            rb.detectCollisions = true;
            if (col != null) col.enabled = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(force, ForceMode.VelocityChange);
            ApplyEmission(normalEmission);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (isHeld) return;
            if (Time.time - lastCollisionTime < collisionCooldown) return;
            if (collision.relativeVelocity.magnitude < minCollisionSpeed) return;

            lastCollisionTime = Time.time;

            if (NoiseSystem.Instance != null)
            {
                NoiseSystem.Instance.EmitNoise(transform.position, collisionNoise, gameObject, true);
            }
            if (GameSounds.Instance != null)
            {
                GameSounds.PlayAt(GameSounds.Instance.throwImpactClip, transform.position, 0.7f);
            }
        }

        public void Interact(GameObject player)
        {
            var interactor = player.GetComponent<PlayerInteractor>();
            if (interactor != null && interactor.HeldObject == null)
            {
                interactor.PickUp(this);
            }
        }

        public string GetPrompt() => isHeld ? "" : "E - PICK UP";

        public bool CanInteract(GameObject player)
        {
            if (isHeld) return false;
            var interactor = player.GetComponent<PlayerInteractor>();
            return interactor != null && interactor.HeldObject == null;
        }
    }
}

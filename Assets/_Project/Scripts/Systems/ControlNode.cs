using UnityEngine;

namespace StealthGame
{
    [RequireComponent(typeof(Collider))]
    public class ControlNode : MonoBehaviour, IInteractable
    {
        [Header("Visual")]
        public Renderer nodeRenderer;
        public Color inactiveColor = new Color(0.4f, 0.2f, 0f);
        public Color activeColor = new Color(1f, 0.4f, 0f);
        public Light nodeLight;

        private MaterialPropertyBlock mpb;
        private bool unlocked;
        private Collider col;

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (nodeRenderer == null) nodeRenderer = GetComponentInChildren<Renderer>();
            col = GetComponent<Collider>();
            col.isTrigger = true;
            ApplyColor(inactiveColor, 0f);
            if (nodeLight != null) nodeLight.enabled = false;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterControlNode(this);
                if (GameManager.Instance.PowerNodesActivated >= GameManager.Instance.RequiredPowerNodes)
                {
                    SetUnlocked(true);
                }
            }
        }

        public void SetUnlocked(bool on)
        {
            unlocked = on;
            ApplyColor(on ? activeColor : inactiveColor, on ? 1.5f : 0f);
            if (nodeLight != null) nodeLight.enabled = on;
        }

        public void Interact(GameObject player)
        {
            if (!unlocked) return;
            if (GameManager.Instance != null) GameManager.Instance.OnMissionComplete();
        }

        public string GetPrompt() => unlocked ? "E - ESCAPE" : "LOCKED";
        public bool CanInteract(GameObject player) => unlocked;

        private void OnTriggerEnter(Collider other)
        {
            if (!unlocked) return;
            if (other.CompareTag("Player"))
            {
                if (GameManager.Instance != null) GameManager.Instance.OnMissionComplete();
            }
        }

        private void ApplyColor(Color c, float emission)
        {
            if (nodeRenderer == null) return;
            nodeRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_EmissionColor", c * emission);
            nodeRenderer.SetPropertyBlock(mpb);
        }
    }
}

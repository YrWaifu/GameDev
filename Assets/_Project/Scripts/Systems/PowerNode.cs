using UnityEngine;

namespace StealthGame
{
    public class PowerNode : MonoBehaviour, IInteractable
    {
        [Header("Config")]
        public float activationTime = 2f;
        public float interactRange = 2.5f;

        [Header("Visual")]
        public Renderer nodeRenderer;
        public Color inactiveColor = new Color(0.27f, 0.27f, 0.27f);
        public Color activeColor = new Color(0f, 1f, 0.27f);
        public Light nodeLight;

        [Header("Audio")]
        public AudioSource nodeAudio;

        public bool IsActivated { get; private set; }
        public float Progress { get; private set; }
        public bool PlayerActivating { get; private set; }

        private MaterialPropertyBlock mpb;
        private GameObject activatingPlayer;

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (nodeRenderer == null) nodeRenderer = GetComponentInChildren<Renderer>();
            ApplyColor(inactiveColor, 0f);
            if (nodeLight != null) nodeLight.enabled = false;
        }

        public void Interact(GameObject player)
        {
            if (IsActivated) return;
            PlayerActivating = true;
            activatingPlayer = player;
        }

        public string GetPrompt()
        {
            if (IsActivated) return "NODE ACTIVE";
            return PlayerActivating ? $"ACTIVATING... {Mathf.RoundToInt(Progress * 100f)}%" : "E - HOLD TO ACTIVATE";
        }

        public bool CanInteract(GameObject player) => !IsActivated;

        private void Update()
        {
            if (IsActivated) return;

            bool keyHeld = Input.GetKey(KeyCode.E);

            if (PlayerActivating && activatingPlayer != null)
            {
                float dist = Vector3.Distance(transform.position, activatingPlayer.transform.position);
                if (keyHeld && dist <= interactRange)
                {
                    Progress += Time.deltaTime / activationTime;
                    ApplyColor(Color.Lerp(inactiveColor, activeColor, Progress), Progress * 0.8f);
                    if (Progress >= 1f)
                    {
                        Activate();
                    }
                }
                else
                {
                    Progress = Mathf.Max(0f, Progress - Time.deltaTime * 0.6f);
                    if (Progress <= 0f) PlayerActivating = false;
                    ApplyColor(Color.Lerp(inactiveColor, activeColor, Progress), Progress * 0.8f);
                }
            }
        }

        private void Activate()
        {
            IsActivated = true;
            PlayerActivating = false;
            Progress = 1f;
            ApplyColor(activeColor, 1.2f);
            if (nodeLight != null)
            {
                nodeLight.enabled = true;
                nodeLight.color = activeColor;
                nodeLight.intensity = 2f;
            }
            if (GameSounds.Instance != null)
            {
                GameSounds.PlayAt(GameSounds.Instance.powerNodeHumClip, transform.position, 1f);
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReportPowerNodeActivated();
            }
        }

        private void ApplyColor(Color c, float emissionIntensity)
        {
            if (nodeRenderer == null) return;
            nodeRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_EmissionColor", c * emissionIntensity);
            nodeRenderer.SetPropertyBlock(mpb);
        }
    }
}

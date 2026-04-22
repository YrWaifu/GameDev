using UnityEngine;

namespace StealthGame
{
    public class DistractionSpeaker : MonoBehaviour
    {
        [Header("Config")]
        public float duration = 15f;
        public float noiseIntensity = 40f;
        public float emitInterval = 0.25f;
        public float attractRange = 60f;

        [Header("Visual")]
        public Renderer bodyRenderer;
        public Light glowLight;
        public Color idleColor = new Color(0.4f, 0.4f, 0.4f);
        public Color activeColor = new Color(1f, 0.35f, 0.1f);

        [Header("Audio")]
        public AudioSource audioSource;

        private bool active;
        private float timeLeft;
        private float emitTimer;
        private MaterialPropertyBlock mpb;

        public bool IsActive => active;
        public float TimeLeft => timeLeft;
        public float Duration => duration;

        public static DistractionSpeaker ActiveInstance { get; private set; }

        private void OnDestroy()
        {
            if (ActiveInstance == this) ActiveInstance = null;
        }

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
            if (glowLight == null) glowLight = GetComponentInChildren<Light>();
            if (glowLight != null) glowLight.enabled = false;
            ApplyColor(idleColor, 0f);
        }

        public void Activate()
        {
            if (ActiveInstance != null && ActiveInstance != this)
            {
                ActiveInstance.Deactivate();
            }
            active = true;
            timeLeft = duration;
            emitTimer = 0f;
            ActiveInstance = this;
            if (glowLight != null) glowLight.enabled = true;
            ApplyColor(activeColor, 2f);
            if (audioSource != null)
            {
                audioSource.loop = true;
                audioSource.spatialBlend = 1f;
                audioSource.volume = 1f;
                if (audioSource.clip == null && GameSounds.Instance != null)
                {
                    audioSource.clip = GameSounds.Instance.alertRisingClip;
                }
                if (!audioSource.isPlaying) audioSource.Play();
            }

            LockNearbyDrones();
        }

        public void Deactivate()
        {
            active = false;
            timeLeft = 0f;
            if (ActiveInstance == this) ActiveInstance = null;
            if (glowLight != null) glowLight.enabled = false;
            ApplyColor(idleColor, 0f);
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
        }

        private void Update()
        {
            if (!active) return;

            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                Deactivate();
                return;
            }

            emitTimer -= Time.deltaTime;
            if (emitTimer <= 0f)
            {
                emitTimer = emitInterval;
                LockNearbyDrones();
            }
        }

        private void LockNearbyDrones()
        {
            var drones = Object.FindObjectsByType<DroneAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var d in drones)
            {
                if (d == null) continue;
                float dist = Vector3.Distance(d.transform.position, transform.position);
                if (dist > attractRange) continue;
                d.ForceInvestigate(transform.position, emitInterval * 4f);
            }
        }

        private void ApplyColor(Color c, float emission)
        {
            if (bodyRenderer == null) return;
            bodyRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_EmissionColor", c * emission);
            bodyRenderer.SetPropertyBlock(mpb);
        }
    }
}

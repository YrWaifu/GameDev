using UnityEngine;

namespace StealthGame
{
    [RequireComponent(typeof(Collider))]
    public class DeployableTrap : MonoBehaviour
    {
        [Header("Config")]
        public float stunDuration = 5f;
        public float armingTime = 0.3f;

        [Header("Visual")]
        public Renderer trapRenderer;
        public Light glowLight;
        public Color armedColor = new Color(1f, 0.15f, 0.1f);
        public Color hiddenColor = new Color(0.15f, 0.05f, 0.05f);

        private bool armed;
        private float armingTimer;
        private float pulseTime;
        private Collider col;
        private MaterialPropertyBlock mpb;

        public bool IsArmed => armed;

        private void Awake()
        {
            col = GetComponent<Collider>();
            col.isTrigger = true;
            mpb = new MaterialPropertyBlock();
            if (trapRenderer == null) trapRenderer = GetComponent<Renderer>();
            armed = false;
            armingTimer = 0f;
            ApplyColor(hiddenColor);
        }

        private void Update()
        {
            if (!armed && armingTimer > 0f)
            {
                armingTimer -= Time.deltaTime;
                if (armingTimer <= 0f)
                {
                    armed = true;
                    ApplyColor(armedColor);
                    if (glowLight != null) glowLight.enabled = true;
                }
            }

            if (armed && trapRenderer != null && trapRenderer.enabled)
            {
                pulseTime += Time.deltaTime;
                float pulse = 0.5f + 0.5f * Mathf.Sin(pulseTime * 6f);
                Color c = armedColor * (0.8f + 0.6f * pulse);
                trapRenderer.GetPropertyBlock(mpb);
                mpb.SetColor("_Color", c);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_EmissionColor", armedColor * (1.2f + 1.2f * pulse));
                trapRenderer.SetPropertyBlock(mpb);
                if (glowLight != null) glowLight.intensity = 1.5f + 2f * pulse;
            }
        }

        public void DeployAt(Vector3 worldPos)
        {
            transform.SetParent(null, true);

            if (!gameObject.activeSelf) gameObject.SetActive(true);

            if (col == null) col = GetComponent<Collider>();
            if (col != null) { col.isTrigger = true; col.enabled = true; }

            if (trapRenderer == null) trapRenderer = GetComponent<Renderer>();
            if (trapRenderer != null) { trapRenderer.enabled = true; trapRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

            if (mpb == null) mpb = new MaterialPropertyBlock();

            transform.position = new Vector3(worldPos.x, 0.15f, worldPos.z);
            transform.rotation = Quaternion.identity;
            transform.localScale = new Vector3(2.2f, 0.25f, 2.2f);

            armed = false;
            armingTimer = armingTime;
            pulseTime = 0f;
            ApplyColor(armedColor * 0.8f);
            if (glowLight != null) { glowLight.enabled = true; glowLight.intensity = 3f; }

            Debug.Log($"[DeployableTrap] Deployed '{name}' pos={transform.position} scale={transform.localScale} rendEnabled={trapRenderer?.enabled} colEnabled={col?.enabled} activeInHierarchy={gameObject.activeInHierarchy} parent={(transform.parent!=null?transform.parent.name:"(none)")}");
        }

        public void Hide()
        {
            armed = false;
            armingTimer = 0f;
            pulseTime = 0f;
            ApplyColor(hiddenColor);
            if (col != null) col.enabled = false;
            if (trapRenderer != null) trapRenderer.enabled = false;
            if (glowLight != null) glowLight.enabled = false;
        }

        private void OnTriggerEnter(Collider other) => TryCatch(other);
        private void OnTriggerStay(Collider other) => TryCatch(other);

        private void TryCatch(Collider other)
        {
            if (!armed) return;
            var drone = other.GetComponentInParent<DroneAI>();
            if (drone == null) return;
            drone.Stun(stunDuration);
            Hide();
        }

        private void ApplyColor(Color c)
        {
            if (trapRenderer == null) return;
            trapRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_EmissionColor", c * (armed ? 1.5f : 0.3f));
            trapRenderer.SetPropertyBlock(mpb);
        }
    }
}

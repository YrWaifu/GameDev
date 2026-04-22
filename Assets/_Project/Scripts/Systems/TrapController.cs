using UnityEngine;

namespace StealthGame
{
    [RequireComponent(typeof(Collider))]
    public class TrapController : MonoBehaviour, IPoweredSystem
    {
        [Header("Config")]
        public float stunDuration = 5f;
        public float cooldown = 2f;

        [Header("Visual")]
        public Renderer trapRenderer;
        public Color activeColor = new Color(1f, 0.1f, 0.1f);
        public Color inactiveColor = new Color(0.25f, 0.05f, 0.05f);

        private bool isActive;
        private float lastTriggerTime = -999f;
        private Collider col;
        private MaterialPropertyBlock mpb;

        public string SystemName => "Trap";
        public bool IsPowered => isActive;

        private void Awake()
        {
            col = GetComponent<Collider>();
            col.isTrigger = true;
            mpb = new MaterialPropertyBlock();
            if (trapRenderer == null) trapRenderer = GetComponent<Renderer>();
            ApplyColor(inactiveColor);
        }

        public void Power(bool on)
        {
            isActive = on;
            ApplyColor(on ? activeColor : inactiveColor);
        }

        private void ApplyColor(Color c)
        {
            if (trapRenderer == null) return;
            trapRenderer.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", c);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_EmissionColor", c * (isActive ? 1.2f : 0.2f));
            trapRenderer.SetPropertyBlock(mpb);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isActive) return;
            if (Time.time - lastTriggerTime < cooldown) return;

            var drone = other.GetComponentInParent<DroneAI>();
            if (drone != null)
            {
                lastTriggerTime = Time.time;
                drone.Stun(stunDuration);
            }
        }
    }
}

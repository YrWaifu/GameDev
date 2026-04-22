using System.Collections.Generic;
using UnityEngine;

namespace StealthGame
{
    public class LightController : MonoBehaviour, IPoweredSystem
    {
        [Header("Lights")]
        public Light[] lights;

        [Header("State")]
        public bool startOn = true;

        private bool isOn;

        public string SystemName => "Lights";
        public bool IsPowered => isOn;

        private static readonly List<LightController> All = new List<LightController>();

        private void Awake()
        {
            if (lights == null || lights.Length == 0) lights = GetComponentsInChildren<Light>();
            SetLightsEnabled(startOn);
        }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            RefreshGlobalLightLevel();
        }

        private void OnDisable()
        {
            All.Remove(this);
            RefreshGlobalLightLevel();
        }

        public void Power(bool on)
        {
            SetLightsEnabled(on);
        }

        public void Toggle()
        {
            if (StationSystemManager.Instance != null) StationSystemManager.Instance.Toggle(this);
            else SetLightsEnabled(!isOn);
        }

        public void SetLightsEnabled(bool on)
        {
            isOn = on;
            if (lights != null)
            {
                foreach (var l in lights)
                {
                    if (l != null) l.enabled = on;
                }
            }
            RefreshGlobalLightLevel();
        }

        private static void RefreshGlobalLightLevel()
        {
            if (All.Count == 0)
            {
                NoiseSystem.GlobalLightLevel = 1f;
                return;
            }
            int onCount = 0;
            foreach (var lc in All) if (lc.isOn) onCount++;
            NoiseSystem.GlobalLightLevel = (float)onCount / All.Count;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace StealthGame
{
    public interface INoiseListener
    {
        void OnHearNoise(SoundEvent ev, float perceivedIntensity);
        Vector3 GetListenerPosition();
        float GetHearingRange();
    }

    [DefaultExecutionOrder(-200)]
    public class NoiseSystem : MonoBehaviour
    {
        public static NoiseSystem Instance { get; private set; }

        private readonly List<INoiseListener> listeners = new List<INoiseListener>();
        private readonly List<SoundEvent> debugEvents = new List<SoundEvent>();
        private readonly List<float> debugEventTimes = new List<float>();

        [Header("Physics")]
        public LayerMask wallMask = ~0;
        public float wallAttenuation = 0.4f;

        public static float GlobalLightLevel = 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Register(INoiseListener listener)
        {
            if (!listeners.Contains(listener)) listeners.Add(listener);
        }

        public void Unregister(INoiseListener listener)
        {
            listeners.Remove(listener);
        }

        public void EmitNoise(Vector3 position, float intensity, GameObject source)
        {
            EmitNoise(position, intensity, source, false);
        }

        public void EmitNoise(Vector3 position, float intensity, GameObject source, bool isDecoy)
        {
            if (intensity <= 0f) return;

            var ev = new SoundEvent(position, intensity, source, isDecoy);
            debugEvents.Add(ev);
            debugEventTimes.Add(Time.time);

            for (int i = listeners.Count - 1; i >= 0; i--)
            {
                var l = listeners[i];
                if (l == null)
                {
                    listeners.RemoveAt(i);
                    continue;
                }

                Vector3 listenerPos = l.GetListenerPosition();
                float range = l.GetHearingRange();
                float distance = Vector3.Distance(position, listenerPos);

                float perceived = intensity;

                Vector3 dir = listenerPos - position;
                float rayLen = dir.magnitude;
                if (rayLen > 0.05f)
                {
                    Ray ray = new Ray(position, dir.normalized);
                    if (Physics.Raycast(ray, out RaycastHit hit, rayLen - 0.1f, wallMask, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider != null && !hit.collider.gameObject.Equals(source))
                        {
                            if (hit.collider.GetComponentInParent<INoiseListener>() == null)
                            {
                                perceived *= wallAttenuation;
                            }
                        }
                    }
                }

                if (distance > range) continue;

                float distanceAttenuation = Mathf.Clamp01(1f - (distance / range));
                float finalIntensity = perceived * distanceAttenuation;

                if (finalIntensity > 0.05f)
                {
                    l.OnHearNoise(ev, finalIntensity);
                }
            }
        }

        private void Update()
        {
            for (int i = debugEvents.Count - 1; i >= 0; i--)
            {
                if (Time.time - debugEventTimes[i] > 0.5f)
                {
                    debugEvents.RemoveAt(i);
                    debugEventTimes.RemoveAt(i);
                }
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.25f);
            foreach (var ev in debugEvents)
            {
                Gizmos.DrawWireSphere(ev.position, ev.radius);
            }
        }
    }
}

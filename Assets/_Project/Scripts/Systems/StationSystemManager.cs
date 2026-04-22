using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace StealthGame
{
    public interface IPoweredSystem
    {
        string SystemName { get; }
        bool IsPowered { get; }
        void Power(bool on);
    }

    public class StationSystemManager : MonoBehaviour
    {
        public static StationSystemManager Instance { get; private set; }

        [Header("Config")]
        public int maxActiveSystems = 2;

        private readonly List<IPoweredSystem> activeOrder = new List<IPoweredSystem>();

        public UnityEvent OnSystemsChanged = new UnityEvent();

        public int ActiveCount => activeOrder.Count;
        public int MaxActive => maxActiveSystems;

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

        public bool RequestActivate(IPoweredSystem system)
        {
            if (system == null) return false;
            if (activeOrder.Contains(system)) return true;

            if (activeOrder.Count >= maxActiveSystems)
            {
                var oldest = activeOrder[0];
                activeOrder.RemoveAt(0);
                oldest.Power(false);
            }
            activeOrder.Add(system);
            system.Power(true);
            OnSystemsChanged.Invoke();
            return true;
        }

        public void Deactivate(IPoweredSystem system)
        {
            if (system == null) return;
            if (activeOrder.Remove(system))
            {
                system.Power(false);
                OnSystemsChanged.Invoke();
            }
        }

        public void Toggle(IPoweredSystem system)
        {
            if (system == null) return;
            if (activeOrder.Contains(system)) Deactivate(system);
            else RequestActivate(system);
        }
    }
}

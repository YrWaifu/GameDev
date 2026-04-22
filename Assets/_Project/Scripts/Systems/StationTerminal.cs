using UnityEngine;

namespace StealthGame
{
    public class StationTerminal : MonoBehaviour, IInteractable
    {
        [Header("Trap Deployment")]
        public DeployableTrap trap;
        public Vector3 trapRoomMin;
        public Vector3 trapRoomMax;
        public float trapRoomEdgeBuffer = 1.5f;

        [Header("Decoy Speaker")]
        public DistractionSpeaker decoy;

        [Header("Locked Doors to Unlock")]
        public DoorController[] doorsToUnlock;

        [Header("Noise")]
        public float interactNoise = 5f;

        private NoiseEmitter emitter;

        public bool HasTrap => trap != null;
        public bool HasDecoy => decoy != null;
        public bool HasUnlock => doorsToUnlock != null && doorsToUnlock.Length > 0;

        private void Awake()
        {
            emitter = GetComponent<NoiseEmitter>();
            if (emitter == null) emitter = gameObject.AddComponent<NoiseEmitter>();
        }

        public void Interact(GameObject player)
        {
            if (emitter != null) emitter.Emit(interactNoise);
            if (GameSounds.Instance != null) GameSounds.PlayAt(GameSounds.Instance.terminalClip, transform.position, 0.6f);

            if (UI.TerminalUI.Instance != null)
            {
                UI.TerminalUI.Instance.Open(this);
            }
        }

        public string GetPrompt() => "E - USE TERMINAL";

        public bool CanInteract(GameObject player) => true;

        public void DeployTrap()
        {
            if (trap == null)
            {
                Debug.LogWarning($"[StationTerminal] '{name}' has no trap assigned!");
                return;
            }

            Vector3 pos;
            bool boundsValid = (trapRoomMax.x - trapRoomMin.x) > 1f && (trapRoomMax.z - trapRoomMin.z) > 1f;
            if (boundsValid)
            {
                float x = Random.Range(trapRoomMin.x + trapRoomEdgeBuffer, trapRoomMax.x - trapRoomEdgeBuffer);
                float z = Random.Range(trapRoomMin.z + trapRoomEdgeBuffer, trapRoomMax.z - trapRoomEdgeBuffer);
                pos = new Vector3(x, 0.15f, z);
            }
            else
            {
                Vector2 rnd = Random.insideUnitCircle * 2f;
                pos = new Vector3(transform.position.x + rnd.x, 0.15f, transform.position.z + rnd.y);
            }

            trap.DeployAt(pos);
        }

        public void ActivateDecoy()
        {
            if (decoy == null) return;
            if (!decoy.IsActive) decoy.Activate();
        }

        public void UnlockDoors()
        {
            if (doorsToUnlock == null) return;
            foreach (var d in doorsToUnlock)
            {
                if (d != null) d.SetLocked(false);
            }
        }
    }
}

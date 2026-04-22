using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace StealthGame.UI
{
    public class GameHUD : MonoBehaviour
    {
        public static GameHUD Instance { get; private set; }

        [Header("Alert bar")]
        public Slider alertSlider;
        public Image alertFill;
        public Text alertLabel;

        [Header("Counters")]
        public Text nodesText;
        public Text systemsText;

        [Header("Hints")]
        public Text interactHint;
        public Text noiseIndicator;

        [Header("Decoy Timer")]
        public Text decoyTimer;

        [Header("End Screens")]
        public GameObject missionCompletePanel;
        public GameObject gameOverPanel;

        private PlayerMotor playerMotor;
        private PlayerInteractor playerInteractor;
        private DroneAI[] drones;

        private float alertPulseTimer;
        private float hintFade = 1f;

        private void Awake()
        {
            Instance = this;
            if (missionCompletePanel != null) missionCompletePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            RefreshReferences();
        }

        public void RefreshReferences()
        {
            var playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO != null)
            {
                playerMotor = playerGO.GetComponent<PlayerMotor>();
                playerInteractor = playerGO.GetComponent<PlayerInteractor>();
            }
            drones = Object.FindObjectsByType<DroneAI>(FindObjectsInactive.Exclude);
        }

        private void Update()
        {
            UpdateAlert();
            UpdateCounters();
            UpdateInteractHint();
            UpdateNoiseIndicator();
            UpdateDecoyTimer();
        }

        private void UpdateDecoyTimer()
        {
            if (decoyTimer == null) return;
            var d = DistractionSpeaker.ActiveInstance;
            if (d != null && d.IsActive)
            {
                decoyTimer.gameObject.SetActive(true);
                decoyTimer.text = $"DECOY ACTIVE: {d.TimeLeft:F1}s";
                float t = Mathf.Clamp01(d.TimeLeft / Mathf.Max(0.01f, d.Duration));
                decoyTimer.color = Color.Lerp(new Color(1f, 0.4f, 0.1f), new Color(1f, 0.85f, 0.3f), t);
            }
            else
            {
                decoyTimer.gameObject.SetActive(false);
            }
        }

        private void UpdateAlert()
        {
            if (drones == null || drones.Length == 0) { drones = Object.FindObjectsByType<DroneAI>(FindObjectsInactive.Exclude); }
            float maxAlert = 0f;
            if (drones != null)
            {
                foreach (var d in drones)
                {
                    if (d == null) continue;
                    if (d.IsDecoyed) continue;
                    if (d.Alert > maxAlert) maxAlert = d.Alert;
                }
            }

            if (alertSlider != null)
            {
                alertSlider.value = maxAlert / 100f;
            }

            Color color;
            if (maxAlert < 40f) color = new Color(0.2f, 1f, 0.2f);
            else if (maxAlert < 70f) color = new Color(1f, 0.85f, 0.1f);
            else
            {
                color = new Color(1f, 0.15f, 0.15f);
                if (maxAlert >= 100f)
                {
                    alertPulseTimer += Time.unscaledDeltaTime * 8f;
                    color.a = 0.5f + 0.5f * Mathf.Sin(alertPulseTimer);
                }
            }

            if (alertFill != null) alertFill.color = color;
            if (alertLabel != null) alertLabel.text = $"THREAT LEVEL: {Mathf.RoundToInt(maxAlert)}%";
        }

        private void UpdateCounters()
        {
            int nodes = GameManager.Instance != null ? GameManager.Instance.PowerNodesActivated : 0;
            int req = GameManager.Instance != null ? GameManager.Instance.RequiredPowerNodes : 2;
            if (nodesText != null) nodesText.text = $"NODES: {nodes}/{req}";

            int sys = StationSystemManager.Instance != null ? StationSystemManager.Instance.ActiveCount : 0;
            int maxSys = StationSystemManager.Instance != null ? StationSystemManager.Instance.MaxActive : 2;
            if (systemsText != null) systemsText.text = $"SYSTEMS: {sys}/{maxSys}";
        }

        private void UpdateInteractHint()
        {
            if (interactHint == null) return;
            if (playerInteractor == null)
            {
                interactHint.color = new Color(1f, 1f, 1f, 0f);
                return;
            }
            if (playerInteractor.CurrentInteractable != null)
            {
                string prompt = playerInteractor.CurrentInteractable.GetPrompt();
                interactHint.text = string.IsNullOrEmpty(prompt) ? "E - INTERACT" : prompt;
                hintFade = Mathf.MoveTowards(hintFade, 1f, Time.deltaTime * 6f);
            }
            else
            {
                hintFade = Mathf.MoveTowards(hintFade, 0f, Time.deltaTime * 4f);
            }
            var c = interactHint.color;
            c.a = hintFade;
            interactHint.color = c;
        }

        private void UpdateNoiseIndicator()
        {
            if (noiseIndicator == null || playerMotor == null) return;
            string label;
            Color color;
            if (!playerMotor.IsMoving) { label = "SILENT"; color = new Color(0.4f, 1f, 0.4f); }
            else if (playerMotor.CurrentMode == MovementMode.Crouch) { label = "CROUCHING"; color = new Color(0.4f, 1f, 0.6f); }
            else if (playerMotor.CurrentMode == MovementMode.Run) { label = "RUNNING"; color = new Color(1f, 0.3f, 0.3f); }
            else { label = "WALKING"; color = new Color(1f, 0.9f, 0.3f); }
            noiseIndicator.text = label;
            noiseIndicator.color = color;
        }

        public void ShowMissionComplete()
        {
            if (missionCompletePanel != null) missionCompletePanel.SetActive(true);
        }

        public void ShowGameOver()
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
        }

        public void RestartScene()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null) GameManager.Instance.Restart();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}

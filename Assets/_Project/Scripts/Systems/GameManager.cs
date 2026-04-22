using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StealthGame
{
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public int PowerNodesActivated { get; private set; }
        public int RequiredPowerNodes = 2;

        public bool MissionComplete { get; private set; }
        public bool GameOver { get; private set; }

        private readonly List<ControlNode> controlNodes = new List<ControlNode>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                Restart();
            }
        }

        public void RegisterControlNode(ControlNode node)
        {
            if (node != null && !controlNodes.Contains(node)) controlNodes.Add(node);
        }

        public void ReportPowerNodeActivated()
        {
            PowerNodesActivated++;
            if (PowerNodesActivated >= RequiredPowerNodes)
            {
                foreach (var n in controlNodes) if (n != null) n.SetUnlocked(true);
            }
        }

        public void OnMissionComplete()
        {
            if (MissionComplete || GameOver) return;
            MissionComplete = true;
            Time.timeScale = 0f;
            if (GameSounds.Instance != null) GameSounds.Instance.Play2D(GameSounds.Instance.missionCompleteClip, 1f);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (UI.GameHUD.Instance != null) UI.GameHUD.Instance.ShowMissionComplete();
        }

        public void OnGameOver()
        {
            if (MissionComplete || GameOver) return;
            GameOver = true;
            Time.timeScale = 0f;
            if (GameSounds.Instance != null) GameSounds.Instance.Play2D(GameSounds.Instance.gameOverClip, 1f);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (UI.GameHUD.Instance != null) UI.GameHUD.Instance.ShowGameOver();
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            var name = SceneManager.GetActiveScene().name;
            SceneManager.LoadScene(name);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace StealthGame.UI
{
    public class TerminalUI : MonoBehaviour
    {
        public static TerminalUI Instance { get; private set; }
        public static bool IsOpen { get; private set; }

        public GameObject panel;
        public Text titleText;
        public Button deployTrapButton;
        public Button activateDecoyButton;
        public Button unlockButton;
        public Button closeButton;

        private StationTerminal current;

        private void Awake()
        {
            Instance = this;
            if (panel != null) panel.SetActive(false);

            if (deployTrapButton != null) deployTrapButton.onClick.AddListener(OnDeployTrap);
            if (activateDecoyButton != null) activateDecoyButton.onClick.AddListener(OnActivateDecoy);
            if (unlockButton != null) unlockButton.onClick.AddListener(OnUnlock);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        private void OnDestroy()
        {
            if (Instance == this) { Instance = null; IsOpen = false; }
        }

        public void Open(StationTerminal terminal)
        {
            current = terminal;
            if (panel != null) panel.SetActive(true);
            Refresh();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsOpen = true;
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
            current = null;
            IsOpen = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (current == null) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
        }

        private void Refresh()
        {
            if (current == null) return;
            if (titleText != null) titleText.text = "STATION TERMINAL";

            bool deployed = current.HasTrap && current.trap.IsArmed;
            SetButton(deployTrapButton, current.HasTrap, current.HasTrap ? (deployed ? "REDEPLOY TRAP" : "DEPLOY TRAP") : "NO TRAP");
            if (deployTrapButton != null) deployTrapButton.interactable = current.HasTrap;

            bool decoyReady = current.HasDecoy && !current.decoy.IsActive;
            SetButton(activateDecoyButton, current.HasDecoy, current.HasDecoy ? (decoyReady ? "ACTIVATE DECOY" : "DECOY ACTIVE") : "NO DECOY");
            if (activateDecoyButton != null) activateDecoyButton.interactable = decoyReady;

            SetButton(unlockButton, current.HasUnlock, "UNLOCK DOOR");
        }

        private static void SetButton(Button b, bool visible, string label)
        {
            if (b == null) return;
            b.gameObject.SetActive(visible);
            var txt = b.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = label;
                txt.color = b.interactable ? new Color(0.2f, 1f, 1f) : new Color(0.5f, 0.5f, 0.5f);
            }
        }

        private void OnDeployTrap()
        {
            if (current == null) return;
            current.DeployTrap();
            Refresh();
        }

        private void OnActivateDecoy()
        {
            if (current == null) return;
            current.ActivateDecoy();
            Refresh();
        }

        private void OnUnlock()
        {
            if (current == null) return;
            current.UnlockDoors();
            Refresh();
        }
    }
}

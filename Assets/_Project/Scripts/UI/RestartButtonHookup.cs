using UnityEngine;
using UnityEngine.UI;

namespace StealthGame.UI
{
    public class RestartButtonHookup : MonoBehaviour
    {
        public Button button;

        private void Start()
        {
            if (button != null)
            {
                button.onClick.AddListener(OnClicked);
            }
        }

        private void OnClicked()
        {
            if (GameHUD.Instance != null) GameHUD.Instance.RestartScene();
        }
    }
}

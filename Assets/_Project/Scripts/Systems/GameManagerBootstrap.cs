using UnityEngine;

namespace StealthGame
{
    public class GameManagerBootstrap : MonoBehaviour
    {
        public ControlNode controlNode;

        private void Start()
        {
            if (GameManager.Instance != null && controlNode != null)
            {
                GameManager.Instance.RegisterControlNode(controlNode);
            }
        }
    }
}

using UnityEngine;

namespace StealthGame
{
    public class NoiseEmitter : MonoBehaviour
    {
        public void Emit(float intensity)
        {
            if (NoiseSystem.Instance != null)
            {
                NoiseSystem.Instance.EmitNoise(transform.position, intensity, gameObject);
            }
        }

        public void EmitAt(Vector3 position, float intensity)
        {
            if (NoiseSystem.Instance != null)
            {
                NoiseSystem.Instance.EmitNoise(position, intensity, gameObject);
            }
        }
    }
}

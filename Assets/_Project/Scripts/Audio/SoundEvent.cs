using UnityEngine;

namespace StealthGame
{
    public struct SoundEvent
    {
        public Vector3 position;
        public float intensity;
        public float radius;
        public GameObject source;
        public bool isDecoy;

        public SoundEvent(Vector3 position, float intensity, GameObject source)
        {
            this.position = position;
            this.intensity = intensity;
            this.radius = intensity;
            this.source = source;
            this.isDecoy = false;
        }

        public SoundEvent(Vector3 position, float intensity, GameObject source, bool isDecoy)
        {
            this.position = position;
            this.intensity = intensity;
            this.radius = intensity;
            this.source = source;
            this.isDecoy = isDecoy;
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ScrollerAssignment
{
    /// <summary>Gentle candle flicker for a lantern's light and glow sprite.</summary>
    public sealed class LanternFlicker2D : MonoBehaviour
    {
        public Light2D lamp;
        public SpriteRenderer glow;
        public float baseIntensity = .9f;
        public float amount = .18f;
        public float speed = 3.2f;
        public float phase;
        void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * speed + phase, phase * 3.1f) - .5f;
            if (lamp) lamp.intensity = baseIntensity * (1f + n * amount * 2f);
            if (glow) { var c = glow.color; c.a = .75f + n * .35f; glow.color = c; }
        }
    }
}

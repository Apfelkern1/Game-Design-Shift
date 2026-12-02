using UnityEngine;

namespace ShiftPrototype
{
    // Short effect for the era swap
    public class ShiftSwapEffect : MonoBehaviour
    {
        public ShiftCamera cameraRig;

        [Header("Slow-Mo")] public bool slowMo = true;
        [Range(0.05f, 1f)] public float slowScale = 0.2f;
        [Min(0)] public float slowHold = 0.05f; // seconds in slow-mo
        [Min(0.01f)] public float slowRecover = 0.2f; // seconds for going back to normal speed

        [Header("Flash und Wisch")] 
        public Color factoryColor = new Color(0.32f, 0.68f, 0.94f);
        public Color ruinsColor = new Color(0.35f, 1f, 0.7f);
        public Color blockedColor = new Color(1f, 0.2f, 0.2f);
        [Min(0.05f)] public float duration = 0.4f;
        [Range(0f, 1f)] public float flashAlpha = 0.5f;
        [Min(0)] public int glitchBars = 8;

        [Header("Kamera")] 
        [Min(0)] public float shakeStrength = 0.22f;
        [Min(0.01f)] public float shakeDuration = 0.25f;
        [Min(0)] public float zoomPunch = 0.4f;

        private float startTime = -10f, length = 0.4f, flashStrength = 1f;
        private float slowStart = -10f;
        private Color color;
        private bool toRuins, wipe, slowActive;
        
        // swap to the other era worked
        public void Play(bool intoRuins)
        {
            toRuins = intoRuins;
            color = intoRuins ? ruinsColor : factoryColor;
            startTime = Time.unscaledTime;
            length = duration;
            flashStrength = 1f;
            wipe = true;
            if (slowMo)
            {
                slowStart = Time.unscaledTime;
                slowActive = true;
            }
            if (cameraRig != null)
            {
                cameraRig.Shake(shakeStrength, shakeDuration);
                cameraRig.Punch(zoomPunch, shakeDuration * 1.4f);
            }
        }
        
        // swap was blocked by a wall: weaker red flash, small shake, no slow-mo
        public void PlayBlocked()
        {
            toRuins = false;
            color = blockedColor;
            startTime = Time.unscaledTime;
            length = duration * 0.5f;
            flashStrength = 0.6f;
            wipe = false;
            if (cameraRig != null) cameraRig.Shake(shakeStrength * 0.4f, shakeDuration * 0.5f);
        }

        void Update()
        {
            if (!slowActive) return;
            float t = Time.unscaledTime - slowStart;
            float scale;
            if (t < slowHold) scale = slowScale;
            else if (t < slowHold + slowRecover)
            {
                float k = (t - slowHold) / slowRecover;
                scale = Mathf.Lerp(slowScale, 1f, k * k * (3f - 2f * k));
            }
            else
            {
                scale = 1f;
                slowActive = false;
            }
            Time.timeScale = scale;
        }

        void OnDisable()
        {
            slowActive = false;
            Time.timeScale = 1f;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = Time.unscaledTime - startTime;
            if (t < 0f || t > length) return;
            float k = t / length;
            float fade = (1f - k) * (1f - k);
            float width = Screen.width, height = Screen.height;
            Texture2D tex = Texture2D.whiteTexture;
            Color previous = GUI.color;
            GUI.depth = -100; 
            
            // full screen flash
            GUI.color = WithAlpha(color, flashAlpha * flashStrength * fade);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), tex);
            
            // wipe line with a trail, runs in the direction of the swap
            if (wipe)
            {
                float p = Mathf.Clamp01(t / (length * 0.6f));
                p = 1f - (1f - p) * (1f - p);
                float lineX = (toRuins ? p : 1f - p) * width;
                float trail = width * 0.25f;
                GUI.color = WithAlpha(color, 0.35f * (1f - k));
                GUI.DrawTexture(toRuins ? new Rect(lineX - trail, 0f, trail, height) : new Rect(lineX, 0f, trail, height), tex);
                GUI.color = WithAlpha(Color.white, 0.9f * (1f - k));
                GUI.DrawTexture(new Rect(lineX - 3f, 0f, 6f, height), tex);
            }
            
            // glitch bars, new positions roughly 30 times per second
            if (k < 0.6f)
            {
                int bars = wipe ? glitchBars : glitchBars / 3;
                int frame = (int)(t * 30f);
                float barFade = 1f - k / 0.6f;
                for (int i = 0; i < bars; i++)
                {
                    float barWidth = (0.25f + 0.75f * Hash(frame, i)) * width;
                    float barX = Hash(frame, i + 100) * (width - barWidth);
                    float barY = Hash(frame, i + 200) * height;
                    float barHeight = (0.01f + 0.05f * Hash(frame, i + 300)) * height;
                    GUI.color = WithAlpha(i % 2 == 0 ? color : Color.white, 0.4f * barFade);
                    GUI.DrawTexture(new Rect(barX, barY, barWidth, barHeight), tex);
                }
            }
            GUI.color = previous;
        }

        static Color WithAlpha(Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }
        
        // deterministic 0..1 value, so the effect doesn't touch the global Random state
        static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
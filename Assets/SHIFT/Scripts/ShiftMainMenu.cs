using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftPrototype
{
    public class ShiftMainMenu : MonoBehaviour
    {
        [Header("Spiel")] 
        public string gameScene = "SampleScene";
        public string title = "SHIFT";
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.5f;

        [Header("Titel")] 
        [Min(10)] public int titleSize = 150;
        [Min(0.5f)] public float titleStretch = 1.8f;
        [Range(-0.5f, 0.5f)] public float titleSkew = -0.2f;

        [Header("Hintergrund")] public int seed = 7;
        [Range(0.05f, 0.5f)] public float blendWidth = 0.35f;
        [Min(160)] public int textureWidth = 640;
        [Min(90)] public int textureHeight = 360;
        
        string[] GetLabels() => new string[]
        {
            ShiftGameState.HasSave ? "Fortsetzen" : "Spielen",
            "Neustart",
            "Beenden"
        };
        private static readonly Color FactoryAccent = new Color(0.32f, 0.68f, 0.94f);
        private static readonly Color RuinsAccent = new Color(0.3f, 1f, 0.7f);
        private const int GroundHeight = 28;
        private const float FadeIn = 0.7f, FadeOut = 0.4f;

        private Texture2D background;
        private GUIStyle titleStyle, subtitleStyle, buttonStyle;
        private int selected;
        private bool starting;
        private float startTime, loadTime;

        void Awake()
        {
            Time.timeScale = 1f;
            BuildBackground();
            if (music != null)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.clip = music;
                source.loop = true;
                source.volume = musicVolume;
                source.spatialBlend = 0f;
                source.Play();
            }
        }

        void Start()
        {
            startTime = Time.unscaledTime;
        }

        void OnDestroy()
        {
            if (background != null) Destroy(background);
        }

        void Update()
        {
            if (starting)
            {
                if (Time.unscaledTime >= loadTime) SceneManager.LoadScene(gameScene);
                return;
            }
            if (ShiftInput.CancelOrMenu && ShiftGameState.HasSave)
            {
                Activate(0);
                return;
            }
            string[] labels = GetLabels();
            selected = Mathf.Clamp(selected, 0, labels.Length - 1);
            if (ShiftInput.MenuUp) selected = (selected + labels.Length - 1) % labels.Length;
            if (ShiftInput.MenuDown) selected = (selected + 1) % labels.Length;
            if (ShiftInput.Confirm) Activate(selected);
        }

        void Activate(int index)
        {
            if (starting) return;
            if (index == 0)
            {
                starting = true;
                loadTime = Time.unscaledTime + FadeOut;
            }
            else if (index == 1)
            {
                ShiftGameState.Clear();
                starting = true;
                loadTime = Time.unscaledTime + FadeOut;
            }
            else
            {
                #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
                #else
                    Application.Quit();
                #endif
            }
        }

        // GUI
        void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = titleSize, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                wordWrap = false, clipping = TextClipping.Overflow
            };
            buttonStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
            };
        }

        void OnGUI()
        {
            Texture2D bgToDraw = (ShiftGameState.HasSave && ShiftGameState.Snapshot != null)
                ? ShiftGameState.Snapshot
                : background;
            if (bgToDraw == null) return;

            EnsureStyles();
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), bgToDraw, ScaleMode.StretchToFill);

            if (ShiftGameState.HasSave && ShiftGameState.Snapshot != null)
            {
                Color prevColor = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.45f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevColor;
            }

            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            DrawTitle();
            DrawButtons();
            DrawFade();
            GUI.matrix = previous;
        }

        void DrawTitle()
        {
            float t = Time.unscaledTime;
            // glitch every few seconds
            bool glitch = Mathf.Repeat(t, 3.5f) < 0.15f;
            float jitter = glitch ? (H((int)(t * 60f), 3) - 0.5f) * 30f : 0f;
            float split = glitch ? 12f : 5f;
            
            // limit the stretch so longer titles fit on the screen
            Vector2 size = titleStyle.CalcSize(new GUIContent(title));
            float stretch = Mathf.Min(titleStretch, 1100f / Mathf.Max(1f, size.x));

            Vector3 pivot = new Vector3(640f, 150f, 0f);
            Matrix4x4 shear = Matrix4x4.identity;
            shear.m00 = stretch;
            shear.m01 = titleSkew;
            Matrix4x4 baseMatrix = GUI.matrix;
            GUI.matrix = baseMatrix * Matrix4x4.Translate(pivot) * shear * Matrix4x4.Translate(-pivot);

            Rect r = new Rect(0, pivot.y - 100f, 1280f, 200f);
            TitleLayer(r, new Color(0f, 0f, 0f, 0.5f), 8f, 10f); // shadow
            TitleLayer(r, new Color(FactoryAccent.r, FactoryAccent.g, FactoryAccent.b, 0.9f), -split + jitter, 0f); // factory
            TitleLayer(r, new Color(RuinsAccent.r, RuinsAccent.g, RuinsAccent.b, 0.9f), split + jitter, 0f); // ruins
            TitleLayer(r, new Color(0.95f, 0.97f, 1f, 1f), jitter * 0.5f, 0f); // main

            GUI.matrix = baseMatrix;
        }

        void TitleLayer(Rect r, Color color, float dx, float dy)
        {
            titleStyle.normal.textColor = color;
            GUI.Label(new Rect(r.x + dx, r.y + dy, r.width, r.height), title, titleStyle);
        }

        void DrawButtons()
        {
            string[] labels = GetLabels();
            Event e = Event.current;
            float startY = labels.Length > 2 ? 390f : 420f;
            float spacing = labels.Length > 2 ? 76f : 78f;
            for (int i = 0; i < labels.Length; i++)
            {
                Rect r = new Rect(490f, startY + i * spacing, 300f, 62f);
                if (e.type == EventType.MouseMove && r.Contains(e.mousePosition)) selected = i;
                bool hot = selected == i;

                Color previous = GUI.color;
                GUI.color = hot ? new Color(1f, 1f, 1f, 0.22f) : new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                if (hot)
                {
                    GUI.color = i == 0 ? FactoryAccent : RuinsAccent;
                    GUI.DrawTexture(new Rect(r.x, r.y, 6f, r.height), Texture2D.whiteTexture);
                }
                GUI.color = previous;

                buttonStyle.normal.textColor = hot ? Color.white : new Color(1f, 1f, 1f, 0.7f);
                GUI.Label(r, labels[i], buttonStyle);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Activate(i);
            }
        }

        void DrawFade()
        {
            float alpha = starting
                ? Mathf.Clamp01(1f - (loadTime - Time.unscaledTime) / FadeOut)
                : 1f - Mathf.Clamp01((Time.unscaledTime - startTime) / FadeIn);
            if (alpha <= 0f) return;
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
            GUI.color = previous;
        }
        
        // Deterministic pseudo-random number generator
        static float Hash01(int a, int b, int seed)
        {
            unchecked
            {
                uint hash = (uint)(a * 374761393 + (b + seed * 7919) * 668265263 + 1274126177);
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                hash ^= hash >> 16;
                return (hash & 0xFFFFFF) / (float)0x1000000;
            }
        }

        // Background
        void BuildBackground()
        {
            int w = textureWidth, h = textureHeight;
            int mid = w / 2;
            int[] top = new int[w];      // building height in the factory (left)
            int[] ruinTop = new int[w];  // building height in the ruins (right)
            var rnd = new System.Random(seed);

            // Generate factory buildings on the left side
            int x = 0;
            while (x < mid)
            {
                int bw = rnd.Next(35, 75);
                int bh = rnd.Next(h * 30 / 100, h * 55 / 100);
                for (int i = 0; i < bw && x + i < mid; i++)
                {
                    top[x + i] = bh;
                }
                x += bw;
            }

            // Generate ruins buildings on the right side
            x = mid;
            while (x < w)
            {
                int bw = rnd.Next(35, 75);
                int bh = rnd.Next(h * 30 / 100, h * 55 / 100);
                for (int i = 0; i < bw && x + i < w; i++)
                {
                    ruinTop[x + i] = Mathf.Max(GroundHeight + 10, bh - (int)(Hash01((x + i) / 10, 11, seed) * 30f));
                }
                x += bw;
            }

            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int px = 0; px < w; px++)
                {
                    Color c = px < mid
                        ? FactoryPixel(px, y, h, top)
                        : RuinsPixel(px, y, w, h, ruinTop);

                    // Clean vertical shift seam in the center
                    if (px == mid - 1 || px == mid)
                    {
                        c = Color.Lerp(c, px == mid - 1 ? FactoryAccent : RuinsAccent, 0.4f);
                    }

                    // vignette
                    float nx = (px / (float)w - 0.5f) * 2f, ny = (y / (float)h - 0.5f) * 2f;
                    float vignette = 1f - 0.25f * (nx * nx * 0.6f + ny * ny * 0.4f);
                    pixels[y * w + px] = new Color(c.r * vignette, c.g * vignette, c.b * vignette, 1f);
                }
            }

            background = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            background.SetPixels(pixels);
            background.Apply();
        }

        Color FactoryPixel(int x, int y, int h, int[] top)
        {
            float v = y / (float)h;
            Color c = Color.Lerp(new Color(0.08f, 0.12f, 0.18f), new Color(0.02f, 0.03f, 0.06f), v);

            // Distant skyline silhouette
            if (y < FarSkyline(x, h))
            {
                c = new Color(0.05f, 0.07f, 0.11f, 1f);
            }

            // Foreground buildings
            if (y < top[x])
            {
                c = new Color(0.03f, 0.04f, 0.07f, 1f);
                if (y >= top[x] - 2)
                {
                    c = new Color(0.25f, 0.55f, 0.85f, 0.9f); // sleek blue neon roofline
                }
            }

            // Ground plane
            if (y < GroundHeight)
            {
                c = new Color(0.02f, 0.02f, 0.04f, 1f);
                if (y >= GroundHeight - 2)
                {
                    c = new Color(0.20f, 0.45f, 0.70f, 0.8f);
                }
            }
            return c;
        }

        Color RuinsPixel(int x, int y, int w, int h, int[] ruinTop)
        {
            float v = y / (float)h;
            // Clean gradient sky
            Color c = Color.Lerp(new Color(0.07f, 0.14f, 0.11f), new Color(0.02f, 0.04f, 0.04f), v);

            // Distant broken skyline silhouette
            int far = FarSkyline(x, h) - 15;
            if (y < far)
            {
                c = new Color(0.04f, 0.08f, 0.07f, 1f);
            }

            // Foreground ruined buildings
            int t = ruinTop[x];
            if (y < t)
            {
                c = new Color(0.025f, 0.045f, 0.04f, 1f);
                if (y >= t - 2)
                {
                    c = new Color(0.25f, 0.75f, 0.50f, 0.9f); 
                }
            }

            // Overgrown ground plane
            if (y < GroundHeight)
            {
                c = new Color(0.015f, 0.035f, 0.03f, 1f);
                if (y >= GroundHeight - 2)
                {
                    c = new Color(0.20f, 0.60f, 0.40f, 0.8f);
                }
            }
            return c;
        }

        static bool IsWindow(int x, int y)
        {
            return x % 8 >= 2 && x % 8 <= 5 && y % 12 >= 3 && y % 12 <= 7;
        }

        static int FarSkyline(int x, int h)
        {
            return (int)(h * 0.40f + 22f * Mathf.Sin(x * 0.021f) + 12f * Mathf.Sin(x * 0.083f + 1.3f));
        }
        
        static float Smooth(float a, float b, float value)
        {
            float t = Mathf.Clamp01((value - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // deterministic 0..1 
        float H(int a, int b)
        {
            unchecked
            {
                uint hash = (uint)(a * 374761393 + (b + seed * 7919) * 668265263 + 1274126177);
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                hash ^= hash >> 16;
                return (hash & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
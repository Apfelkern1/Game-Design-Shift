using System;
using UnityEngine;

namespace ShiftPrototype
{
    // Movement sounds: footsteps, jump, landing, dash and era swap.
    // Put it on the Player GameObject. It works without any assets: empty clip slots are filled
    // with small generated placeholder sounds. Drag your own clips into the slots to replace them.
    [RequireComponent(typeof(ShiftPlayer))]
    public class ShiftMovementAudio : MonoBehaviour
    {
        [Header("Eigene Clips (optional, leer = generierter Platzhalter)")]
        public AudioClip[] footsteps;
        public AudioClip jump;
        public AudioClip land;
        public AudioClip dash;
        public AudioClip swap; // one clip for both directions; empty = rising / falling placeholder

        [Header("Lautstärke")]
        [Range(0f, 1f)] public float footstepVolume = 0.5f;
        [Range(0f, 1f)] public float jumpVolume = 0.6f;
        [Range(0f, 1f)] public float landVolume = 0.8f;
        [Range(0f, 1f)] public float dashVolume = 0.6f;
        [Range(0f, 1f)] public float swapVolume = 0.7f;

        [Header("Laufen")]
        [Min(0.05f)] public float stepInterval = 0.3f;
        [Range(0f, 0.3f)] public float pitchVariation = 0.08f;

        const int SampleRate = 44100;

        ShiftPlayer player;
        AudioSource source;
        AudioClip swapToRuins, swapToFactory;
        float stepTimer, fallSpeed;
        bool wasGrounded, wasDashing, wasInRuins;
        int lastDeaths, lastRoom;

        void Awake()
        {
            player = GetComponent<ShiftPlayer>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // 2D sound

            if (footsteps == null || footsteps.Length == 0)
                footsteps = new[] { MakeStep(1), MakeStep(2), MakeStep(3) };
            if (jump == null) jump = MakeJump();
            if (land == null) land = MakeLand();
            if (dash == null) dash = MakeDash();
            if (swap != null) swapToRuins = swapToFactory = swap;
            else
            {
                swapToRuins = MakeSwap(true);
                swapToFactory = MakeSwap(false);
            }
        }

        void Start()
        {
            wasGrounded = player.Grounded;
            ReadWorld();
        }

        void Update()
        {
            bool grounded = player.Grounded;
            Vector2 v = player.Velocity;

            // Dash
            bool dashing = player.IsDashing;
            if (dashing && !wasDashing) Play(dash, dashVolume);
            wasDashing = dashing;

            // remember how fast the player fell, so hard landings are louder
            if (!grounded && !dashing) fallSpeed = Mathf.Max(fallSpeed, -v.y);

            // Jump: left the ground while moving upwards
            if (wasGrounded && !grounded && v.y > 0.1f && !dashing) Play(jump, jumpVolume);

            // Landing
            if (!wasGrounded && grounded)
            {
                if (fallSpeed > 1.5f) Play(land, landVolume * Mathf.Clamp(fallSpeed / 8f, 0.3f, 1f));
                stepTimer = stepInterval;
            }
            if (grounded) fallSpeed = 0f;

            // Footsteps while walking on the ground
            if (grounded && !dashing && Mathf.Abs(v.x) > 0.5f)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    Play(footsteps[UnityEngine.Random.Range(0, footsteps.Length)], footstepVolume);
                    stepTimer = stepInterval;
                }
            }
            else stepTimer = 0f; // first step plays immediately when starting to walk

            wasGrounded = grounded;
            CheckSwap();
        }

        // Era swap: the era also changes on respawn, restart or a new room, so only a real swap plays the sound
        void CheckSwap()
        {
            ShiftWorld world = player.world;
            if (world == null) return;
            bool otherReason = world.Deaths != lastDeaths || world.Room != lastRoom;
            bool justLoaded = Time.timeSinceLevelLoad < 0.5f; // a saved state may set the era right at the start
            if (!otherReason && !justLoaded && world.InRuins != wasInRuins)
                Play(world.InRuins ? swapToRuins : swapToFactory, swapVolume, false);
            ReadWorld();
        }

        void ReadWorld()
        {
            ShiftWorld world = player.world;
            if (world == null) return;
            wasInRuins = world.InRuins;
            lastDeaths = world.Deaths;
            lastRoom = world.Room;
        }

        void Play(AudioClip clip, float volume, bool varyPitch = true)
        {
            if (clip == null) return;
            source.pitch = varyPitch ? 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation) : 1f;
            source.PlayOneShot(clip, volume);
        }

        // ------------------------------------------------ generated placeholders

        // sample(t, p): t = time in seconds, p = progress 0..1
        static AudioClip MakeClip(string clipName, float seconds, Func<float, float, float> sample)
        {
            int count = (int)(SampleRate * seconds);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
                data[i] = Mathf.Clamp(sample(i / (float)SampleRate, i / (float)count), -1f, 1f);
            AudioClip clip = AudioClip.Create(clipName, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // short soft noise tick with a little low thump
        static AudioClip MakeStep(int seed)
        {
            var rnd = new System.Random(seed);
            float low = 0f;
            return MakeClip("step", 0.08f, (t, p) =>
            {
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                low += (noise - low) * 0.25f; // simple low-pass
                float env = Mathf.Exp(-p * 9f);
                return (low * 0.9f + Mathf.Sin(2f * Mathf.PI * (100f + seed * 12f) * t) * 0.3f) * env;
            });
        }

        // short rising tone
        static AudioClip MakeJump()
        {
            float phase = 0f;
            return MakeClip("jump", 0.14f, (t, p) =>
            {
                phase += 2f * Mathf.PI * Mathf.Lerp(260f, 520f, p) / SampleRate;
                float env = (1f - p) * (1f - p) * Mathf.Clamp01(p * 40f);
                return Mathf.Sin(phase) * env * 0.4f;
            });
        }

        // low thump with a bit of dust
        static AudioClip MakeLand()
        {
            var rnd = new System.Random(99);
            float low = 0f;
            return MakeClip("land", 0.16f, (t, p) =>
            {
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                low += (noise - low) * 0.2f;
                float thump = Mathf.Sin(2f * Mathf.PI * 85f * t) * Mathf.Exp(-p * 7f) * 0.8f;
                return thump + low * Mathf.Exp(-p * 14f) * 0.4f;
            });
        }

        // quick whoosh: noise that gets darker, plus a falling tone
        static AudioClip MakeDash()
        {
            var rnd = new System.Random(5);
            float low = 0f, phase = 0f;
            return MakeClip("dash", 0.2f, (t, p) =>
            {
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                low += (noise - low) * Mathf.Lerp(0.6f, 0.12f, p);
                phase += 2f * Mathf.PI * Mathf.Lerp(420f, 140f, p) / SampleRate;
                float env = Mathf.Clamp01(p * 25f) * Mathf.Exp(-p * 4.5f);
                return (low * 0.8f + Mathf.Sin(phase) * 0.25f) * env;
            });
        }

        // sweep with a shimmer: rising into the ruins, falling back into the factory
        static AudioClip MakeSwap(bool intoRuins)
        {
            var rnd = new System.Random(intoRuins ? 11 : 12);
            float phase = 0f, low = 0f;
            return MakeClip(intoRuins ? "swapRuins" : "swapFactory", 0.35f, (t, p) =>
            {
                float freq = intoRuins ? Mathf.Lerp(200f, 900f, p) : Mathf.Lerp(900f, 200f, p);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                low += (noise - low) * 0.35f;
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * p), 0.7f);
                float tone = Mathf.Sin(phase) + 0.5f * Mathf.Sin(phase * 1.5f);
                return (tone * 0.22f + low * 0.18f) * env;
            });
        }
    }
}

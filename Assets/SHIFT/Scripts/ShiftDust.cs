using System.Collections.Generic;
using UnityEngine;

namespace ShiftPrototype
{
    // Dust particles for jump, landing, wall slide and wall jump
    // Put it on the Player GameObject
    [RequireComponent(typeof(ShiftPlayer))]
    [DefaultExecutionOrder(100)] // runs after ShiftPlayer, so the velocity it just set can be read
    public class ShiftDust : MonoBehaviour
    {
        [Header("Aussehen")]
        public Color factoryColor = new Color(0.75f, 0.79f, 0.88f, 0.85f);
        public Color ruinsColor = new Color(0.62f, 0.85f, 0.6f, 0.85f);
        [Min(0.01f)] public float particleSize = 0.18f;
        [Min(0.05f)] public float lifetime = 0.4f;

        [Header("Menge (0 = aus)")]
        [Min(0)] public int jumpAmount = 6;
        [Min(0)] public int landAmount = 14; // at full fall speed
        [Min(0)] public int wallJumpAmount = 8;
        [Min(0)] public float slideInterval = 0.05f; // seconds between two particles while sliding

        const float MinLandSpeed = 3f;

        ShiftPlayer player;
        ParticleSystem dust;
        Material material;
        readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(8);
        bool wasGrounded;
        float lastVelocityY, fallSpeed, slideTimer;
        Vector2 lastCenter;

        void Awake()
        {
            player = GetComponent<ShiftPlayer>();
            CreateParticleSystem();
        }

        void Start()
        {
            lastCenter = player.BodyCollider.bounds.center;

            // draw just above the character
            SpriteRenderer character = GetComponentInChildren<SpriteRenderer>();
            if (character == null) return;
            ParticleSystemRenderer dustRenderer = dust.GetComponent<ParticleSystemRenderer>();
            dustRenderer.sortingLayerID = character.sortingLayerID;
            dustRenderer.sortingOrder = character.sortingOrder + 1;
        }

        void FixedUpdate()
        {
            Bounds body = player.BodyCollider.bounds;
            Vector2 velocity = player.Velocity;
            bool grounded = player.Grounded;
            bool dashing = player.IsDashing;

            // respawn or room change: forget how fast the player was falling
            if (((Vector2)body.center - lastCenter).sqrMagnitude > 4f) fallSpeed = 0f;
            lastCenter = body.center;

            // landing (also after a downward dash)
            if (dashing && velocity.y > -1f) fallSpeed = 0f;
            if (!grounded) fallSpeed = velocity.y > 0f ? 0f : Mathf.Max(fallSpeed, -velocity.y); // rising resets it
            else
            {
                if (!wasGrounded && fallSpeed > MinLandSpeed)
                    Land(body, Mathf.InverseLerp(MinLandSpeed, player.maxFallSpeed, fallSpeed));
                fallSpeed = 0f;
            }

            int wall = grounded || dashing ? 0 : WallSide(body);

            // jump: upward speed rises abruptly within one physics step (also coyote and buffered jumps)
            if (!dashing && velocity.y > 1f && velocity.y - lastVelocityY > 3f)
            {
                if (!wasGrounded && wall != 0 && velocity.x * wall < 0f) WallJump(body, wall);
                else Jump(body);
            }

            // wall slide: pressing towards the wall and sinking slowly
            bool sliding = wall != 0 && ShiftInput.Move.x * wall > 0f
                && velocity.y < -0.1f && velocity.y >= -player.wallSlideSpeed - 0.05f;
            if (sliding && slideInterval > 0f)
            {
                slideTimer -= Time.fixedDeltaTime;
                if (slideTimer <= 0f)
                {
                    Slide(body, wall);
                    slideTimer = slideInterval;
                }
            }
            else slideTimer = slideInterval;

            wasGrounded = grounded;
            lastVelocityY = velocity.y;
        }

        // Effects

        void Jump(Bounds body)
        {
            for (int i = 0; i < jumpAmount; i++)
                Emit(new Vector2(Random.Range(body.min.x, body.max.x), body.min.y + particleSize * 0.5f),
                    new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(0.2f, 1.2f)));
        }

        // strength 0..1: higher falls give more and faster dust
        void Land(Bounds body, float strength)
        {
            int count = Mathf.RoundToInt(landAmount * Mathf.Lerp(0.35f, 1f, strength));
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f; // spreads to both sides
                float x = body.center.x + side * Random.Range(0.1f, 0.5f) * body.size.x;
                float speed = Random.Range(1f, 3.5f) * Mathf.Lerp(0.6f, 1f, strength);
                Emit(new Vector2(x, body.min.y + particleSize * 0.5f),
                    new Vector2(side * speed, Random.Range(0.2f, 1f)));
            }
        }

        // wall: +1 = wall on the right, -1 = wall on the left
        void WallJump(Bounds body, int wall)
        {
            for (int i = 0; i < wallJumpAmount; i++)
                Emit(new Vector2(WallX(body, wall), body.center.y + Random.Range(-0.45f, 0.2f) * body.size.y),
                    new Vector2(-wall * Random.Range(1f, 3f), Random.Range(-1.5f, 1f)));
        }

        void Slide(Bounds body, int wall)
        {
            Emit(new Vector2(WallX(body, wall), body.min.y + Random.Range(0f, 0.35f) * body.size.y),
                new Vector2(-wall * Random.Range(0.2f, 0.8f), Random.Range(0.3f, 1.2f)));
        }

        float WallX(Bounds body, int wall)
        {
            return (wall > 0 ? body.max.x : body.min.x) - wall * particleSize * 0.4f;
        }

        // Helpers

        int WallSide(Bounds body)
        {
            bool right = Touches(body, Vector2.right);
            bool left = Touches(body, Vector2.left);
            if (right && left) return ShiftInput.Move.x < 0f ? -1 : 1;
            return right ? 1 : left ? -1 : 0;
        }

        bool Touches(Bounds body, Vector2 direction)
        {
            ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(player.solidLayers);
            Vector2 size = (Vector2)body.size - Vector2.one * 0.02f;
            Physics2D.BoxCast(body.center, size, 0f, direction, filter, hits, player.wallCheckDistance);
            foreach (RaycastHit2D hit in hits)
                if (hit.collider.attachedRigidbody != player.BodyCollider.attachedRigidbody
                    && Vector2.Dot(hit.normal, -direction) > 0.7f) return true;
            return false;
        }

        void Emit(Vector2 position, Vector2 velocity)
        {
            bool ruins = player.world != null && player.world.InRuins;
            var particle = new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, transform.position.z - 0.01f),
                velocity = velocity,
                startSize = particleSize * Random.Range(0.6f, 1.2f),
                startLifetime = lifetime * Random.Range(0.7f, 1.2f),
                startColor = ruins ? ruinsColor : factoryColor
            };
            dust.Emit(particle, 1);
        }

        // one particle system for all effects, created by code
        void CreateParticleSystem()
        {
            // not a child of the player: dust stays where it was created
            dust = new GameObject("PlayerDust").AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = dust.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = 300;
            main.gravityModifier = 0.15f;

            var emission = dust.emission;
            emission.enabled = false; // particles only come from Emit()
            var shape = dust.shape;
            shape.enabled = false;

            // shrink to zero, so no particle just pops away
            var sizeOverLifetime = dust.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            material = new Material(Shader.Find("Sprites/Default")); // no texture: flat squares like the level
            ParticleSystemRenderer dustRenderer = dust.GetComponent<ParticleSystemRenderer>();
            dustRenderer.sharedMaterial = material;
            dustRenderer.sortingOrder = 1;

            dust.Play();
        }

        void OnDestroy()
        {
            if (dust != null) Destroy(dust.gameObject);
            if (material != null) Destroy(material);
        }
    }
}
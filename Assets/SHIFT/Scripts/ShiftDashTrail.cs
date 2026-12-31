using System.Collections.Generic;
using UnityEngine;

namespace ShiftPrototype
{
    // Fading afterimages while dashing
    // Put it on the Player GameObject
    [RequireComponent(typeof(ShiftPlayer))]
    public class ShiftDashTrail : MonoBehaviour
    {
        [Min(0.01f)] public float spawnInterval = 0.035f;
        [Min(0.05f)] public float lifetime = 0.25f;
        public Color tint = new Color(0.35f, 0.85f, 1f, 0.6f);
        public Material ghostMaterial; // optional, empty = same material as the character

        class Ghost
        {
            public SpriteRenderer renderer;
            public float age;
        }

        ShiftPlayer player;
        readonly List<Ghost> ghosts = new List<Ghost>(); 
        readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
        float timer;

        void Awake() { player = GetComponent<ShiftPlayer>(); }

        // an Animator has already set the current frame
        void LateUpdate()
        {
            Fade();
            if (player.IsDashing)
            {
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    Spawn();
                    timer = spawnInterval;
                }
            }
            else timer = 0f; // first ghost appears right at the start of a dash
        }

        void Spawn()
        {
            GetComponentsInChildren(false, parts);
            if (parts.Count == 0) return;

            int lowest = int.MaxValue, highest = int.MinValue;
            foreach (SpriteRenderer part in parts)
            {
                lowest = Mathf.Min(lowest, part.sortingOrder);
                highest = Mathf.Max(highest, part.sortingOrder);
            }
            // all ghost parts go just behind the character, in the same order among each other
            int orderOffset = highest - lowest + 1;

            foreach (SpriteRenderer part in parts)
            {
                if (!part.enabled || part.sprite == null) continue;
                Ghost ghost = GetFreeGhost();
                SpriteRenderer copy = ghost.renderer;

                copy.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
                copy.transform.localScale = part.transform.lossyScale;
                copy.sprite = part.sprite;
                copy.flipX = part.flipX;
                copy.flipY = part.flipY;
                copy.drawMode = part.drawMode;
                if (part.drawMode != SpriteDrawMode.Simple) copy.size = part.size;
                copy.sortingLayerID = part.sortingLayerID;
                copy.sortingOrder = part.sortingOrder - orderOffset;
                copy.sharedMaterial = ghostMaterial != null ? ghostMaterial : part.sharedMaterial;
                copy.color = tint;
                copy.enabled = true;
                ghost.age = 0f;
            }
        }

        Ghost GetFreeGhost()
        {
            foreach (Ghost ghost in ghosts)
                if (!ghost.renderer.enabled) return ghost;

            // not a child of the player, so the ghost stays where it was created
            var created = new Ghost { renderer = new GameObject("DashGhost").AddComponent<SpriteRenderer>() };
            created.renderer.enabled = false;
            ghosts.Add(created);
            return created;
        }

        void Fade()
        {
            foreach (Ghost ghost in ghosts)
            {
                if (!ghost.renderer.enabled) continue;
                ghost.age += Time.deltaTime; // scaled time: the trail also slows down during slow-mo
                float rest = 1f - ghost.age / lifetime;
                if (rest <= 0f)
                {
                    ghost.renderer.enabled = false;
                    continue;
                }
                Color color = tint;
                color.a = tint.a * rest;
                ghost.renderer.color = color;
            }
        }

        void OnDisable()
        {
            foreach (Ghost ghost in ghosts)
                if (ghost.renderer != null) ghost.renderer.enabled = false;
        }

        void OnDestroy()
        {
            foreach (Ghost ghost in ghosts)
                if (ghost.renderer != null) Destroy(ghost.renderer.gameObject);
        }
    }
}

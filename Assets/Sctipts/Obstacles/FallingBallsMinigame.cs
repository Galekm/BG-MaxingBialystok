using System.Collections.Generic;
using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class FallingBallsMinigame : MinigameBase
    {
        [Min(.1f)] public float duration = 15, interval = .3f, fallSpeed = 4.5f, immunity = 1;
        [Min(0)] public float startDelay = 2;
        const float Width = 8, Height = 5, Half = .16f, Radius = .14f;
        [System.Serializable]
        public class Plate
        {
            public Texture2D texture;
            public float kilograms;
            [Range(0, .49f)] public float padding;

            public float HitRadius => Radius * Mathf.Lerp(.75f, 1.5f, Mathf.InverseLerp(2.5f, 25f, kilograms));

            // Exclude the transparent border so the visible edge matches the collision radius.
            public Rect UV => new Rect(padding, padding, 1 - 2 * padding, 1 - 2 * padding);
        }

        public Plate[] plates;
        struct Drop
        {
            public Plate plate;
            public Vector2 position;
        }
        readonly List<Drop> drops = new List<Drop>();
        public override Vector2 ArenaSize => new Vector2(Width * 60, Height * 60);
        public override string Controls => "A / D lub ← / →";
        Vector2 player;
        double remaining;
        float total, shield, spawn, pace;
        System.Random random;


        protected override void Setup(int level)
        {
            random = new System.Random();
            drops.Clear();
            player = new Vector2(Width / 2, Height - .4f);
            remaining = total = Mathf.Max(1, duration);
            shield = spawn = 0;
            pace = 1 + .2f * (level - 1);
        }

        public override bool? Tick(float seconds, Vector2 movement)
        {
            // Small steps keep collisions reliable during frame drops.
            double end = System.Math.Max(0, remaining - seconds);
            while (remaining > end && Lives > 0)
            {
                double next = System.Math.Max(end, remaining - 1.0 / 120);
                float dt = (float)(remaining - next);
                remaining = next;
                shield -= dt;
                float horizontal = Mathf.Clamp(movement.x, -1f, 1f);
                player.x = Mathf.Clamp(player.x + horizontal * Speed * dt, Half, Width - Half);
                double activeTime = total - remaining - startDelay;
                if (activeTime <= 0) continue;
                dt = Mathf.Min(dt, (float)activeTime);
                float rate = pace * (1 + .5f * (float)(activeTime / (total - startDelay)));
                spawn -= dt;
                if (spawn <= 0)
                {
                    Plate plate = plates[random.Next(plates.Length)];
                    float r = plate.HitRadius;
                    drops.Add(new Drop
                    {
                        plate = plate,
                        position = new Vector2(r + (float)random.NextDouble() * (Width - 2 * r), -r)
                    });
                    spawn += interval / rate;
                }
                for (int i = drops.Count - 1; i >= 0; i--)
                {
                    Drop drop = drops[i];
                    drop.position.y += dt * fallSpeed * rate;
                    drops[i] = drop;
                    Vector2 b = drop.position;
                    float radius = drop.plate.HitRadius;
                    float dx = Mathf.Max(0, Mathf.Abs(b.x - player.x) - Half);
                    float dy = Mathf.Max(0, Mathf.Abs(b.y - player.y) - Half);
                    if (shield <= 0 && dx * dx + dy * dy <= radius * radius)
                    {
                        Lives--;
                        shield = immunity;
                        drops.RemoveAt(i);
                    }
                    else if (b.y > Height + radius) drops.RemoveAt(i);
                }
            }
            if (Lives <= 0) return false;
            if (remaining <= 0) return true;
            return null;
        }

        public override void Draw(Rect arena, GUIStyle text)
        {
            GUI.Label(new Rect(arena.x, arena.y - 66, arena.width, 60),
                $"ŻYCIA  {Lives}      •      {System.Math.Ceiling(remaining)} s", text);
            float scale = arena.width / Width;
            Rect Box(Vector2 p, float r) => new Rect(arena.x + (p.x - r) * scale,
                arena.y + (p.y - r) * scale, 2 * r * scale, 2 * r * scale);
            GUI.BeginGroup(arena);
            arena.position = Vector2.zero;
            foreach (var drop in drops)
                GUI.DrawTextureWithTexCoords(Box(drop.position, drop.plate.HitRadius),
                    drop.plate.texture, drop.plate.UV, true);
            if (shield <= 0 || (int)(shield * 12) % 2 == 0)
                GUI.DrawTexture(Box(player, Half), Texture2D.whiteTexture);
            GUI.EndGroup();
        }
    }
}

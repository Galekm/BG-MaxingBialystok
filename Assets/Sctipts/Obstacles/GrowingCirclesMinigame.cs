using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class GrowingCirclesMinigame : MinigameBase
    {
        const float Width = 8, Height = 5, Half = .16f;
        const int Duration = 20;
        const float Lifetime = 3.5f;
        const float StartRadius = .24f;
        public override Vector2 ArenaSize => new Vector2(480, 300);

        struct Zone
        {
            public Vector2 center, offset;
            public int start;
            public bool touching;
        }

        Zone[] zones;
        Vector2 player;
        double elapsed;
        float maxRadius;
        Texture2D disk, ring;

        protected override void Setup(int level)
        {
            player = new Vector2(Width / 2, Height / 2);
            elapsed = 0;
            maxRadius = 1.45f + .15f * Mathf.Clamp(level - 1, 0, 4);
            var random = new System.Random();
            // The first warning starts at 1 s. The last circle activates at 19 s.
            zones = new Zone[Duration - 2];
            for (int i = 0; i < zones.Length; i++)
            {
                zones[i].start = i + 2;
                // Keep the offset inside the smallest final radius, even on level 1.
                double angle = random.NextDouble() * 2 * System.Math.PI;
                float distance = .45f + .70f * (float)random.NextDouble();
                zones[i].offset = distance * new Vector2((float)System.Math.Cos(angle),
                                                        (float)System.Math.Sin(angle));
            }
        }

        float Radius(double age) => Mathf.Lerp(StartRadius, maxRadius, (float)age / Lifetime);

        public override bool? Tick(float seconds, Vector2 movement)
        {
            double end = System.Math.Min(Duration, elapsed + seconds);
            Vector2 velocity = Vector2.ClampMagnitude(movement, 1) * Speed;
            while (elapsed < end && Lives > 0)
            {
                double next = System.Math.Min(end, elapsed + 1.0 / 120);
                player += velocity * (float)(next - elapsed);
                player.x = Mathf.Clamp(player.x, Half, Width - Half);
                player.y = Mathf.Clamp(player.y, Half, Height - Half);
                double previous = elapsed;
                elapsed = next;
                if (elapsed >= Duration) break;

                for (int i = 0; i < zones.Length; i++)
                {
                    ref Zone zone = ref zones[i];
                    // Lock the target when the warning appears so moving away is safe.
                    int warning = zone.start - 1;
                    if (previous < warning && elapsed >= warning)
                    {
                        Vector2 target = player + zone.offset;
                        zone.center = new Vector2(Mathf.Clamp(target.x, .42f, Width - .42f),
                                                  Mathf.Clamp(target.y, .42f, Height - .42f));
                    }
                    double age = elapsed - zone.start;
                    if (age < 0 || age >= Lifetime) continue;
                    float dx = Mathf.Max(0, Mathf.Abs(zone.center.x - player.x) - Half);
                    float dy = Mathf.Max(0, Mathf.Abs(zone.center.y - player.y) - Half);
                    float radius = Radius(age);
                    bool inside = dx * dx + dy * dy <= radius * radius;
                    // Count entry, not every frame of a continuous collision.
                    if (inside && !zone.touching)
                    {
                        Lives--;
                        if (Lives == 0) return false;
                    }
                    zone.touching = inside;
                }
            }
            if (Lives <= 0) return false;
            if (elapsed >= Duration) return true;
            return null;
        }

        static Texture2D MakeCircle(bool outline)
        {
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float d = new Vector2(x - 63.5f, y - 63.5f).magnitude;
                    float alpha = Mathf.Clamp01(64 - d);
                    if (outline) alpha *= Mathf.Clamp01(d - 55);
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            texture.Apply(false, true);
            return texture;
        }

        internal static readonly Color BombColor = new Color32(224, 120, 103, 255);

        public override void Draw(Rect arena, GUIStyle text)
        {
            if (!disk) disk = MakeCircle(false);
            if (!ring) ring = MakeCircle(true);
            GUI.Label(new Rect(arena.x, arena.y - 66, arena.width, 60),
                $"ŻYCIA  {Lives}      |      {System.Math.Ceiling(Duration - elapsed)} s", text);
            float scale = arena.width / Width;
            Rect Box(Vector2 p, float r) => new Rect((p.x-r)*scale, (p.y-r)*scale, 2*r*scale, 2*r*scale);
            GUI.BeginGroup(arena);
            Color previous = GUI.color;
            foreach (var zone in zones)
            {
                double age = elapsed - zone.start;
                if (age < -1 || age >= Lifetime) continue;
                if (age < 0)
                {
                    GUI.color = new Color(1, .12f, .12f);
                    GUI.DrawTexture(Box(zone.center, .42f), ring);
                    GUI.DrawTexture(Box(zone.center, .07f), disk);
                }
                else
                {
                    GUI.color = BombColor;
                    GUI.DrawTexture(Box(zone.center, Radius(age)), disk);
                }
            }
            GUI.color = Color.black;
            GUI.DrawTexture(Box(player, Half + .045f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(Box(player, Half), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.EndGroup();
        }

        void OnDestroy()
        {
            if (disk) Destroy(disk);
            if (ring) Destroy(ring);
        }
    }
}

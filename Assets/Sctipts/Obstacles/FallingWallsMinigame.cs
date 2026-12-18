using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class FallingWallsMinigame : MinigameBase
    {
        const float Width = 8, Height = 5, Half = .16f, PlayerY = Height - .4f;
        const float Gap = 1.4f, Thickness = .24f, FallSpeed = 2.3f;
        const double Duration = 20, Delay = 2, Interval = 2.2;
        // At base speed: 1.96 s of free movement between walls, 1.54 s to cross.
        const int Count = 8;
        readonly float[] gaps = new float[Count];
        double elapsed;
        float playerX;
        int lastHit;

        public override Vector2 ArenaSize => new Vector2(Width * 60, Height * 60);
        public override string Controls => "A / D lub ← / →";

        protected override void Setup(int level)
        {
            elapsed = 0;
            playerX = Width / 2;
            lastHit = -1;
            var random = new System.Random();
            for (int i = 0; i < Count; i++)
            {
                do
                {
                    gaps[i] = (float)random.NextDouble() * (Width - Gap);
                }
                while (i > 0 && Mathf.Abs(gaps[i] - gaps[i - 1]) < Gap);
            }
        }

        float Bottom(int i) => (float)(elapsed - Delay - i * Interval) * FallSpeed;

        public override bool? Tick(float seconds, Vector2 movement)
        {
            double end = System.Math.Min(Duration, elapsed + seconds);
            float velocity = Mathf.Clamp(movement.x, -1, 1) * Speed;
            while (elapsed < end && Lives > 0)
            {
                double dt = System.Math.Min(end - elapsed, 1.0 / 120);
                elapsed += dt;
                playerX = Mathf.Clamp(playerX + velocity * (float)dt, Half, Width - Half);
                for (int i = lastHit + 1; i < Count; i++)
                {
                    float bottom = Bottom(i);
                    if (bottom < PlayerY - Half) break;
                    if (bottom - Thickness > PlayerY + Half) continue;
                    if (playerX - Half < gaps[i] || playerX + Half > gaps[i] + Gap)
                    {
                        Lives--;
                        lastHit = i;
                        break;
                    }
                }
            }
            if (Lives <= 0) return false;
            if (elapsed >= Duration) return true;
            return null;
        }

        public override void Draw(Rect arena, GUIStyle text)
        {
            GUI.Label(new Rect(arena.x, arena.y - 66, arena.width, 60),
                $"ŻYCIA  {Lives}      •      {System.Math.Ceiling(Duration - elapsed)} s", text);
            float scale = arena.width / Width;
            void Fill(float x, float y, float w, float h) =>
                GUI.DrawTexture(new Rect(x * scale, y * scale, w * scale, h * scale), Texture2D.whiteTexture);

            GUI.BeginGroup(arena);
            Color previous = GUI.color;
            GUI.color = Color.white;
            for (int i = 0; i < Count; i++)
            {
                float y = Bottom(i) - Thickness;
                if (y + Thickness <= 0) break;
                if (y >= Height) continue;
                Fill(0, y, gaps[i], Thickness);
                float right = gaps[i] + Gap;
                Fill(right, y, Width - right, Thickness);
            }
            GUI.color = Color.black;
            Fill(playerX - Half - .04f, PlayerY - Half - .04f, 2 * Half + .08f, 2 * Half + .08f);
            GUI.color = Color.white;
            Fill(playerX - Half, PlayerY - Half, 2 * Half, 2 * Half);
            GUI.color = previous;
            GUI.EndGroup();
        }
    }
}

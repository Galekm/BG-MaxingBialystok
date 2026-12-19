using System.Collections.Generic;
using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class CrowdWeaveMinigame : MinigameBase
    {
        const float Width = 8f, Height = 5f, PlayerRadius = 0.16f;
        const double Duration = 20.0, StartDelay = 1.0;

        struct Shopper
        {
            public float x;
            public float y;
            public float radius;
            public float speedY;
        }

        readonly List<Shopper> shoppers = new List<Shopper>();
        Vector2 player;
        int aislesCleared;
        int targetAisles;
        float shield;
        double elapsed;
        int currentLevel;
        System.Random random;

        public override Vector2 ArenaSize => new Vector2(Width * 60f, Height * 60f);
        public override string Controls => "WASD / ↑↓←→: Przejdź przez alejkę do zielonej strefy";

        protected override void Setup(int level)
        {
            currentLevel = level;
            random = new System.Random();
            aislesCleared = 0;
            targetAisles = 2 + level;
            shield = 0f;
            elapsed = 0;
            SetupAisle();
        }

        void SetupAisle()
        {
            player = new Vector2(0.45f, Height * 0.5f);
            shoppers.Clear();

            int count = 5 + currentLevel * 2;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(1.3f, Width - 1.3f, i / (float)(count - 1));
                float dir = (i % 2 == 0) ? 1f : -1f;
                shoppers.Add(new Shopper
                {
                    x = x,
                    y = 0.5f + (float)random.NextDouble() * (Height - 1f),
                    radius = 0.24f,
                    speedY = dir * (2.2f + (float)random.NextDouble() * 1.8f) * (1f + 0.15f * (currentLevel - 1))
                });
            }
        }

        public override bool? Tick(float seconds, Vector2 movement)
        {
            if (aislesCleared >= targetAisles) return true;
            if (Lives <= 0) return false;

            double end = System.Math.Min(Duration, elapsed + seconds);
            float moveSpeed = 4.6f * (Speed / baseSpeed);

            while (Lives > 0 && end - elapsed > 0.0001)
            {
                double dtDouble = System.Math.Min(end - elapsed, 1.0 / 120.0);
                float dt = (float)dtDouble;
                elapsed += dtDouble;

                if (shield > 0f) shield -= dt;
                if (StartDelay - elapsed > 0) continue;

                Vector2 vel = Vector2.ClampMagnitude(movement, 1f) * moveSpeed;
                player += vel * dt;
                player.x = Mathf.Clamp(player.x, PlayerRadius, Width - PlayerRadius);
                player.y = Mathf.Clamp(player.y, PlayerRadius, Height - PlayerRadius);

                // Dotarcie do prawej zielonej strefy (meta alejki)
                if (player.x >= Width - 0.65f)
                {
                    aislesCleared++;
                    if (aislesCleared >= targetAisles) return true;
                    SetupAisle();
                    continue;
                }

                // Ruch klientów w alejce
                for (int i = 0; i < shoppers.Count; i++)
                {
                    Shopper s = shoppers[i];
                    s.y += s.speedY * dt;
                    if (s.y - s.radius <= 0.1f) { s.y = 0.1f + s.radius; s.speedY = Mathf.Abs(s.speedY); }
                    if (s.y + s.radius >= Height - 0.1f) { s.y = Height - 0.1f - s.radius; s.speedY = -Mathf.Abs(s.speedY); }
                    shoppers[i] = s;

                    if (shield <= 0f && Vector2.Distance(player, new Vector2(s.x, s.y)) <= PlayerRadius + s.radius)
                    {
                        Lives--;
                        shield = 1.0f;
                        if (Lives == 0) return false;
                    }
                }
            }

            if (Lives == 0) return false;
            if (aislesCleared >= targetAisles) return true;
            if (elapsed >= Duration) return false;
            return null;
        }

        public override void Draw(Rect arena, GUIStyle text)
        {
            int origFont = text.fontSize;
            bool origWrap = text.wordWrap;
            text.wordWrap = true;

            double left = System.Math.Max(0, Duration - elapsed);
            text.fontSize = 22;
            GUI.Label(new Rect(arena.x, arena.y - 66, arena.width, 60),
                $"ŻYCIA: {Lives}   |   ALEJKI: {aislesCleared}/{targetAisles}   |   {System.Math.Ceiling(left)} s", text);

            float scale = arena.width / Width;
            GUI.BeginGroup(arena);
            Color prev = GUI.color;

            // Zielona strefa mety po prawej stronie
            GUI.color = new Color(NPCinteractor.Highlight.r, NPCinteractor.Highlight.g, NPCinteractor.Highlight.b, 0.3f);
            GUI.DrawTexture(new Rect((Width - 0.65f) * scale, 0, 0.65f * scale, arena.height), Texture2D.whiteTexture);

            // Klienci / wózki
            GUI.color = GrowingCirclesMinigame.BombColor;
            foreach (var s in shoppers)
            {
                GUI.DrawTexture(new Rect((s.x - s.radius) * scale, (s.y - s.radius) * scale,
                    s.radius * 2f * scale, s.radius * 2f * scale), Texture2D.whiteTexture);
            }

            // Gracz
            if (shield <= 0f || (int)(shield * 12f) % 2 == 0)
            {
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect((player.x - PlayerRadius - 0.04f) * scale, (player.y - PlayerRadius - 0.04f) * scale,
                    (PlayerRadius + 0.04f) * 2f * scale, (PlayerRadius + 0.04f) * 2f * scale), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect((player.x - PlayerRadius) * scale, (player.y - PlayerRadius) * scale,
                    PlayerRadius * 2f * scale, PlayerRadius * 2f * scale), Texture2D.whiteTexture);
            }

            GUI.color = prev;
            GUI.EndGroup();

            text.fontSize = origFont;
            text.wordWrap = origWrap;
        }
    }
}

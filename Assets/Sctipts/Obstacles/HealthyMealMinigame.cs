using System.Collections.Generic;
using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class HealthyMealMinigame : MinigameBase
    {
        const float Width = 8f, Height = 5f, BasketHalfW = 0.65f, BasketH = 0.24f, ItemRadius = 0.18f;
        const double Duration = 18.0, StartDelay = 1.0;

        struct FoodItem
        {
            public Vector2 pos;
            public float fallSpeed;
            public bool isHealthy;
        }

        readonly List<FoodItem> items = new List<FoodItem>();
        float basketX;
        int caughtHealthy;
        int targetHealthy;
        int consecutiveJunk;
        float spawnTimer;
        double elapsed;
        int currentLevel;
        System.Random random;

        public override Vector2 ArenaSize => new Vector2(Width * 60f, Height * 60f);
        public override string Controls => "A/D lub ←/→: Złap zdrowe, omijaj śmieciowe";

        protected override void Setup(int level)
        {
            currentLevel = level;
            random = new System.Random();
            items.Clear();
            basketX = Width * 0.5f;
            caughtHealthy = 0;
            targetHealthy = 7 + level; // 8 na poziomie 1, 9 na 2 itd.
            consecutiveJunk = 0;
            spawnTimer = 0.1f;
            elapsed = 0;
        }

        public override bool? Tick(float seconds, Vector2 movement)
        {
            if (caughtHealthy >= targetHealthy) return true;
            if (Lives <= 0) return false;

            double end = System.Math.Min(Duration, elapsed + seconds);
            float moveSpeed = 6.8f * (Speed / baseSpeed);
            float levelFactor = 1f + 0.15f * (currentLevel - 1);

            while (Lives > 0 && end - elapsed > 0.0001)
            {
                double dtDouble = System.Math.Min(end - elapsed, 1.0 / 120.0);
                float dt = (float)dtDouble;
                elapsed += dtDouble;

                if (StartDelay - elapsed > 0) continue;

                basketX += Mathf.Clamp(movement.x, -1f, 1f) * moveSpeed * dt;
                basketX = Mathf.Clamp(basketX, BasketHalfW + 0.1f, Width - BasketHalfW - 0.1f);

                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    bool healthy = consecutiveJunk >= 2 || random.NextDouble() < 0.72;
                    consecutiveJunk = healthy ? 0 : consecutiveJunk + 1;

                    items.Add(new FoodItem
                    {
                        pos = new Vector2(0.5f + (float)random.NextDouble() * (Width - 1.0f), -ItemRadius),
                        fallSpeed = (2.6f + (float)random.NextDouble() * 1.1f) * levelFactor,
                        isHealthy = healthy
                    });
                    spawnTimer = Mathf.Max(0.32f, 0.52f / levelFactor);
                }

                float basketY = Height - 0.45f;
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    FoodItem item = items[i];
                    item.pos.y += item.fallSpeed * dt;
                    items[i] = item;

                    bool hitX = Mathf.Abs(item.pos.x - basketX) <= BasketHalfW + ItemRadius;
                    bool hitY = Mathf.Abs(item.pos.y - basketY) <= BasketH * 0.5f + ItemRadius;

                    if (hitX && hitY)
                    {
                        items.RemoveAt(i);
                        if (item.isHealthy)
                        {
                            caughtHealthy++;
                            if (caughtHealthy >= targetHealthy) return true;
                        }
                        else
                        {
                            Lives--;
                            if (Lives <= 0) return false;
                        }
                    }
                    else if (item.pos.y - ItemRadius > Height)
                    {
                        items.RemoveAt(i);
                    }
                }
            }

            if (Lives <= 0) return false;
            if (caughtHealthy >= targetHealthy) return true;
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
                $"ŻYCIA: {Lives}   |   ZDROWE: {caughtHealthy}/{targetHealthy}   |   {System.Math.Ceiling(left)} s", text);

            float scale = arena.width / Width;
            GUI.BeginGroup(arena);
            Color prev = GUI.color;

            foreach (var item in items)
            {
                GUI.color = item.isHealthy ? NPCinteractor.Highlight : GrowingCirclesMinigame.BombColor;
                GUI.DrawTexture(new Rect((item.pos.x - ItemRadius) * scale, (item.pos.y - ItemRadius) * scale,
                    ItemRadius * 2f * scale, ItemRadius * 2f * scale), Texture2D.whiteTexture);
            }

            float basketY = Height - 0.45f;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect((basketX - BasketHalfW) * scale, (basketY - BasketH * 0.5f) * scale,
                BasketHalfW * 2f * scale, BasketH * scale), Texture2D.whiteTexture);

            GUI.color = prev;
            GUI.EndGroup();

            text.fontSize = origFont;
            text.wordWrap = origWrap;
        }
    }
}

using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class BenchPressMinigame : MinigameBase
    {
        const float Width = 8f, Height = 5f;
        const double Duration = 16.0, StartDelay = 1.4;

        public override Vector2 ArenaSize => new Vector2(Width * 60f, Height * 60f);
        public override string Controls => "A/D lub ←/→: Balans   •   W/S lub ↑/↓: Wyciśnij";

        float balance;
        float driftVelocity;
        float barHeight;
        float progress;
        double elapsed;
        bool goingUp;
        float shakeTimer;
        int currentLevel;
        System.Random random;

        protected override void Setup(int level)
        {
            currentLevel = level;
            random = new System.Random();
            balance = 0f;
            driftVelocity = 0f;
            barHeight = 0f;
            progress = 0f;
            elapsed = 0;
            goingUp = true;
            shakeTimer = 0f;
        }

        public override bool? Tick(float seconds, Vector2 movement)
        {
            double end = System.Math.Min(Duration, elapsed + seconds);
            float levelFactor = 1f + 0.21f * (currentLevel - 1);

            while (Lives > 0 && end - elapsed > 0.0001)
            {
                double dtDouble = System.Math.Min(end - elapsed, 1.0 / 120.0);
                float dt = (float)dtDouble;
                elapsed += dtDouble;

                if (shakeTimer > 0f) shakeTimer -= dt;
                if (StartDelay - elapsed > 0) continue;

                driftVelocity += ((float)random.NextDouble() * 2f - 1f) * 2.9f * levelFactor * dt;
                driftVelocity = Mathf.Clamp(driftVelocity, -1.9f * levelFactor, 1.9f * levelFactor);

                float controlPower = 2.55f * (Speed / baseSpeed);
                balance += (driftVelocity + movement.x * controlPower) * dt;

                if (Mathf.Abs(balance) >= 1f)
                {
                    Lives--;
                    balance = 0f;
                    driftVelocity = 0f;
                    barHeight = Mathf.Max(0f, barHeight - 0.25f);
                    shakeTimer = 0.35f;
                    if (Lives == 0) return false;
                }

                // W / Strzałka w górę wysyła ujemne movement.y w ObstacleManager
                // S / Strzałka w dół wysyła dodatnie movement.y
                float liftSpeed = (1.45f / levelFactor) * (Speed / baseSpeed);
                if (goingUp && movement.y < -0.15f)
                {
                    barHeight += liftSpeed * dt;
                    if (barHeight >= 1f)
                    {
                        barHeight = 1f;
                        goingUp = false;
                        progress += Damage(19f);
                    }
                }
                else if (!goingUp && movement.y > 0.15f)
                {
                    barHeight -= liftSpeed * 1.15f * dt;
                    if (barHeight <= 0f)
                    {
                        barHeight = 0f;
                        goingUp = true;
                    }
                }
                else if (goingUp && barHeight > 0f)
                {
                    barHeight = Mathf.Max(0f, barHeight - 0.22f * levelFactor * dt);
                }

                if (progress >= 100f) return true;
            }

            if (Lives == 0) return false;
            if (elapsed >= Duration) return progress >= 100f;
            return null;
        }

        public override void Draw(Rect arena, GUIStyle text)
        {
            int origFontSize = text.fontSize;
            bool origWrap = text.wordWrap;
            text.wordWrap = true;

            double left = System.Math.Max(0, Duration - elapsed);
            text.fontSize = 22;
            GUI.Label(new Rect(arena.x, arena.y - 66, arena.width, 60),
                $"ŻYCIA: {Lives}   |   {(int)progress}%   |   {System.Math.Ceiling(left)} s", text);

            GUI.BeginGroup(arena);
            Color prev = GUI.color;

            // Pasek postępu
            GUI.color = new Color(1f, 1f, 1f, 0.2f);
            GUI.DrawTexture(new Rect(40, 18, arena.width - 80, 14), Texture2D.whiteTexture);
            GUI.color = NPCinteractor.Highlight;
            GUI.DrawTexture(new Rect(40, 18, (arena.width - 80) * Mathf.Clamp01(progress / 100f), 14), Texture2D.whiteTexture);

            // Podpowiedź kierunku
            GUI.color = Color.white;
            text.fontSize = 20;
            string phaseText = StartDelay - elapsed > 0
                ? "Złap chwyt..."
                : (goingUp ? "W GÓRĘ [W / ↑]" : "W DÓŁ [S / ↓]");
            GUI.Label(new Rect(10, 40, arena.width - 20, 34), phaseText, text);

            // Sztanga
            float centerX = arena.width * 0.5f;
            float yPos = Mathf.Lerp(arena.height - 65f, 115f, barHeight);
            float tiltOffset = balance * 48f;

            GUI.color = shakeTimer > 0f ? GrowingCirclesMinigame.BombColor : Color.white;

            int segments = 24;
            float barHalfWidth = 140f;
            for (int i = 0; i <= segments; i++)
            {
                float t = (i / (float)segments) * 2f - 1f;
                float sx = centerX + t * barHalfWidth;
                float sy = yPos + t * tiltOffset;
                GUI.DrawTexture(new Rect(sx - 6f, sy - 4f, 12f, 8f), Texture2D.whiteTexture);
            }

            // Talerze
            GUI.DrawTexture(new Rect(centerX - barHalfWidth - 14f, yPos - tiltOffset - 28f, 16f, 56f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centerX + barHalfWidth - 2f, yPos + tiltOffset - 28f, 16f, 56f), Texture2D.whiteTexture);

            // Wskaźnik równowagi na dole
            float meterW = 240f;
            float meterX = centerX - meterW * 0.5f;
            float meterY = arena.height - 28f;
            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            GUI.DrawTexture(new Rect(meterX, meterY, meterW, 10f), Texture2D.whiteTexture);
            GUI.color = Mathf.Abs(balance) > 0.68f ? GrowingCirclesMinigame.BombColor : NPCinteractor.Highlight;
            float pinX = centerX + balance * (meterW * 0.5f);
            GUI.DrawTexture(new Rect(pinX - 5f, meterY - 4f, 10f, 18f), Texture2D.whiteTexture);

            GUI.color = prev;
            GUI.EndGroup();

            text.fontSize = origFontSize;
            text.wordWrap = origWrap;
        }
    }
}

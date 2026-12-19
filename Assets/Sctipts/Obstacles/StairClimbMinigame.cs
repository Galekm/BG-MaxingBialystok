using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class StairClimbMinigame : MinigameBase
    {
        const double Duration = 14.0, StartDelay = 1.0;

        public override Vector2 ArenaSize => new Vector2(480f, 300f);
        public override string Controls => "Naprzemiennie: A / ← (Lewa) i D / → (Prawa)";

        float climbProgress; // 0 do 100 (5 pięter)
        int expectedFoot;    // -1 = lewa, +1 = prawa, 0 = dowolna na start
        bool keyReleased;
        float stumbleTimer;
        double elapsed;
        int currentLevel;

        protected override void Setup(int level)
        {
            currentLevel = level;
            climbProgress = 0f;
            expectedFoot = 0;
            keyReleased = true;
            stumbleTimer = 0f;
            elapsed = 0;
        }

        public override bool? Tick(float seconds, Vector2 movement)
        {
            if (climbProgress >= 100f) return true;

            double end = System.Math.Min(Duration, elapsed + seconds);
            float stepGain = (3.4f - 0.25f * (currentLevel - 1)) * (Speed / baseSpeed);

            while (end - elapsed > 0.0001)
            {
                double dtDouble = System.Math.Min(end - elapsed, 1.0 / 120.0);
                float dt = (float)dtDouble;
                elapsed += dtDouble;

                if (stumbleTimer > 0f)
                {
                    stumbleTimer -= dt;
                    continue;
                }

                if (StartDelay - elapsed > 0) continue;

                // Lekkie zsuwanie się zmęczenia na wyższych piętrach
                climbProgress = Mathf.Max(0f, climbProgress - (1.8f + 0.4f * currentLevel) * dt);

                int pressedDir = movement.x < -0.3f ? -1 : (movement.x > 0.3f ? 1 : 0);

                if (pressedDir == 0)
                {
                    keyReleased = true;
                }
                else if (keyReleased)
                {
                    keyReleased = false;
                    if (expectedFoot == 0 || pressedDir == expectedFoot)
                    {
                        climbProgress += stepGain;
                        expectedFoot = -pressedDir; // Następny krok drugą nogą
                        if (climbProgress >= 100f) return true;
                    }
                    else
                    {
                        // Potknięcie przy wciśnięciu tej samej nogi dwa razy z rzędu
                        stumbleTimer = 0.32f;
                        climbProgress = Mathf.Max(0f, climbProgress - 3f);
                    }
                }
            }

            if (climbProgress >= 100f) return true;
            if (elapsed >= Duration) return false;
            return null;
        }

        public override void Draw(Rect arena, GUIStyle text)
        {
            int origFont = text.fontSize;
            bool origWrap = text.wordWrap;
            text.wordWrap = true;

            double left = System.Math.Max(0, Duration - elapsed);
            int floor = Mathf.Min(5, Mathf.FloorToInt(climbProgress / 20f));
            text.fontSize = 22;
            GUI.Label(new Rect(arena.x, arena.y - 66, arena.width, 60),
                $"PIĘTRO: {floor}/5 ({(int)climbProgress}%)   |   {System.Math.Ceiling(left)} s", text);

            GUI.BeginGroup(arena);
            Color prev = GUI.color;

            // Schody w tle
            int steps = 10;
            float stepW = (arena.width - 100f) / steps;
            float stepH = (arena.height - 90f) / steps;
            for (int i = 0; i < steps; i++)
            {
                float sx = 50f + i * stepW;
                float sy = arena.height - 40f - (i + 1) * stepH;
                GUI.color = (climbProgress / 100f) >= ((i + 1) / (float)steps)
                    ? NPCinteractor.Highlight
                    : new Color(1f, 1f, 1f, 0.22f);
                GUI.DrawTexture(new Rect(sx, sy, stepW - 2f, (i + 1) * stepH), Texture2D.whiteTexture);
            }

            // Wskaźnik kolejnej nogi [A] vs [D]
            text.fontSize = 24;
            GUI.color = stumbleTimer > 0f ? GrowingCirclesMinigame.BombColor : Color.white;
            string hint = stumbleTimer > 0f
                ? "POTKNIĘCIE!"
                : (expectedFoot <= 0 ? "[ A / ← ] LEWA" : "[ D / → ] PRAWA");
            GUI.Label(new Rect(0, 18, arena.width, 40), hint, text);

            GUI.color = prev;
            GUI.EndGroup();

            text.fontSize = origFont;
            text.wordWrap = origWrap;
        }
    }
}

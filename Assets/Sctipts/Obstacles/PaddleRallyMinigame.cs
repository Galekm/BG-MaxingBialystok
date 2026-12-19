using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class PadelRallyMinigame : MinigameBase
    {
        const float Width = 8f, Height = 5f;
        const float PaddleHalfHeight = 0.65f, PaddleWidth = 0.18f, BallRadius = 0.15f;
        const double Duration = 20.0, StartDelay = 1.2;

        public override Vector2 ArenaSize => new Vector2(Width * 60f, Height * 60f);
        public override string Controls => "W/S lub ↑/↓: Przetrwaj wymianę";

        float paddleY;
        Vector2 ballPos;
        Vector2 ballVel;
        int rallies;
        double elapsed;
        int currentLevel;
        System.Random random;

        protected override void Setup(int level)
        {
            currentLevel = level;
            random = new System.Random();
            paddleY = Height * 0.5f;
            rallies = 0;
            elapsed = 0;
            ResetBall();
        }

        void ResetBall()
        {
            ballPos = new Vector2(Width * 0.65f, Height * 0.5f);
            float baseBallSpeed = 4.6f + 0.55f * (currentLevel - 1);
            float angle = ((float)random.NextDouble() * 1.1f - 0.55f);
            ballVel = new Vector2(-Mathf.Cos(angle), Mathf.Sin(angle)) * baseBallSpeed;
        }

        public override bool? Tick(float seconds, Vector2 movement)
        {
            double end = System.Math.Min(Duration, elapsed + seconds);
            float paddleSpeed = 5.6f * (Speed / baseSpeed);

            while (Lives > 0 && end - elapsed > 0.0001)
            {
                double dtDouble = System.Math.Min(end - elapsed, 1.0 / 120.0);
                float dt = (float)dtDouble;
                elapsed += dtDouble;

                if (StartDelay - elapsed > 0) continue;

                paddleY += movement.y * paddleSpeed * dt;
                paddleY = Mathf.Clamp(paddleY, PaddleHalfHeight + 0.15f, Height - PaddleHalfHeight - 0.15f);

                ballPos += ballVel * dt;

                if (ballPos.y - BallRadius <= 0f)
                {
                    ballPos.y = BallRadius;
                    ballVel.y = Mathf.Abs(ballVel.y);
                }
                else if (ballPos.y + BallRadius >= Height)
                {
                    ballPos.y = Height - BallRadius;
                    ballVel.y = -Mathf.Abs(ballVel.y);
                }

                if (ballPos.x + BallRadius >= Width - 0.25f)
                {
                    ballPos.x = Width - 0.25f - BallRadius;
                    ballVel.x = -Mathf.Abs(ballVel.x);
                }

                float paddleX = 0.55f;
                if (ballVel.x < 0f &&
                    ballPos.x - BallRadius <= paddleX + PaddleWidth * 0.5f &&
                    ballPos.x + BallRadius >= paddleX - PaddleWidth * 0.5f &&
                    Mathf.Abs(ballPos.y - paddleY) <= PaddleHalfHeight + BallRadius)
                {
                    ballPos.x = paddleX + PaddleWidth * 0.5f + BallRadius;
                    float hitOffset = (ballPos.y - paddleY) / PaddleHalfHeight;
                    float newSpeed = ballVel.magnitude * 1.09f; // Wyraźne przyspieszenie co odbicie
                    Vector2 dir = new Vector2(1f, hitOffset * 0.95f).normalized;
                    ballVel = dir * Mathf.Min(newSpeed, 13.5f);

                    rallies++;
                }

                if (ballPos.x - BallRadius < 0f)
                {
                    Lives--;
                    if (Lives == 0) return false;
                    ResetBall();
                }
            }

            if (Lives == 0) return false;
            if (elapsed >= Duration) return true;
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
                $"ŻYCIA: {Lives}   |   ODBICIA: {rallies}   |   {System.Math.Ceiling(left)} s", text);

            float scale = arena.width / Width;
            GUI.BeginGroup(arena);
            Color prev = GUI.color;

            GUI.color = new Color(1f, 1f, 1f, 0.14f);
            GUI.DrawTexture(new Rect(arena.width * 0.5f - 1f, 0, 2f, arena.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, arena.height * 0.5f - 1f, arena.width, 2f), Texture2D.whiteTexture);

            GUI.color = new Color(1f, 1f, 1f, 0.35f);
            GUI.DrawTexture(new Rect((Width - 0.25f) * scale, 0, 0.25f * scale, arena.height), Texture2D.whiteTexture);

            GUI.color = NPCinteractor.Highlight;
            float px = (0.55f - PaddleWidth * 0.5f) * scale;
            float py = (paddleY - PaddleHalfHeight) * scale;
            GUI.DrawTexture(new Rect(px, py, PaddleWidth * scale, PaddleHalfHeight * 2f * scale), Texture2D.whiteTexture);

            GUI.color = Color.white;
            GUI.DrawTexture(new Rect((ballPos.x - BallRadius) * scale, (ballPos.y - BallRadius) * scale,
                BallRadius * 2f * scale, BallRadius * 2f * scale), Texture2D.whiteTexture);

            GUI.color = prev;
            GUI.EndGroup();

            text.fontSize = origFont;
            text.wordWrap = origWrap;
        }
    }
}

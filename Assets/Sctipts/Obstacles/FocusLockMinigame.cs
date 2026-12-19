using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class FocusLockMinigame : MinigameBase
    {
        const float Width = 8f, Height = 5f, PlayerRadius = 0.16f;
        const double Duration = 16.0, StartDelay = 1.2;

        public override Vector2 ArenaSize => new Vector2(Width * 60f, Height * 60f);
        public override string Controls => "WASD / ↑↓←→: Utrzymuj punkt w zielonym polu";

        Vector2 player;
        Vector2 zonePos;
        Vector2 zoneVel;
        float zoneRadius;
        float focusProgress; // Cel: 100
        double elapsed;
        float changeDirTimer;
        int currentLevel;
        System.Random random;

        protected override void Setup(int level)
        {
            currentLevel = level;
            random = new System.Random();
            player = new Vector2(Width * 0.5f, Height * 0.5f);
            zonePos = new Vector2(Width * 0.5f, Height * 0.5f);
            float fatiguePenalty = StartingEnergy < 15 ? 0.82f : 1f;
            zoneRadius = Mathf.Max(0.45f, (0.85f - 0.08f * (level - 1)) * fatiguePenalty);
            focusProgress = 25f;
            elapsed = 0;
            changeDirTimer = 0.2f;
            PickNewZoneVelocity();
        }

        void PickNewZoneVelocity()
        {
            double angle = random.NextDouble() * 2.0 * System.Math.PI;
            float baseZoneSpeed = (1.6f + 0.35f * (currentLevel - 1)) * (StartingEnergy < 15 ? 1.2f : 1f);
            zoneVel = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle)) * baseZoneSpeed;
        }

        public override bool? Tick(float seconds, Vector2 movement)
        {
            if (focusProgress >= 100f) return true;

            double end = System.Math.Min(Duration, elapsed + seconds);
            float moveSpeed = 5.4f * (Speed / baseSpeed);

            while (end - elapsed > 0.0001)
            {
                double dtDouble = System.Math.Min(end - elapsed, 1.0 / 120.0);
                float dt = (float)dtDouble;
                elapsed += dtDouble;

                if (StartDelay - elapsed > 0) continue;

                // Ruch gracza (movement.y ma znak zgodny z ekranem UI)
                Vector2 vel = Vector2.ClampMagnitude(movement, 1f) * moveSpeed;
                player += vel * dt;
                player.x = Mathf.Clamp(player.x, PlayerRadius, Width - PlayerRadius);
                player.y = Mathf.Clamp(player.y, PlayerRadius, Height - PlayerRadius);

                // Ruch uciekającej strefy skupienia
                changeDirTimer -= dt;
                if (changeDirTimer <= 0f)
                {
                    PickNewZoneVelocity();
                    changeDirTimer = 0.7f + (float)random.NextDouble() * 0.8f;
                }

                zonePos += zoneVel * dt;
                if (zonePos.x - zoneRadius < 0.2f) { zonePos.x = 0.2f + zoneRadius; zoneVel.x = Mathf.Abs(zoneVel.x); }
                if (zonePos.x + zoneRadius > Width - 0.2f) { zonePos.x = Width - 0.2f - zoneRadius; zoneVel.x = -Mathf.Abs(zoneVel.x); }
                if (zonePos.y - zoneRadius < 0.2f) { zonePos.y = 0.2f + zoneRadius; zoneVel.y = Mathf.Abs(zoneVel.y); }
                if (zonePos.y + zoneRadius > Height - 0.2f) { zonePos.y = Height - 0.2f - zoneRadius; zoneVel.y = -Mathf.Abs(zoneVel.y); }

                bool inside = Vector2.Distance(player, zonePos) <= zoneRadius;
                if (inside)
                {
                    focusProgress += 14.5f * dt;
                    if (focusProgress >= 100f) return true;
                }
                else
                {
                    focusProgress -= (10f + 2f * (currentLevel - 1)) * dt;
                    if (focusProgress <= 0f) return false;
                }
            }

            if (focusProgress <= 0f) return false;
            if (elapsed >= Duration) return focusProgress >= 100f;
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
                $"SKUPIENIE: {(int)focusProgress}%   |   {System.Math.Ceiling(left)} s", text);

            float scale = arena.width / Width;
            GUI.BeginGroup(arena);
            Color prev = GUI.color;

            // Pasek skupienia u góry
            GUI.color = new Color(1f, 1f, 1f, 0.2f);
            GUI.DrawTexture(new Rect(40, 14, arena.width - 80, 12), Texture2D.whiteTexture);
            GUI.color = focusProgress > 25f ? NPCinteractor.Highlight : GrowingCirclesMinigame.BombColor;
            GUI.DrawTexture(new Rect(40, 14, (arena.width - 80) * Mathf.Clamp01(focusProgress / 100f), 12), Texture2D.whiteTexture);

            // Strefa skupienia
            bool inside = Vector2.Distance(player, zonePos) <= zoneRadius;
            GUI.color = inside
                ? new Color(NPCinteractor.Highlight.r, NPCinteractor.Highlight.g, NPCinteractor.Highlight.b, 0.45f)
                : new Color(1f, 1f, 1f, 0.22f);
            GUI.DrawTexture(new Rect((zonePos.x - zoneRadius) * scale, (zonePos.y - zoneRadius) * scale,
                zoneRadius * 2f * scale, zoneRadius * 2f * scale), Texture2D.whiteTexture);

            // Punkt gracza
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect((player.x - PlayerRadius - 0.04f) * scale, (player.y - PlayerRadius - 0.04f) * scale,
                (PlayerRadius + 0.04f) * 2f * scale, (PlayerRadius + 0.04f) * 2f * scale), Texture2D.whiteTexture);
            GUI.color = inside ? Color.white : GrowingCirclesMinigame.BombColor;
            GUI.DrawTexture(new Rect((player.x - PlayerRadius) * scale, (player.y - PlayerRadius) * scale,
                PlayerRadius * 2f * scale, PlayerRadius * 2f * scale), Texture2D.whiteTexture);

            GUI.color = prev;
            GUI.EndGroup();

            text.fontSize = origFont;
            text.wordWrap = origWrap;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class TrafficDodgeMinigame : MinigameBase
    {
        const float Width = 8f, Height = 5f;
        const int Lanes = 4;
        const float CarHalfW = 0.36f, CarHalfH = 0.22f;
        const double Duration = 16.0, StartDelay = 1.2;

        struct ObstacleCar
        {
            public float x;
            public int lane;
            public float speed;
        }

        readonly List<ObstacleCar> traffic = new List<ObstacleCar>();
        float playerX;
        float playerY;
        float spawnTimer;
        double elapsed;
        int currentLevel;
        int lastSpawnLane;
        System.Random random;

        public override Vector2 ArenaSize => new Vector2(Width * 60f, Height * 60f);
        public override string Controls => "WASD / ↑↓←→: Omijaj gęsty ruch";

        float LaneCenterY(int lane) => (lane + 0.5f) * (Height / Lanes);

        protected override void Setup(int level)
        {
            currentLevel = level;
            random = new System.Random();
            traffic.Clear();
            playerX = 1.2f;
            playerY = LaneCenterY(1);
            spawnTimer = 0.25f;
            lastSpawnLane = -1;
            elapsed = 0;
        }

        public override bool? Tick(float seconds, Vector2 movement)
        {
            double end = System.Math.Min(Duration, elapsed + seconds);
            float levelFactor = 1f + 0.2f * (currentLevel - 1);
            float fatigueFactor = StartingEnergy < 15 ? 0.82f : 1f;
            float moveSpeed = 4.8f * fatigueFactor * (Speed / baseSpeed);

            while (Lives > 0 && end - elapsed > 0.0001)
            {
                double dtDouble = System.Math.Min(end - elapsed, 1.0 / 120.0);
                float dt = (float)dtDouble;
                elapsed += dtDouble;

                if (StartDelay - elapsed > 0) continue;

                playerX += Mathf.Clamp(movement.x, -1f, 1f) * moveSpeed * dt;
                playerY += Mathf.Clamp(movement.y, -1f, 1f) * moveSpeed * dt;

                playerX = Mathf.Clamp(playerX, CarHalfW + 0.2f, Width * 0.65f);
                playerY = Mathf.Clamp(playerY, CarHalfH + 0.12f, Height - CarHalfH - 0.12f);

                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    int lane1;
                    do lane1 = random.Next(Lanes);
                    while (lane1 == lastSpawnLane);
                    lastSpawnLane = lane1;

                    float carSpeed = (4.2f + (float)random.NextDouble() * 1.7f) * levelFactor;
                    traffic.Add(new ObstacleCar { x = Width + CarHalfW, lane = lane1, speed = carSpeed });

                    // 45% szans na drugie auto w tej samej fali na innym pasie (zawsze zostają 2 wolne pasy)
                    if (random.NextDouble() < 0.45)
                    {
                        int lane2;
                        do lane2 = random.Next(Lanes);
                        while (lane2 == lane1);

                        traffic.Add(new ObstacleCar
                        {
                            x = Width + CarHalfW + 0.35f,
                            lane = lane2,
                            speed = carSpeed
                        });
                    }

                    spawnTimer = Mathf.Max(0.28f, 0.48f / levelFactor);
                }

                for (int i = traffic.Count - 1; i >= 0; i--)
                {
                    ObstacleCar car = traffic[i];
                    car.x -= car.speed * dt;
                    traffic[i] = car;

                    float cy = LaneCenterY(car.lane);
                    bool hitX = Mathf.Abs(car.x - playerX) < (CarHalfW * 1.85f);
                    bool hitY = Mathf.Abs(cy - playerY) < (CarHalfH * 1.8f);

                    if (hitX && hitY)
                    {
                        traffic.RemoveAt(i);
                        Lives--;
                        if (Lives == 0) return false;
                    }
                    else if (car.x + CarHalfW < 0f)
                    {
                        traffic.RemoveAt(i);
                    }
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
                $"ŻYCIA: {Lives}   |   DO CELU: {System.Math.Ceiling(left)} s", text);

            float scale = arena.width / Width;
            GUI.BeginGroup(arena);
            Color prev = GUI.color;

            GUI.color = new Color(1f, 1f, 1f, 0.15f);
            float laneH = arena.height / Lanes;
            for (int i = 1; i < Lanes; i++)
            {
                GUI.DrawTexture(new Rect(0, i * laneH - 1f, arena.width, 2f), Texture2D.whiteTexture);
            }

            GUI.color = GrowingCirclesMinigame.BombColor;
            foreach (var car in traffic)
            {
                float cy = LaneCenterY(car.lane);
                GUI.DrawTexture(new Rect((car.x - CarHalfW) * scale, (cy - CarHalfH) * scale,
                    CarHalfW * 2f * scale, CarHalfH * 2f * scale), Texture2D.whiteTexture);
            }

            GUI.color = NPCinteractor.Highlight;
            GUI.DrawTexture(new Rect((playerX - CarHalfW) * scale, (playerY - CarHalfH) * scale,
                CarHalfW * 2f * scale, CarHalfH * 2f * scale), Texture2D.whiteTexture);

            GUI.color = prev;
            GUI.EndGroup();

            text.fontSize = origFont;
            text.wordWrap = origWrap;
        }
    }
}

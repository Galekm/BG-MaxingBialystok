using UnityEngine;

namespace OneHundredDays.Core
{
    public sealed class MathQuadrantsMinigame : MinigameBase
    {
        const int Rounds = 5;
        const double Preparation = 2, RoundTime = 4, FinalReveal = .85;
        const float HalfWidth = 210, HalfHeight = 160, Line = 4, Radius = 9;
        public override Vector2 ArenaSize => new Vector2(420, 420);
        public override string Controls => "WASD / strzałki    Stań na odpowiedzi przed końcem czasu";

        readonly int[] answers = new int[4];
        readonly int[] previous = new int[4];
        readonly string[] overlays = new string[5];
        bool Exhausted => StartingEnergy < 10;
        System.Random random;
        Vector2 player;
        int round, correct, previousCorrect, previousChoice;
        string equation, previousEquation;
        double remaining;
        bool finished;

        protected override void Setup(int level)
        {
            random = new System.Random();
            player = Vector2.zero;
            previousEquation = null;
            round = 0;
            remaining = Preparation;
            finished = false;
        }

        void NextRound()
        {
            round++;
            remaining = RoundTime;
            player = Vector2.zero;
            int result;
            do
            {
                int a = random.Next(5, 21), b = random.Next(1, 10);
                switch (random.Next(3))
                {
                    case 0:
                        equation = $"{a} + {b}";
                        result = a + b;
                        break;
                    case 1:
                        equation = $"{a + b} - {b}";
                        result = a;
                        break;
                    default:
                        a = random.Next(2, 10);
                        b = random.Next(2, 10);
                        equation = $"{a} x {b}";
                        result = a * b;
                        break;
                }
            } while (equation == previousEquation);

            if (Exhausted)
            {
                for (int i = 0; i < overlays.Length; i++)
                {
                    string extra;
                    do
                    {
                        string op = random.Next(2) == 0 ? "+" : "-";
                        extra = $"{random.Next(10, 21)} {op} {random.Next(1, 10)}";
                    } while (extra == equation || System.Array.IndexOf(overlays, extra, 0, i) >= 0);
                    overlays[i] = extra;
                }
            }

            correct = random.Next(4);
            for (int i = 0; i < answers.Length; i++)
            {
                if (i == correct) { answers[i] = result; continue; }
                int value;
                do value = random.Next(Mathf.Max(0, result - 5), result + 6);
                while (value == result || System.Array.IndexOf(answers, value, 0, i) >= 0);
                answers[i] = value;
            }
        }

        int Choice => Mathf.Abs(player.x) <= Line / 2 || Mathf.Abs(player.y) <= Line / 2
            ? -1 : (player.x > 0 ? 1 : 0) + (player.y > 0 ? 2 : 0);

        public override bool? Tick(float seconds, Vector2 movement)
        {
            double left = seconds;
            while (left > 0)
            {
                double dt = System.Math.Min(left, remaining);
                if (round > 0 && !finished)
                {
                    player += Vector2.ClampMagnitude(movement, 1) * (Speed * 60 * (float)dt);
                    player.x = Mathf.Clamp(player.x, Radius - HalfWidth, HalfWidth - Radius);
                    player.y = Mathf.Clamp(player.y, Radius - HalfHeight, HalfHeight - Radius);
                }
                left -= dt;
                remaining -= dt;
                if (remaining > 0) break;
                if (finished) return Lives > 0;
                if (round > 0)
                {
                    previousChoice = Choice;
                    // Pola 0 i 3 oraz 1 i 2 leżą po przekątnej. Na linii nie ma wyboru.
                    if (Exhausted && previousChoice >= 0)
                        correct = 3 - previousChoice;
                    previousCorrect = correct;
                    previousEquation = equation;
                    answers.CopyTo(previous, 0);
                    if (previousChoice != correct) Lives--;
                    if (Lives == 0 || round == Rounds)
                    {
                        finished = true;
                        remaining = FinalReveal;
                        continue;
                    }
                }
                NextRound();
            }
            return null;
        }

        static Color Verdict(bool valid) => valid ? NPCinteractor.Highlight : GrowingCirclesMinigame.BombColor;

        public override void Draw(Rect arena, GUIStyle text)
        {
            Color original = GUI.color;
            int fontSize = text.fontSize;
            void Fill(Rect area, Color color)
            {
                GUI.color = color;
                GUI.DrawTexture(area, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            text.fontSize = 26;
            string status = round == 0 ? "Przygotuj się" : $"Runda {round}/{Rounds}";
            string timer = finished ? "" : $"     {System.Math.Ceiling(remaining)} s";
            GUI.Label(new Rect(arena.x, arena.y - 48, arena.width, 44),
                $"ŻYCIA {Lives}     {status}{timer}", text);

            GUI.BeginGroup(arena);
            if (round > 1 && !finished)
            {
                text.fontSize = 21;
                GUI.Label(new Rect(0, 0, 152, 34), previousEquation + " =", text);
                for (int i = 0; i < 4; i++)
                {
                    Rect slot = new Rect(152 + 66 * i, 0, 62, 34);
                    GUI.color = Verdict(i == previousCorrect);
                    GUI.Label(slot, previous[i].ToString(), text);
                    if (i == previousChoice) Fill(new Rect(slot.x + 12, 31, 38, 2), GUI.color);
                }
                GUI.color = Color.white;
            }

            text.fontSize = 42;
            float top = round > 1 && !finished ? 32 : 0;
            GUI.Label(new Rect(0, top, 420, 98 - top),
                round == 0 ? $"Start za {System.Math.Ceiling(remaining)}" : equation + " = ?", text);
            if (Exhausted && round > 0)
            {
                // Przesunięcia są stałe, żeby napisy nie migotały między klatkami.
                for (int i = 0; i < overlays.Length; i++)
                {
                    float x = (i - 2) * 28;
                    float y = (i * 2 % 5 - 2) * 5;
                    GUI.Label(new Rect(x, top + y, 420, 98 - top), overlays[i] + " = ?", text);
                }
            }
            Fill(new Rect(0, 98, 420, Line), Color.white);
            Fill(new Rect(208, 100, Line, 320), Color.white);
            Fill(new Rect(0, 258, 420, Line), Color.white);
            if (!finished)
                Fill(new Rect(0, 94, 420 * (float)(remaining / (round == 0 ? Preparation : RoundTime)), 4),
                    NPCinteractor.Highlight);

            text.fontSize = 50;
            for (int i = 0; i < 4; i++)
            {
                Rect cell = new Rect(i % 2 * HalfWidth, 100 + i / 2 * HalfHeight, HalfWidth, HalfHeight);
                if (round > 0 && Choice == i)
                    Fill(new Rect(cell.x + 5, cell.y + 5, cell.width - 10, cell.height - 10),
                        new Color(1, 1, 1, .14f));
                GUI.color = finished ? Verdict(i == correct) : Color.white;
                GUI.Label(cell, round == 0 ? "?" : answers[i].ToString(), text);
            }
            Vector2 center = player + new Vector2(HalfWidth, 100 + HalfHeight);
            Rect Marker(float r) => new Rect(center.x - r, center.y - r, r * 2, r * 2);
            Fill(Marker(Radius + 2), Color.black);
            Fill(Marker(Radius), Color.white);
            GUI.EndGroup();
            GUI.color = original;
            text.fontSize = fontSize;
        }
    }
}

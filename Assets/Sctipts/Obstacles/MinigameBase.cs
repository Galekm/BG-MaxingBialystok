using UnityEngine;

namespace OneHundredDays.Core
{
    public abstract class MinigameBase : MonoBehaviour
    {
        public virtual Vector2 ArenaSize => new Vector2(720, 420);
        public virtual string Controls => "WASD / strzałki";
        public Font displayFont;
        public float baseSpeed = 5, fitnessBonus = 1;
        [Range(0,1)] public float strengthBonus = .3f;
        public int Lives { get; protected set; }
        public float Speed { get; private set; }
        public float DamageMultiplier { get; private set; }
        public float Damage(float baseDamage) => baseDamage * DamageMultiplier;

        protected int StartingEnergy { get; private set; }

        public void Begin(int level, int fitness, int strength, int health, int energy = 100)
        {
            StartingEnergy = energy;
            Lives = health < 20 ? 1 : health < 50 ? 2 : 3;
            Speed = baseSpeed + fitnessBonus * Mathf.Clamp01(fitness / 100f);
            DamageMultiplier = 1 + strengthBonus * Mathf.Sqrt(Mathf.Clamp01(strength / 100f));
            Setup(level);
        }

        protected abstract void Setup(int level);
        // null while playing, true on success, false on defeat.
        public abstract bool? Tick(float seconds, Vector2 movement);
        public abstract void Draw(Rect arena, GUIStyle text);
    }
}

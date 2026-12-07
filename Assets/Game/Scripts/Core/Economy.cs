using System;

namespace IronPerimeter.Core
{
    public sealed class Economy
    {
        public Economy(int gold, int lives)
        {
            Gold = gold;
            Lives = lives;
            StartLives = lives;
        }

        public int Gold { get; private set; }

        public int Lives { get; private set; }

        public int StartLives { get; }

        public bool CanAfford(int cost) => Gold >= cost;

        public bool TrySpend(int cost)
        {
            if (cost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cost));
            }

            if (Gold < cost)
            {
                return false;
            }

            Gold -= cost;
            return true;
        }

        public void Earn(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Gold += amount;
        }

        public void LoseLives(int amount)
        {
            Lives = Math.Max(0, Lives - amount);
        }
    }
}

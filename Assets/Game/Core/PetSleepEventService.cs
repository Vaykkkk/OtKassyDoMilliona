namespace OtKassy.Game
{
    public enum CatSleepOutcome
    {
        Disturbed,
        Calm,
        Neutral
    }

    public static class PetSleepEventService
    {
        /// <summary>
        /// Input must be an integer in [0,99]. The ranges are exactly 30/30/40.
        /// Invalid values are clamped to keep callers deterministic.
        /// </summary>
        public static CatSleepOutcome GetCatOutcome(int roll)
        {
            if (roll < 0) roll = 0;
            if (roll > 99) roll = 99;
            if (roll < 30) return CatSleepOutcome.Disturbed;
            if (roll < 60) return CatSleepOutcome.Calm;
            return CatSleepOutcome.Neutral;
        }
    }
}

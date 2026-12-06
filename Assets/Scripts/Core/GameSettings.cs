namespace Crownfall
{
    public enum Difficulty { Easy, Normal, Hard }

    /// <summary>
    /// Choices made before a game starts. They live in static fields so they survive restarts.
    /// </summary>
    public static class GameSettings
    {
        public static Difficulty Difficulty = Difficulty.Normal;
    }

    /// <summary>How a computer house plays at each difficulty. All the AI's knobs live here.</summary>
    public class AIProfile
    {
        public float ThinkInterval;      // seconds between decisions
        public float FirstAttackTime;    // earliest first wave (seconds)
        public int FirstWaveSize, WaveGrowth;
        public int TargetPeasants;
        public float GatherBonus;        // multiplies how fast its peasants gather
        public bool Researches;          // buys upgrades
        public float ScoutTime;          // when it sends its first scout
        public float RetreatRatio;       // retreat when our strength < enemy strength * this (0 = never)
        public float HomeGuardShare;     // part of the army that stays home during attacks
        public bool PeasantsDefend;      // peasants grab their tools and fight raiders
        public bool FocusFire;           // soldiers pick off the weakest enemy in range
        public bool CounterUnits;        // trains units that beat what the enemy has

        public static AIProfile For(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy:
                    return new AIProfile
                    {
                        ThinkInterval = 1.6f, FirstAttackTime = 420f, FirstWaveSize = 4, WaveGrowth = 2,
                        TargetPeasants = 9, GatherBonus = 0.8f, Researches = false, ScoutTime = 240f,
                        RetreatRatio = 0f, HomeGuardShare = 0f, PeasantsDefend = false, FocusFire = false, CounterUnits = false,
                    };
                case Difficulty.Hard:
                    return new AIProfile
                    {
                        ThinkInterval = 0.6f, FirstAttackTime = 180f, FirstWaveSize = 8, WaveGrowth = 4,
                        TargetPeasants = 16, GatherBonus = 1.25f, Researches = true, ScoutTime = 45f,
                        RetreatRatio = 0.5f, HomeGuardShare = 0.25f, PeasantsDefend = true, FocusFire = true, CounterUnits = true,
                    };
                default:
                    return new AIProfile
                    {
                        ThinkInterval = 1f, FirstAttackTime = 270f, FirstWaveSize = 6, WaveGrowth = 3,
                        TargetPeasants = 12, GatherBonus = 1f, Researches = true, ScoutTime = 90f,
                        RetreatRatio = 0.35f, HomeGuardShare = 0f, PeasantsDefend = false, FocusFire = false, CounterUnits = true,
                    };
            }
        }
    }
}

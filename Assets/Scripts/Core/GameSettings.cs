using UnityEngine;

namespace Crownfall
{
    public enum Difficulty { Easy, Normal, Hard }
    public enum MapId { ThreeCrowns, Riverlands }

    /// <summary>One of the noble houses you can play.</summary>
    public struct HouseInfo
    {
        public string Name, Motto;
        public Color Color;
        public HouseInfo(string name, string motto, Color color) { Name = name; Motto = motto; Color = color; }
    }

    /// <summary>
    /// Choices made on the main menu. They live in static fields so they survive restarts.
    /// </summary>
    public static class GameSettings
    {
        public static readonly HouseInfo[] Houses =
        {
            new HouseInfo("House Ardent",    "\"The flame endures.\"",       new Color(0.2f, 0.45f, 0.95f)),
            new HouseInfo("House Morvane",   "\"Steel before sorrow.\"",     new Color(0.85f, 0.15f, 0.15f)),
            new HouseInfo("House Thornwick", "\"We grow where we are cut.\"", new Color(0.6f, 0.3f, 0.8f)),
        };

        public static readonly string[] MapNames = { "Three Crowns", "Riverlands" };
        public static readonly string[] MapBlurbs =
        {
            "Open fields with contested gold mines in the middle.",
            "Two rivers split the land. Armies must cross at the bridges.",
        };

        public static Difficulty Difficulty = Difficulty.Normal;
        public static int PlayerHouse = 0;   // index into Houses
        public static MapId Map = MapId.ThreeCrowns;
        public static int RivalCount = 2;    // 1 or 2
        /// <summary>True: show the main menu instead of starting a game.</summary>
        public static bool ShowMenu = true;

        /// <summary>The rival houses: every house except the player's, in order.</summary>
        public static HouseInfo[] RivalHouses()
        {
            var list = new System.Collections.Generic.List<HouseInfo>();
            for (int i = 0; i < Houses.Length; i++) if (i != PlayerHouse) list.Add(Houses[i]);
            return list.GetRange(0, Mathf.Clamp(RivalCount, 1, list.Count)).ToArray();
        }

        /// <summary>Reset when Play is pressed, even if Unity's "domain reload" is turned off.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Difficulty = Difficulty.Normal; PlayerHouse = 0; Map = MapId.ThreeCrowns; RivalCount = 2; ShowMenu = true;
        }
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

using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// The Throne in the middle of the map. Stand soldiers in the ring (with no enemy soldiers there)
    /// to capture it. While you hold it, you earn gold, and if you hold it for three minutes straight
    /// you win the game, even if your rivals still stand. Losing it resets the clock.
    /// </summary>
    public class Throne : MonoBehaviour
    {
        public static Throne Instance { get; private set; }

        /// <summary>Who holds the Throne (null = nobody).</summary>
        public Faction Owner { get; private set; }
        /// <summary>The house currently taking it (while it is neutral or being pulled down).</summary>
        public Faction Capturer { get; private set; }
        /// <summary>0..1: how far the current capture (or the owner's grip) has got.</summary>
        public float Progress { get; private set; }
        /// <summary>Seconds the current owner has held it.</summary>
        public float HoldTime { get; private set; }
        public bool Contested { get; private set; }
        public float HoldTimeLeft => Mathf.Max(0f, GameData.ThroneHoldToWin - HoldTime);
        public Vector3 Position => transform.position;

        readonly Dictionary<Faction, int> present = new Dictionary<Faction, int>();
        Renderer ringRenderer, flagRenderer;
        float goldCarry;
        static readonly Color Neutral = new Color(0.85f, 0.82f, 0.72f);

        public static Throne Create(Vector3 position, Transform parent)
        {
            var go = new GameObject("The Throne");
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            return go.AddComponent<Throne>();
        }

        void Awake()
        {
            Instance = this;
            BuildModel();
            NavGrid.AddCircle(transform.position, 2.4f, +1); // the dais itself is solid
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildModel()
        {
            var stone = new Color(0.7f, 0.68f, 0.63f);
            var dark = new Color(0.5f, 0.49f, 0.46f);
            var gold = new Color(1f, 0.8f, 0.15f);
            var t = transform;

            // Paved plaza, three steps, and the throne on top
            LowPoly.Part(LowPoly.Prism(16), t, new Vector3(0, 0.005f, 0), new Vector3(GameData.ThroneRadius * 2f, 0.03f, GameData.ThroneRadius * 2f), new Color(0.6f, 0.56f, 0.46f));
            LowPoly.Part(LowPoly.Prism(8), t, Vector3.zero, new Vector3(5.2f, 0.3f, 5.2f), dark);
            LowPoly.Part(LowPoly.Prism(8), t, new Vector3(0, 0.3f, 0), new Vector3(4.2f, 0.3f, 4.2f), stone);
            LowPoly.Part(LowPoly.Prism(8), t, new Vector3(0, 0.6f, 0), new Vector3(3.2f, 0.3f, 3.2f), dark);
            LowPoly.Part(LowPoly.Box, t, new Vector3(0, 1.2f, 0), new Vector3(1.1f, 0.6f, 1.0f), stone);                      // seat
            LowPoly.Part(LowPoly.Box, t, new Vector3(0, 2.1f, -0.42f), new Vector3(1.1f, 1.8f, 0.2f), stone);                 // high back
            LowPoly.Part(LowPoly.Box, t, new Vector3(-0.5f, 1.65f, 0.05f), new Vector3(0.14f, 0.3f, 0.9f), dark);             // arm rests
            LowPoly.Part(LowPoly.Box, t, new Vector3(0.5f, 1.65f, 0.05f), new Vector3(0.14f, 0.3f, 0.9f), dark);
            LowPoly.Part(LowPoly.Box, t, new Vector3(0, 1.52f, 0), new Vector3(0.9f, 0.06f, 0.8f), new Color(0.55f, 0.1f, 0.12f)); // cushion
            for (int i = 0; i < 3; i++)                                                                                       // golden spikes
                LowPoly.Part(LowPoly.Cone(4), t, new Vector3(-0.35f + i * 0.35f, 3.0f, -0.42f), new Vector3(0.16f, 0.4f, 0.16f), gold);

            // Banner pole: the flag takes the colour of whoever holds the Throne
            LowPoly.Part(LowPoly.Box, t, new Vector3(1.6f, 2.5f, -1.6f), new Vector3(0.1f, 5f, 0.1f), new Color(0.32f, 0.21f, 0.12f));
            var flag = LowPoly.Part(LowPoly.Box, t, new Vector3(2.15f, 4.5f, -1.6f), new Vector3(1.1f, 0.7f, 0.04f), Neutral);
            flagRenderer = flag.GetComponent<Renderer>();

            // The capture ring on the ground
            var ring = LowPoly.Part(LowPoly.Ring, t, new Vector3(0, 0.04f, 0), new Vector3(GameData.ThroneRadius * 2f, 1f, GameData.ThroneRadius * 2f), Neutral);
            ringRenderer = ring.GetComponent<Renderer>();
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.IsGameOver) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (Owner != null && Owner.Defeated) LoseOwner();

            // Who has soldiers in the ring?
            present.Clear();
            foreach (var u in Unit.Active)
            {
                if (u == null || !u.IsAlive || !u.IsMilitary || u.Faction == null) continue;
                if (Entity.FlatDistance(u.Position, Position) > GameData.ThroneRadius) continue;
                present.TryGetValue(u.Faction, out int n);
                present[u.Faction] = n + 1;
            }
            Contested = present.Count > 1;

            if (present.Count == 1)
            {
                Faction f = null;
                foreach (var k in present.Keys) f = k;
                if (Owner == f) { Progress = Mathf.MoveTowards(Progress, 1f, dt / GameData.ThroneCaptureTime); Capturer = null; }
                else if (Owner != null)
                {
                    // Pull the owner's banner down first...
                    Capturer = f;
                    Progress -= dt / GameData.ThroneCaptureTime;
                    if (Progress <= 0f) { LoseOwner(); Capturer = f; }
                }
                else
                {
                    // ...then raise your own.
                    if (Capturer != f) { Capturer = f; Progress = 0f; }
                    Progress += dt / GameData.ThroneCaptureTime;
                    if (Progress >= 1f) Seize(f);
                }
            }
            else if (present.Count == 0 && Owner == null && Progress > 0f)
            {
                Progress = Mathf.Max(0f, Progress - dt / (GameData.ThroneCaptureTime * 2f)); // an abandoned capture slowly fades
                if (Progress <= 0f) Capturer = null;
            }
            else if (present.Count == 0 && Owner != null)
            {
                Progress = Mathf.MoveTowards(Progress, 1f, dt / GameData.ThroneCaptureTime);
                Capturer = null;
            }

            // The owner earns gold and counts toward victory (the clock stops while it's contested).
            if (Owner != null)
            {
                if (!Contested) HoldTime += dt;
                goldCarry += GameData.ThroneGoldPerSecond * dt;
                int whole = Mathf.FloorToInt(goldCarry);
                if (whole > 0) { Owner.AddResource(ResourceType.Gold, whole); goldCarry -= whole; }
            }

            UpdateColours();
        }

        void Seize(Faction f)
        {
            Owner = f;
            Capturer = null;
            Progress = 1f;
            HoldTime = 0f;
            int mins = Mathf.RoundToInt(GameData.ThroneHoldToWin / 60f);
            if (f.IsPlayer) HUD.Flash($"You hold the Throne! Keep it for {mins} minutes to win.", SoundId.Victory);
            else HUD.Flash($"{f.Name} has seized the Throne!", SoundId.Horn);
        }

        void LoseOwner()
        {
            if (Owner == null) return;
            if (Owner.IsPlayer) HUD.Flash("You have lost the Throne!", SoundId.Horn);
            else HUD.Flash($"{Owner.Name} has lost the Throne.", SoundId.Horn);
            Owner = null;
            Capturer = null;
            Progress = 0f;
            HoldTime = 0f;
        }

        void UpdateColours()
        {
            Color c = Owner != null ? Owner.Color
                    : Capturer != null ? Color.Lerp(Neutral, Capturer.Color, Progress)
                    : Neutral;
            if (Owner != null && Capturer != null) c = Color.Lerp(Neutral, Owner.Color, Progress); // being pulled down
            if (flagRenderer != null) flagRenderer.material.color = c;
            if (ringRenderer != null)
            {
                float pulse = Contested ? 0.5f + 0.5f * Mathf.Sin(Time.time * 8f) : 1f;
                ringRenderer.material.color = Color.Lerp(Neutral, c, pulse);
            }
        }

        /// <summary>One line for the HUD, e.g. "Held by House Morvane: 1:42 left".</summary>
        public string StatusText()
        {
            if (Contested) return "The Throne is contested!";
            if (Owner != null)
            {
                int left = Mathf.CeilToInt(HoldTimeLeft);
                string who = Owner.IsPlayer ? "You hold the Throne" : $"{Owner.Name} holds the Throne";
                if (Capturer != null) return $"{Capturer.Name} is pulling down {Owner.Name}'s banner";
                return $"{who}: wins in {left / 60}:{left % 60:00}";
            }
            if (Capturer != null) return $"{(Capturer.IsPlayer ? "You are" : Capturer.Name + " is")} taking the Throne: {Mathf.RoundToInt(Progress * 100)}%";
            return "The Throne is empty. Stand in its ring to claim it.";
        }
    }
}

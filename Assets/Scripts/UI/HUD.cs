using System.Linq;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// The on-screen interface, drawn with Unity's simple immediate-mode GUI (OnGUI).
    /// Top bar: resources. Bottom panel: what is selected and its buttons.
    /// Also health bars, the drag box, messages and the victory/defeat screen.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        const float TopBarHeight = 34f;
        const float PanelHeight = 150f;
        const float ReferenceHeight = 900f; // the UI is laid out for this screen height, then scaled

        static string flashText;
        static float flashUntil;

        Texture2D white;
        Minimap minimap;
        GUIStyle label, bigLabel, smallLabel, button;
        float scale = 1f;

        void Awake()
        {
            Instance = this;
            white = Texture2D.whiteTexture;
            minimap = new Minimap();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Show a short message in the middle of the screen (e.g. "Not enough resources").</summary>
        public static void Flash(string text, SoundId? sound = SoundId.Error)
        {
            flashText = text;
            flashUntil = Time.unscaledTime + 2f;
            if (sound.HasValue) SoundManager.PlayUI(sound.Value, 0.6f, 0.3f);
        }

        float W => Screen.width / scale;
        float H => Screen.height / scale;

        /// <summary>True when the mouse is over the HUD, so clicks there don't also hit the world.</summary>
        public bool IsPointerOverHUD(Vector2 screenPos)
        {
            float s = Mathf.Clamp(Screen.height / ReferenceHeight, 0.75f, 2.5f);
            float guiY = (Screen.height - screenPos.y) / s;
            return guiY < TopBarHeight || guiY > Screen.height / s - PanelHeight;
        }

        void EnsureStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
            label.normal.textColor = Color.white;
            smallLabel = new GUIStyle(label) { fontSize = 12, wordWrap = true };
            bigLabel = new GUIStyle(label) { fontSize = 44, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { fontSize = 13, wordWrap = true, richText = true };
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            var pc = PlayerController.Instance;
            if (gm == null || pc == null) return;
            EnsureStyles();

            // 1) World-space overlays in raw screen pixels
            GUI.matrix = Matrix4x4.identity;
            DrawHealthBars(pc);
            if (pc.DragIsBigEnough) DrawDragBox(pc.DragRect);

            // 2) Panels, scaled for the screen size
            scale = Mathf.Clamp(Screen.height / ReferenceHeight, 0.75f, 2.5f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            DrawTopBar(gm);
            if (gm.IsPaused) return; // the pause menu covers the rest
            DrawThroneBar();
            DrawBottomPanel(gm, pc);
            DrawHelp(pc);

            if (flashText != null && Time.unscaledTime < flashUntil)
            {
                var r = new Rect(W * 0.5f - 200, H - PanelHeight - 50, 400, 32);
                Box(r, new Color(0, 0, 0, 0.6f));
                GUI.Label(r, $"<color=#ffd966>{flashText}</color>", new GUIStyle(label) { alignment = TextAnchor.MiddleCenter });
            }

            if (gm.IsGameOver) DrawGameOver(gm);
        }

        // ---------- Pieces ----------

        void DrawTopBar(GameManager gm)
        {
            var me = gm.Player;
            Box(new Rect(0, 0, W, TopBarHeight), new Color(0.1f, 0.08f, 0.06f, 0.85f));
            int t = Mathf.FloorToInt(gm.GameTime);
            GUI.Label(new Rect(12, 7, 900, 24),
                $"<b>{me.Name}</b>     <color=#ffd34d>Gold: {me.Gold}</color>     <color=#c8915a>Wood: {me.Wood}</color>     " +
                $"<color=#e8d27a>Food: {me.Food}</color>     " +
                $"Population: {me.Population}/{GameData.PopulationCap}     Time: {t / 60}:{t % 60:00}     AI: {GameSettings.Difficulty}", label);
            var rivals = gm.Rivals.Select(r =>
                $"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(r.Color, Color.white, 0.35f))}>{(r.Defeated ? "<i>" + r.Name + " (fallen)</i>" : r.Name)}</color>");
            GUI.Label(new Rect(W - 520, 7, 510, 24), "Rivals: " + string.Join("   ", rivals),
                new GUIStyle(label) { alignment = TextAnchor.UpperRight });
        }

        void DrawBottomPanel(GameManager gm, PlayerController pc)
        {
            var panel = new Rect(0, H - PanelHeight, W, PanelHeight);
            Box(panel, new Color(0.1f, 0.08f, 0.06f, 0.85f));
            float mapSize = PanelHeight - 12;
            minimap.Draw(new Rect(6, panel.y + 6, mapSize, mapSize));
            var info = new Rect(mapSize + 20, panel.y + 10, 380, PanelHeight - 20);
            var buttons = new Rect(mapSize + 410, panel.y + 12, W - mapSize - 420, PanelHeight - 24);

            if (pc.PlacingType.HasValue)
            {
                var st = GameData.Buildings[pc.PlacingType.Value];
                GUI.Label(info, $"<b>Placing {st.Name}</b>\nLeft-click to place, right-click or Esc to cancel.\nHold Shift to place several.", label);
                return;
            }

            if (pc.SelectedResource != null)
            {
                var r = pc.SelectedResource;
                GUI.Label(info, $"<b>{r.DisplayName}</b>\nRemaining: {r.Amount} {r.Type}\n\nSelect peasants and right-click it to harvest.", label);
                return;
            }

            if (pc.Selected.Count == 0)
            {
                GUI.Label(info, "Nothing selected.\nLeft-click a unit or building, or drag a box around your units.", label);
                return;
            }

            if (pc.Selected.Count == 1)
            {
                var e = pc.Selected[0];
                string owner = e.Faction == gm.Player ? "Yours" : $"<color=#ff8080>{e.Faction.Name}</color>";
                string text = $"<b>{e.DisplayName}</b>   ({owner})\nHealth: {Mathf.CeilToInt(e.Health)} / {e.MaxHealth}";
                if (e is Unit u)
                {
                    text += $"\nAttack: {u.Damage:0.#}   Range: {u.Range:0.#}   Speed: {u.Stats.Speed}";
                    text += $"\nOrder: {u.Order}";
                    if (u.CarryAmount > 0) text += $"   Carrying {u.CarryAmount} {u.CarryType}";
                    if (u.IsRallied) text += "   <color=#ffd34d>Rallied!</color>";
                    if (u.Type == UnitType.Lord) text += "\n<size=12>Q Rally Cry: nearby soldiers deal 30% more damage and move faster for 10s.\nE Second Wind: nearby units recover 35% of their health.</size>";
                }
                else if (e is Building b)
                {
                    if (!b.IsComplete) text += $"\nConstruction: {Mathf.RoundToInt(b.BuildProgress01 * 100)}%  (right-click it with peasants to help)";
                    else if (b.QueueCount > 0)
                        text += $"\nTraining {GameData.Units[b.Queue[0]].Name}: {Mathf.RoundToInt(b.TrainProgress01 * 100)}%" +
                                $"\nQueue: {string.Join(", ", b.Queue.Select(q => GameData.Units[q].Name))}";
                    if (b.Researching.HasValue)
                        text += $"\nResearching {GameData.Upgrades[b.Researching.Value].Name}: {Mathf.RoundToInt(b.ResearchProgress01 * 100)}%";
                    if (b.Stats.IsDropOff) text += "\nPeasants drop off gold, wood and food here.";
                    if (b.FoodNode != null && b.IsComplete)
                        text += $"\nFarmers: {b.FoodNode.WorkerCount(b.Faction)}/{GameData.FarmWorkersPerFarm}  (right-click it with peasants)";
                    var upgrades = b.Stats.Researches.Where(x => b.Faction.HasUpgrade(x)).Select(x => GameData.Upgrades[x].Name).ToList();
                    if (upgrades.Count > 0) text += $"\nResearched: {string.Join(", ", upgrades)}";
                    if (b.Faction.IsPlayer)
                        foreach (var x in b.Stats.Researches.Where(x => !b.Faction.HasUpgrade(x)))
                            text += $"\n<size=12>{GameData.Upgrades[x].Name}: {GameData.Upgrades[x].Description}</size>";
                }
                GUI.Label(info, text, label);
            }
            else
            {
                var groups = pc.Selected.OfType<Unit>().GroupBy(u => u.Stats.Name).Select(g => $"{g.Count()} {g.Key}");
                GUI.Label(info, $"<b>{pc.Selected.Count} units selected</b>\n{string.Join(", ", groups)}", label);
            }

            DrawActionButtons(gm, pc, buttons);
        }

        void DrawActionButtons(GameManager gm, PlayerController pc, Rect area)
        {
            const float bw = 122, bh = 56, gap = 6;
            float x = area.x;
            var me = gm.Player;

            bool Button(string text, bool enabled)
            {
                var r = new Rect(x, area.y, bw, bh);
                x += bw + gap;
                bool prev = GUI.enabled;
                GUI.enabled = enabled;
                bool clicked = GUI.Button(r, text, button);
                GUI.enabled = prev;
                return clicked;
            }

            if (pc.HasPeasantsSelected)
            {
                foreach (var t in GameData.Buildable)
                {
                    var st = GameData.Buildings[t];
                    bool reqOk = !st.Requires.HasValue || me.HasCompleted(st.Requires.Value);
                    string req = reqOk ? "" : $"\n<color=#ff9999>needs {GameData.Buildings[st.Requires.Value].Name}</color>";
                    if (Button($"Build {st.Name} ({st.Hotkey})\n{GameData.CostText(st.CostGold, st.CostWood, 0)}{req}", reqOk))
                        pc.StartPlacement(t);
                }
            }

            var building = pc.SelectedOwnBuilding;
            if (building != null && building.IsComplete)
            {
                foreach (var t in building.Stats.Trains)
                {
                    var st = GameData.Units[t];
                    if (Button($"Train {st.Name} ({st.Hotkey})\n{GameData.CostText(st.CostGold, st.CostWood, st.CostFood)}", true))
                        pc.TrainFromSelected(t);
                }
                if (building.QueueCount > 0 && Button("Cancel last\n(refund)", true)) building.CancelLast();
                foreach (var u in building.Stats.Researches)
                {
                    var up = GameData.Upgrades[u];
                    if (me.HasUpgrade(u) || building.Researching == u) continue;
                    bool can = building.ResearchBlockReason(u) == null || building.ResearchBlockReason(u) == "Not enough resources";
                    if (Button($"{up.Name} ({up.Hotkey})\n{GameData.CostText(up.CostGold, up.CostWood, up.CostFood)}", can && !me.IsResearching(u)))
                        pc.ResearchFromSelected(u);
                }
                if (building.Researching.HasValue && Button("Cancel research\n(refund)", true)) building.CancelResearch();
                if (building.Stats.Trains.Length > 0)
                    GUI.Label(new Rect(area.x, area.y + bh + 8, 500, 40), "Right-click the ground to set a rally point.", smallLabel);
            }

            if (pc.HasMilitarySelected)
            {
                if (Button(pc.AttackMoveArmed ? "Click the map..." : "Attack-move (F)", !pc.AttackMoveArmed)) pc.ArmAttackMove();
            }

            var lord = pc.SelectedLord;
            if (lord != null)
            {
                float q = lord.RallyCooldownLeft, e = lord.SecondWindCooldownLeft;
                if (Button(q > 0 ? $"Rally Cry\n<size=11>ready in {Mathf.CeilToInt(q)}s</size>" : "<b>Rally Cry (Q)</b>\n<size=11>+30% damage, faster</size>", q <= 0))
                    pc.UseLordAbility(rally: true);
                if (Button(e > 0 ? $"Second Wind\n<size=11>ready in {Mathf.CeilToInt(e)}s</size>" : "<b>Second Wind (E)</b>\n<size=11>heal nearby units</size>", e <= 0))
                    pc.UseLordAbility(rally: false);
            }
        }

        /// <summary>Who holds the Throne, and how long until they win. Sits just under the top bar.</summary>
        void DrawThroneBar()
        {
            var throne = Throne.Instance;
            if (throne == null) return;
            var r = new Rect(W * 0.5f - 230, TopBarHeight + 6, 460, 30);
            Box(r, new Color(0, 0, 0, 0.55f));

            // Fill: capture progress, or how close the holder is to winning.
            float fill; Color c;
            if (throne.Owner != null && throne.Capturer == null)
            {
                fill = throne.HoldTime / GameData.ThroneHoldToWin;
                c = throne.Owner.Color;
            }
            else
            {
                fill = throne.Progress;
                c = throne.Owner != null ? throne.Owner.Color : throne.Capturer != null ? throne.Capturer.Color : Color.gray;
            }
            Box(new Rect(r.x + 3, r.y + 3, (r.width - 6) * Mathf.Clamp01(fill), r.height - 6), new Color(c.r, c.g, c.b, 0.75f));
            GUI.Label(r, $"<b>{throne.StatusText()}</b>", new GUIStyle(smallLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontSize = 13 });
        }

        void DrawHelp(PlayerController pc)
        {
            var r = new Rect(W - 300, TopBarHeight + 6, 292, 232);
            Box(r, new Color(0, 0, 0, 0.45f));
            GUI.Label(new Rect(r.x + 8, r.y + 4, r.width - 16, r.height - 8),
                "<b>Controls</b>\n" +
                "Left-click / drag: select\n" +
                "Right-click: move, attack, gather, build\n" +
                "Shift + click: add to selection\n" +
                "WASD / arrows / screen edge: move camera\n" +
                "Scroll: zoom    Space: go to your Keep\n" +
                "F: attack-move    H: select whole army\n" +
                "M: music on/off   P: pause\n" +
                "Z X C V B T G: build, train, research (see buttons)\n" +
                "R while placing a wall or gate: turn it\n" +
                "Q / E with your Lord selected: abilities\n" +
                "Minimap: left-click to look, right-click to move\n" +
                "Goal: destroy every enemy building, or hold the Throne.", smallLabel);
        }

        /// <summary>The victory / defeat screen, with a table of how every house did.</summary>
        void DrawGameOver(GameManager gm)
        {
            MenuUI.Begin();
            float W = MenuUI.W, H = MenuUI.H;
            MenuUI.Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));

            bool won = gm.Winner == gm.Player;
            var panel = new Rect(W * 0.5f - 400, H * 0.5f - 230, 800, 460);
            MenuUI.Panel(panel);
            GUI.Label(new Rect(panel.x, panel.y + 14, panel.width, 60),
                won ? "<color=#ffd34d>VICTORY</color>" : "<color=#ff5555>DEFEAT</color>", bigLabel);
            GUI.Label(new Rect(panel.x, panel.y + 74, panel.width, 26),
                gm.WonByThrone
                    ? (won ? "You held the Throne. The realm bows to you." : $"{gm.Winner.Name} held the Throne and rules the realm.")
                    : won ? "Every rival house has fallen. The throne is yours."
                    : gm.Winner != null ? $"{gm.Winner.Name} will take the throne." : "Your house has fallen.",
                MenuUI.Center);
            int t = Mathf.FloorToInt(gm.GameTime);
            GUI.Label(new Rect(panel.x, panel.y + 100, panel.width, 22),
                $"<size=13>{GameSettings.MapNames[(int)GameSettings.Map]} · {GameSettings.Difficulty} · {t / 60}:{t % 60:00} played</size>",
                MenuUI.Center);

            // Stats table
            string[] heads = { "House", "Trained", "Lost", "Kills", "Buildings lost", "Gathered" };
            float[] cols = { 0, 250, 345, 430, 515, 640 };
            float x = panel.x + 30, y = panel.y + 140;
            for (int c = 0; c < heads.Length; c++)
                GUI.Label(new Rect(x + cols[c], y, 140, 24), $"<b>{heads[c]}</b>", MenuUI.Header);
            y += 32;
            foreach (var f in gm.Factions)
            {
                MenuUI.Box(new Rect(x - 8, y - 2, panel.width - 44, 28), new Color(1, 1, 1, f.IsPlayer ? 0.08f : 0.03f));
                MenuUI.Box(new Rect(x, y + 4, 12, 18), f.Color);
                string name = f.Name + (f.IsPlayer ? " (you)" : "") + (f.Defeated ? "  <i>fallen</i>" : "");
                string[] vals = { name, f.UnitsTrained.ToString(), f.UnitsLost.ToString(), f.Kills.ToString(),
                                  f.BuildingsLost.ToString(), f.ResourcesGathered.ToString() };
                GUI.Label(new Rect(x + 20, y, 230, 26), vals[0], MenuUI.Label);
                for (int c = 1; c < vals.Length; c++)
                    GUI.Label(new Rect(x + cols[c], y, 120, 26), vals[c], MenuUI.Label);
                y += 32;
            }

            float by = panel.yMax - 70;
            if (MenuUI.Click(new Rect(panel.center.x - 250, by, 240, 46), "<b>Play again</b> (R)")) gm.Restart();
            if (MenuUI.Click(new Rect(panel.center.x + 10, by, 240, 46), "Main menu")) gm.Restart(toMenu: true);
        }

        void DrawHealthBars(PlayerController pc)
        {
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var e in Entity.All)
            {
                if (e == null || !e.IsAlive || !FogOfWar.PlayerCanSee(e)) continue;
                bool building = e is Building;
                bool show = pc.Selected.Contains(e) || Time.time - e.LastDamagedTime < 4f
                            || (e is Building b && !b.IsComplete);
                if (!show) continue;

                float height = building ? ((Building)e).Stats.ModelHeight * ((Building)e).BuildProgress01Visual + 0.8f : (e is Unit un && un.IsMounted ? 2.9f : 2.5f);
                Vector3 sp = cam.WorldToScreenPoint(e.Position + Vector3.up * height);
                if (sp.z <= 0) continue;
                float w = building ? 70f : 34f, h = 5f;
                var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y, w, h);
                float pct = Mathf.Clamp01(e.Health / e.MaxHealth);
                Box(r, Color.black);
                var fill = e.Faction.IsPlayer ? Color.Lerp(Color.red, Color.green, pct) : new Color(0.9f, 0.2f, 0.2f);
                Box(new Rect(r.x + 1, r.y + 1, (w - 2) * pct, h - 2), fill);
            }
        }

        void DrawDragBox(Rect screenRect)
        {
            // Mouse coordinates start at the bottom of the screen; GUI coordinates start at the top.
            var r = new Rect(screenRect.x, Screen.height - screenRect.yMax, screenRect.width, screenRect.height);
            Box(r, new Color(0.3f, 1f, 0.3f, 0.15f));
            Box(new Rect(r.x, r.y, r.width, 1), Color.green);
            Box(new Rect(r.x, r.yMax - 1, r.width, 1), Color.green);
            Box(new Rect(r.x, r.y, 1, r.height), Color.green);
            Box(new Rect(r.xMax - 1, r.y, 1, r.height), Color.green);
        }

        void Box(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = prev;
        }
    }
}

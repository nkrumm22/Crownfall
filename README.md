# Crownfall

A medieval real-time strategy (RTS) prototype made in Unity.

Three noble houses fight over an empty throne. You lead **House Ardent** (blue) against two
computer-controlled houses, **House Morvane** (red) and **House Thornwick** (purple), who also
fight each other. Gather gold, wood and food, raise buildings, research upgrades, train an army,
and destroy every rival building to win.

All art is original low-poly models generated in code (castles with towers and banners,
timber barracks, stables, pine and oak trees, rocky gold mines, and soldiers with shields,
spears, bows and horses in their house colours). Units have simple walk and attack animations.
You can swap in your own 3D models at any time (see "Using your own 3D models" below).

## What's in the prototype

- **Two maps** with three bases, gold mines (some contested in the middle) and forests.
- **4 unit types**
  | Unit | Trained at | Cost | Notes |
  |---|---|---|---|
  | Peasant | Keep | 50 gold, 10 food | Gathers resources and constructs buildings |
  | Spearman | Barracks | 60 gold, 20 wood, 25 food | Sturdy melee infantry |
  | Archer | Barracks | 40 gold, 50 wood, 20 food | Shoots arrows from range |
  | Knight | Stable | 120 gold, 40 wood, 50 food | Fast, strong cavalry |
- **6 buildings**: Keep (your town centre and drop-off point), Farm, Barracks, Stable (needs a Barracks), Watchtower (shoots nearby enemies), Blacksmith (needs a Barracks).
- **3 resources**: gold from mines, wood from trees, and food from farms. Every unit costs food,
  so build Farms (60 wood) and right-click them with peasants. Each farm fits 2 farmers and never runs out.
- **Upgrades** (researched once, last all game):
  | Upgrade | Where | Effect |
  |---|---|---|
  | Iron Tools | Keep | Peasants gather 30% faster and carry 15 instead of 10 |
  | Forged Blades | Blacksmith | Melee soldiers deal 25% more damage |
  | Plate Armor | Blacksmith | Soldiers take 20% less damage |
  | Fletching | Blacksmith | Archers and Watchtowers get +2 range and +2 damage |
- **Resource gathering**: peasants walk to a gold mine, tree or farm, fill up, carry the load back to the Keep, and repeat on their own.
- **Building**: pick a building, place it, and peasants build it up over time.
- **Pathfinding**: units plan routes around buildings, forests and gold mines (A* on a grid), and steer around other units standing in their way.
- **Fog of war**: you only see what your units and buildings can see. Unexplored land is black, places you've been are dimmed, and enemy units hide outside your sight. Enemy buildings stay on the map once spotted.
- **Minimap** in the bottom-left corner: left-click or drag to move the camera, right-click to send selected units.
- **Combat**: melee and ranged attacks, health bars, units fight back and auto-attack enemies that come close.
- **Two AI opponents** with three difficulty levels (Easy, Normal, Hard; shown in the top bar). Each one:
  - runs its own economy with farms, follows a build order and (on Normal and Hard) researches upgrades,
  - sends a scout around the map, and only attacks buildings it has actually discovered,
  - trains units that counter yours (spearmen against knights, knights against archers, archers against spearmen),
  - pulls its army home when raiders come close, and on Hard even arms its peasants,
  - picks the weakest-looking house to attack, retreats when a fight goes badly, and on Hard focuses fire.

  | Difficulty | First attack | Gathering speed | Extras |
  |---|---|---|---|
  | Easy | about 7 minutes | 80% | No upgrades, small waves |
  | Normal | about 4.5 minutes | 100% | Retreats from lost fights |
  | Hard | about 3 minutes | 125% | Keeps home guards, peasants defend, focus fire |

  The second house waits a minute longer before its first attack.
- **Counters**: spearmen deal 50% extra damage to knights (and Lords).
- **The Throne**: a stone throne on a plaza in the middle of every map. Move soldiers into its ring
  (with no enemy soldiers there) to capture it in about 12 seconds. While you hold it you earn
  2 gold a second, and if you hold it for **3 minutes** without losing it you win outright, even if your
  rivals still stand. Enemies standing in the ring pause the clock and pull your banner down. The bar under
  the top bar shows who holds it. The AI goes for it too, and drops everything to stop a rival who is close to winning.
- **Lords**: each house can train one Lord at its Keep (250 gold, 60 food, hotkey **C**). A strong mounted hero with two abilities:
  | Ability | Key | Effect | Cooldown |
  |---|---|---|---|
  | Rally Cry | **Q** | Soldiers within 10 m deal 30% more damage and move 20% faster for 10 s | 40 s |
  | Second Wind | **E** | Your units within 8 m recover 35% of their health | 50 s |
  If your Lord falls, you can train a new one. AI Lords use their abilities in battle.
- **Walls and gates** (built by peasants): a Wall (25 wood, **T**) or Gate (30 gold, 60 wood, **G**) is a 4 m piece that snaps
  end to end with the next one. Press **R** while placing to turn it. Hold **Shift** to keep placing. Gates swing open for
  your own units and stay shut for everyone else, so enemies have to break through.
- **Sound and music**: every sound effect and the looping medieval theme are synthesised in code
  (no audio files), including sword clashes, arrows, chopping, mining, hammering, horns and fanfares.
  Press **M** to toggle the music.
- **Game feel**: sparks and wood chips on hits, units flinch when struck and topple over when they die,
  buildings crumble into rubble with a cloud of dust, rings pop under selected units, a faint ring shows
  what's under the mouse, order markers shrink away, and a flag marks your rally point.
- **Main menu**: pick your house (Ardent, Morvane or Thornwick), the map, one or two rivals, and the difficulty.
  The houses you don't pick become your rivals.
- **Two maps**: *Three Crowns* (open fields, contested gold in the middle) and *Riverlands* (two rivers split
  the map into four quarters; armies must cross at the four bridges or the Throne's plaza in the middle).
- **Pause menu**: press **P** (or **Esc** with nothing selected) to freeze the game, change the volume,
  restart, go back to the main menu or quit.
- **Win / lose**: a house is defeated when it has no buildings left. Destroy every rival, or hold the Throne for 3 minutes, to win. The end screen
  shows each house's stats (units trained and lost, kills, buildings lost, resources gathered).
  Press **R** or click Play again for a rematch with the same settings.

## How to open and play it

1. **Install Unity Hub** from <https://unity.com/download> and sign in (the free Personal licence is fine).
2. In Unity Hub, go to **Installs → Install Editor** and install the latest **Unity 6** version
   (any Unity 6 / `6000.x` release should work).
3. **Download this project**: on GitHub click **Code → Download ZIP** and unzip it, or clone it with
   `git clone https://github.com/nkrumm22/Crownfall.git`.
4. In Unity Hub, go to **Projects → Add → Add project from disk** and choose the `Crownfall` folder
   (the one that contains `Assets` and `Packages`).
5. Open it. The first open takes a few minutes while Unity imports everything.
   - If Unity says the project was made with a different editor version, choose to open it with yours.
   - If it asks to **enable the new Input System backends** and restart, click **Yes**. (Either answer works.)
6. Unity automatically creates and opens `Assets/Scenes/Main.unity`. If you don't see it, use the menu
   **Crownfall → Open Main Scene**.
7. Press the **▶ Play** button at the top of the editor. Click inside the Game view so it gets your keyboard and mouse.

Tip: in the Game view, set **Play Maximized** (or pick a large resolution) so the HUD has room.

## Controls

| Action | How |
|---|---|
| Select a unit or building | Left-click |
| Select several units | Drag a box with the left mouse button |
| Add/remove from selection | Shift + left-click |
| Move / attack / gather / help build | Right-click the ground, an enemy, a resource or your unfinished building |
| Attack-move (fight anything on the way) | Select soldiers, press **F**, then left-click the map |
| Select your whole army | **H** |
| Build (with peasants selected) | Buttons at the bottom, or **V** Farm, **Z** Barracks, **X** Stable, **C** Watchtower, **B** Blacksmith, **T** Wall, **G** Gate |
| Train or research (with a building selected) | Buttons at the bottom, or **Z** / **X** / **C** |
| Farm for food | Select peasants and right-click your finished Farm |
| Set a rally point | Select a Barracks/Stable/Keep and right-click the ground |
| Move the camera | **WASD**, arrow keys, or push the mouse to the screen edge |
| Zoom | Mouse wheel |
| Music on/off | **M** |
| Look somewhere / send units far away | Left-click / right-click the minimap |
| Jump to your Keep | **Space** |
| Cancel / deselect | **Esc** or right-click |
| Pause menu (resume, restart, main menu, volume, quit) | **P**, or **Esc** with nothing selected |
| Place several buildings | Hold **Shift** while placing |
| Turn a wall or gate while placing | **R** |
| Lord abilities (Lord selected) | **Q** Rally Cry, **E** Second Wind |

**A good first game:** your 4 peasants start working automatically. Train 3–4 more peasants
from the Keep, build two Farms and put two peasants on each, then build a Barracks and a Watchtower.
Train a mix of Spearmen and Archers, add a Blacksmith for upgrades and a Stable for Knights,
survive the first waves, then attack-move into one rival base at a time. Purple is closer;
red is across the map.

## How the code is organised

Everything is plain C# in `Assets/Scripts`. There are no prefabs: `GameBootstrap` creates the
whole game from code when you press Play, which keeps things easy to read and change.

```
Assets/
  Scripts/
    Core/
      GameBootstrap.cs   Builds the map, bases, camera and managers at start
      GameManager.cs     Holds both houses, checks victory, restart, shared helpers
      GameSettings.cs    Menu choices (house, map, rivals, difficulty) and the AI's difficulty knobs
      Water.cs           Rivers and bridges (Riverlands map)
      Throne.cs          The capture point in the middle of the map
      GameData.cs        ALL the numbers: unit/building stats and costs (balance here!)
      Faction.cs         A house: its gold, wood, units and buildings
      GameInput.cs       Keyboard/mouse wrapper (works with either Unity input system)
      Shapes.cs          Makes placeholder art from primitive shapes
    Entities/
      Entity.cs          Base for anything with health that belongs to a house
      Unit.cs            Movement and orders: move, attack, attack-move, gather, build
      Building.cs        Construction, training queues, rally points, tower attacks
      ResourceNode.cs    Gold mines and trees
      Projectile.cs      Arrows
    Navigation/
      NavGrid.cs         The walkable/blocked grid and A* pathfinding
    Visibility/
      FogOfWar.cs        Which parts of the map you can see, and hiding enemies in the fog
    Audio/
      SoundBank.cs       Synthesises every sound effect and the music in code
      SoundManager.cs    Plays sounds (quieter when far away, silent in the fog)
    Effects/
      Fx.cs              Sparks, chips, dust, order markers, falling bodies, collapsing buildings
    Visuals/
      LowPoly.cs         Makes flat-shaded meshes (boxes, prisms, cones, roofs, rocks) and shared materials
      Models.cs          Builds every unit, building, tree and gold mine model
      UnitAnimator.cs    Walk and attack animations
    Player/
      PlayerController.cs  Selection, right-click orders, building placement, hotkeys
      RTSCameraController.cs  The top-down camera
    UI/
      HUD.cs             Resource bar, selection panel, buttons, health bars, end screen
      Minimap.cs         The minimap
      MenuUI.cs          Shared look for the menus (fonts, panels, buttons, volume sliders)
      MainMenu.cs        The title screen
      PauseMenu.cs       The pause menu
    AI/
      EnemyAI.cs         The computer opponent
  Editor/
    CrownfallSetup.cs    Creates the Main scene on first open (menu: Crownfall)
```

### Easy things to try changing

- **Balance**: edit the numbers in `GameData.cs` (health, damage, cost, training time).
- **AI difficulty**: tweak the numbers for each level in `AIProfile.For` in `GameSettings.cs`.
- **Map layout**: `CreateBase`, `CreateMiddle` (Three Crowns) and `CreateRiverlands` in `GameBootstrap.cs`.
- **House names, mottos and colours**: the `Houses` table in `GameSettings.cs`.
- **Upgrades**: the `Upgrades` table in `GameData.cs`.

## Using your own 3D models

You can replace any built-in model with a real one, for example from a free low-poly pack
(Kenney's CC0 kits at <https://kenney.nl/assets> or the Unity Asset Store):

1. Import the model into Unity and make a prefab from it.
2. Name the prefab exactly one of: `Peasant`, `Spearman`, `Archer`, `Knight`, `Keep`, `Barracks`,
   `Stable`, `Watchtower`, `GoldMine`, `Tree`.
3. Put it in the folder `Assets/Resources/CrownfallModels/` (create the folders if needed).
4. Press Play. The game uses your prefab instead of the built-in model.

Tips: the prefab's origin should sit on the ground at its centre, facing +Z. Size it to match the
footprint in `GameData.cs` (for example the Keep is 6 x 6 metres). Any material with `TeamColor`
in its name is painted in the owner's house colour. Custom unit models don't get the built-in
walk animation.

## Known limits (it's a prototype)

- Pathfinding is grid-based and units only avoid each other locally, so big armies in tight gaps
  can still jostle a bit.
- The AI houses ignore fog of war (they always know where you are).
- No saving yet.
- To see the whole map while testing, select `Crownfall Game` during Play and untick **Fog Enabled** on the Fog Of War component.
- The UI uses Unity's simple built-in `OnGUI` system; a later version could move to UI Toolkit or uGUI.

## Ideas for next steps

1. Siege units and walls.
2. A main menu with difficulty settings and a choice of how many AI houses.
3. Alliances and diplomacy between houses.

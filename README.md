# Crownfall

A medieval real-time strategy (RTS) prototype made in Unity.

Two rival noble houses fight over an empty throne. You lead **House Ardent** (blue)
against the computer-controlled **House Morvane** (red). Gather gold and wood, raise
buildings, train an army, and destroy every enemy building to win.

All art is original low-poly models generated in code (castles with towers and banners,
timber barracks, stables, pine and oak trees, rocky gold mines, and soldiers with shields,
spears, bows and horses in their house colours). Units have simple walk and attack animations.
You can swap in your own 3D models at any time (see "Using your own 3D models" below).

## What's in the prototype

- **One map** with two bases in opposite corners, gold mines and forests.
- **4 unit types**
  | Unit | Trained at | Cost | Notes |
  |---|---|---|---|
  | Peasant | Keep | 50 gold | Gathers resources and constructs buildings |
  | Spearman | Barracks | 60 gold, 20 wood | Sturdy melee infantry |
  | Archer | Barracks | 40 gold, 50 wood | Shoots arrows from range |
  | Knight | Stable | 120 gold, 40 wood | Fast, strong cavalry |
- **4 buildings**: Keep (your town centre and drop-off point), Barracks, Stable (needs a Barracks first), Watchtower (shoots nearby enemies).
- **Resource gathering**: peasants walk to a gold mine or tree, fill up, carry the load back to the Keep, and repeat on their own.
- **Building**: pick a building, place it, and peasants build it up over time.
- **Pathfinding**: units plan routes around buildings, forests and gold mines (A* on a grid), and steer around other units standing in their way.
- **Fog of war**: you only see what your units and buildings can see. Unexplored land is black, places you've been are dimmed, and enemy units hide outside your sight. Enemy buildings stay on the map once spotted.
- **Minimap** in the bottom-left corner: left-click or drag to move the camera, right-click to send selected units.
- **Combat**: melee and ranged attacks, health bars, units fight back and auto-attack enemies that come close.
- **AI opponent**: runs its own economy, follows a build order, trains an army, defends its base and sends bigger attack waves over time (the first wave comes after about 3½ minutes).
- **Win / lose**: a house is defeated when it has no buildings left. Press **R** to play again.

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
| Build (with peasants selected) | Buttons at the bottom, or **Z** Barracks, **X** Stable, **C** Watchtower |
| Train (with a building selected) | Buttons at the bottom, or **Z** / **X** |
| Set a rally point | Select a Barracks/Stable/Keep and right-click the ground |
| Move the camera | **WASD**, arrow keys, or push the mouse to the screen edge |
| Zoom | Mouse wheel |
| Look somewhere / send units far away | Left-click / right-click the minimap |
| Jump to your Keep | **Space** |
| Cancel / deselect | **Esc** or right-click |
| Place several buildings | Hold **Shift** while placing |

**A good first game:** put your 4 peasants to work (they start working automatically), train 2–3 more
peasants from the Keep, build a Barracks and a Watchtower, then train a mix of Spearmen and Archers.
Get a Stable for Knights, defend the first enemy wave, then attack-move into the red base.

## How the code is organised

Everything is plain C# in `Assets/Scripts`. There are no prefabs: `GameBootstrap` creates the
whole game from code when you press Play, which keeps things easy to read and change.

```
Assets/
  Scripts/
    Core/
      GameBootstrap.cs   Builds the map, bases, camera and managers at start
      GameManager.cs     Holds both houses, checks victory, restart, shared helpers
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
    AI/
      EnemyAI.cs         The computer opponent
  Editor/
    CrownfallSetup.cs    Creates the Main scene on first open (menu: Crownfall)
```

### Easy things to try changing

- **Balance**: edit the numbers in `GameData.cs` (health, damage, cost, training time).
- **AI difficulty**: select the `Crownfall Game` object while playing, or edit the defaults at the top of
  `EnemyAI.cs` (`firstAttackTime`, `firstWaveSize`, `waveGrowth`).
- **Map layout**: `CreateBase` and `CreateMiddle` in `GameBootstrap.cs`.
- **House names and colours**: `GameManager.Awake`.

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
- The AI opponent ignores fog of war (it always knows where you are).
- No sound or saving yet.
- To see the whole map while testing, select `Crownfall Game` during Play and untick **Fog Enabled** on the Fog Of War component.
- The UI uses Unity's simple built-in `OnGUI` system; a later version could move to UI Toolkit or uGUI.

## Ideas for next steps

1. More units (siege engines), upgrades, and a population/farm system.
2. A main menu and difficulty settings.

# IsoBot Sokoban — Isometric Grid-Based Puzzle Game (Unity 6 URP)

An isometric floating-island Sokoban puzzle game built in **Unity 6 (6000.6.x)** with **Universal Render Pipeline (URP)** and the **Unity Input System**. Guide the blue robot across carved stone sky islands, push directional wooden crates onto glowing pressure-plate circuits, unlock sliding barriers, and enter the glowing Exit Portal within the move limit!

## Core Gameplay & Mechanics
- **Grid-Based Isometric Movement**: Smooth animated tile-by-tile movement via **WASD**, **Arrow Keys**, **Mouse/Touch Swipe**, or **Click/Tap an Adjacent Tile**.
- **Directional Pushable Crates**: Wooden crates feature bold arrows on top showing allowed push directions:
  - **One-way arrow (`→`)**: Can only be pushed in the arrow's direction.
  - **Bi-directional arrow (`↔`)**: Can be pushed back and forth along one axis.
  - **Omni cross (`✦`)**: Can be pushed in all four cardinal directions.
- **Glowing Pressure Plates, Circuit Lines & Sliding Gates**: Pushing the right crate onto a target tile energizes the floor circuit lines, drops locked steel gates into the floor, and unlocks the glowing Exit Portal archway.
- **Move Limit, Par Stars & Multi-Step Undo**: Every level enforces a fixed move limit (e.g., `MOVES: 00 / 12`), awards 1–3 stars based on Par moves, and supports full multi-step **Undo (`Z`)** and instant **Restart (`R`)**.
- **5 Handcrafted Progressive Levels**:
  1. **Level 01 — First Circuit** (`7×7`): Directional crates, green pressure plate, circuit lines, sliding gates, and Exit Portal.
  2. **Level 02 — Double Lock** (`7×7`): Dual green switches, bi-directional crates, and staged inner & portal gates.
  3. **Level 03 — Cracking Stone** (`7×7`): **Fragile Floor tiles** that crumble and collapse into the sky once you step off them.
  4. **Level 04 — Chromatic Circuit** (`7×7`): **Color-Coded Red & Blue Crates & Targets** — match each box to its color-coded pressure plate.
  5. **Level 05 — Sky Citadel** (`8×8`): Grand finale combining directional crates, Red/Blue/Green switches, fragile tiles, and dual staged gates.

## Controls
| Action | Input |
|---|---|
| Move / Push Crate (Camera-Relative) | `W A S D` / `Arrow Keys` / `On-Screen D-Pad` / `Click Adjacent Tile` / `Swipe` |
| Rotate Camera | `Q` / `E` keys, **Right-Click Drag** (free orbit/tilt), or Bottom-Right `< Q` / `E >` buttons |
| Zoom Camera | **Mouse Scroll Wheel**, `+` / `-` keys, or Bottom-Right `+` / `-` buttons |
| Reset Camera / Follow Toggle | `C` key (Reset View), Bottom-Right `CAM` button, or Pause Menu **Camera Follow: ON/OFF** |
| Undo Last Move | `Z` or Top-Right **UNDO** button |
| Restart Level | `R` or Top-Right **RESTART** button |
| Pause & Settings | `Esc` or Top-Right **Pause (`||`)** button |

## Project Structure
```text
Assets/
├── Generated/            # Persisted Edit-Mode meshes, textures & materials (visible in Scene View!)
├── Materials/            # PastelSky skybox material
├── Scenes/
│   └── IsoBotPuzzle.unity  # Main playable game scene (Build Settings index 0)
├── Scripts/
│   ├── Audio/            # SynthAudioManager (procedural PCM sound effects & ambient pad)
│   ├── Core/             # IsoPalette, IsoTypes, LevelCatalog (5 verified levels)
│   ├── Editor/           # IsoBotSceneBuilder (Tools > IsoBot Sokoban > Build Complete Game)
│   ├── Gameplay/         # SokobanGameManager (grid logic, rules, undo stack, VFX, saves)
│   ├── Shaders/          # PastelSkyGradient.shader, PortalEnergy.shader
│   ├── UI/               # IsoHudController (HUD, Title, Level Select, Pause, Victory)
│   └── Visuals/          # ProceduralMeshes, ProceduralTextures, Robot/Crate/Tile/Gate/Portal/Circuit/Camera
└── Settings/             # URP Renderer & IsoBotVolumeProfile (ACES Tonemapping + HDR Bloom)
Packages/                 # Unity Package Manager manifest & lockfile
ProjectSettings/          # Unity project & build settings
```

## How to Open & Run
1. Open the project folder in **Unity Hub** using **Unity 6000.6.3f1** (or compatible Unity 6 URP version).
2. Open `Assets/Scenes/IsoBotPuzzle.unity`.
3. Press **Play** in the Unity Editor (or rebuild the scene any time via **Tools → IsoBot Sokoban → Build Complete Game**).

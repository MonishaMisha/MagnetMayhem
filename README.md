# Magnet Mayhem

A short playable ad made in Unity. Drag the magnet over the conveyor belt to grab scrap metal, avoid the bombs and glass, and drop the parts into the crusher to build a robot before time runs out.

## Requirements

- Unity **6000.3.9f1** (Unity 6) with WebGL Build Support

## Getting started

1. Open the project in Unity.
2. Open `Assets/MagnetMayhem/Scenes/MagnetMayhem.unity` and press Play.

## Building

- **Magnet Mayhem → 2. Build WebGL + Single-file Playables** builds the game and exports the ad files.
- **Magnet Mayhem → 3. Re-export Single-file Playables from last build** exports the ad files again without rebuilding.

Output:

- `Builds/WebGL/`: the regular WebGL build
- `Builds/Playable/`: single HTML files for each ad network (generic, Google, Meta, MRAID)

Command line build:

```
Unity -batchmode -quit -buildTarget WebGL -executeMethod MagnetMayhem.EditorTools.PlayableBuilder.BuildFromCommandLine
```

## Tips

- Add `?autoplay=1` to the page URL to have the game play itself.
- Gameplay values (round length, belt speed, spawn rates, store links) are in `GameConfig`.

## Project layout

```
Assets/MagnetMayhem/
  Art/        materials, meshes, shaders, sprites
  Data/       item definitions and prefab catalog
  Prefabs/    items, effects, finale robot and monster
  Scenes/     MagnetMayhem.unity (main scene)
  Plugins/    WebGL bridge to the ad network
  Scripts/
    Runtime/  game code
    Editor/   build tools
```

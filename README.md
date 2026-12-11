# RosterTip

**Download:** [railroadermods.com/mod/rostertip](https://railroadermods.com/mod/rostertip) (virus-scanned releases), or install and keep it updated with the [Switchyard mod manager](https://github.com/jamesplotts/switchyard).

Source: https://github.com/jamesplotts/rostertip
Mod Catalog: https://jamesplotts.github.io/railroader-mods/#mod=rostertip

A Railroader mod for the 0.6 "Maintenance of Way" built-in mod loader. Hover an engine in the **Engine Roster** to see its whole train at a glance.

- The engine's whole train is drawn as a row of car icons, styled like Map Enhancer's map: the game's locomotive icon for engines, and an outlined box for each car, colored by where it's going. A train of more than 24 cars is drawn instead as rows of small pips, the game's own tiles from the train display under an engine's name, still colored by destination.
- Under the icons, the callout lists:
  - the engine's model and train;
  - its ETA: for an engine in AE Waypoint mode, the arrival time (game time) and the distance left, `ETA: 14:32, 2.3 mi to waypoint`; otherwise `ETA: No Waypoint Set`. The ETA uses the train's speed averaged over about 20 seconds, shows `∞` when the AE speed is set to 0 and `--:--` when the train is stopped. In multiplayer only the host has it;
  - its fuel and water (from its tender for a steam engine);
  - the train's cars, tons and length, and how many cars are loaded and empty;
  - the steepest grade the train's engines can pull it up at 10 mph. That grade uses the same rating as the game's own tonnage chart (3 lb/ton rolling resistance, 20 lb/ton per 1% of grade, and a 15° curve);
  - where the cars are going, colored like the Tab tags.
- The callout is styled like the Tab tags and colored by the engine's tag color. The roster's own small tooltips on that row (model, crew, status) are turned off so the two don't stack.

RosterTip used to be part of [PipTip](https://github.com/jamesplotts/piptip) (up to 0.3.0). PipTip now works only on the car pips under the selected engine, and the two can be used together.

## Install

1. In Railroader, turn on **Preferences > Features > Experimental > Allow Unsafe DLL Mods**, then restart the game.
2. Unzip `RosterTip_<version>.zip` into `Documents\Railroader\Mods\`. You should end up with `Mods\RosterTip\` holding `Info.json`, `RosterTip.dll` and `0Harmony.dll`.
   - On Linux with Proton, that's the same folder inside the game's prefix: `steamapps/compatdata/1683150/pfx/drive_c/users/steamuser/Documents/Railroader/Mods/`.
3. On the main menu, open **Mods** and enable RosterTip.

## Build

You need the .NET SDK (6 or later) and the game installed. The project compiles against the game's own DLLs, and none of them are committed.

```sh
cp Paths.user.example Paths.user   # then set GameDir (and ModDevDir) for your machine
dotnet build RosterTip/RosterTip.csproj              # Debug: copies the mod to ModDevDir
dotnet build RosterTip/RosterTip.csproj -c Release   # writes bin/RosterTip_<version>.zip
```

Debug builds go to `Documents\Railroader\ModDev\RosterTip`, which the game loads as a development pack. The game only loads a rebuilt DLL after a restart. The version number is set in `Directory.Build.props`.

## How it works

- The engine roster rows are `UI.EngineRoster.EngineRosterRow`. A Harmony postfix on `Refresh` adds a `RosterHover` component to each one, which handles the pointer events.
- The callout is a copy of the Tab tag's callout prefab (only its look: the Tab tags themselves aren't touched), drawn on the game's tooltip canvas. If that prefab ever goes missing, the mod falls back to the game's plain tooltip callout.
- The patched method isn't part of the supported modding API. If a game update changes it, RosterTip logs `patching failed, mod inactive` in Player.log and leaves the game alone.

## Changes

- **0.1.1:** an engine running to an AE waypoint gets an ETA line in its callout, with the distance left.
- **0.1.0:** first release.

## License

MIT. Harmony (`0Harmony.dll`) is MIT-licensed, by Andreas Pardeike; its license is in `LICENSE-Harmony.txt`.

# Brewing Hub

Know what a barrel will brew before you start it. Brewing Hub adds a fourth column to the brewing barrel screen. It shows the best barrel of each drink you can make from your bag and home storage, what each drink is for, the numbers for every food you can brew with, and every barrel in your base. As you fill a barrel, it shows the quality, the drink, the bottles and the brewing time, with one-click changes that make a better drink or one more bottle.

## Features

- **Brew now**: the best barrel of Strong, Average and Poor drink you can make, with the bottles, the quality, the brewing time and where each food comes from. Food that spoils within a day is marked. Each barrel makes the most bottles from the fewest foods, with as little satiety left over as possible, so when you have Watermelons, a few of them can be the whole barrel. The same food in one storage shows as one line. Load moves what's in the barrel back to your bag, then fills it from your bag and storages. If two foods make an equally good barrel, the one closest to spoiling goes in, or the freshest if you prefer (setting `FillSpoilingFirst`). Spoiled food is never used.
- **Quality as you fill**: under the barrel you see its quality (total morale divided by total satiety), the quality the next drink up starts at, how much satiety is left over and how much more fills the next bottle. A barrel that holds only the foods of one brew recipe, like corn alone, shows the drink that recipe makes, with its bottle size and brewing time. Brew now never fills a barrel that way. The Aged Brew bonus is counted too: it makes the next drink up and takes longer. The three drink names on the brewing screen also show the quality range for each drink.
- **One-click changes**: when adding or taking out a food would make a better drink or one more bottle, a button for it shows above the start button, with what the barrel would make after the change. Added food comes from your bag or storage.
- **Recipes**: each drink with its quality range, its description, the best foods for it, what it is used in and how many relief requests ask for it. Your talents' effect on brewing time and satiety per bottle is listed too.
- **Ingredients**: every food you can brew with, with its satiety, morale, quality, how many it takes for one bottle, how many you have, and how many more would take the barrel to the next drink. Search, filter by raw food or food you have, and sort by satiety, quality or how many you have. Click a row to put one in the barrel.
- **Barrels**: every brewing barrel in your base, what it is brewing, the time left, and a Collect button on finished ones.
- **Collect and brew again**: on a finished barrel, one button takes the bottles, fills the barrel again and starts the same drink. A "Brew again when collected" switch does the same thing whenever the barrel's bottles are taken, however you take them. The switch lasts until you leave the game. Brew again only repeats Poor, Average and Strong drinks. A barrel that made a brew recipe's drink, like Craft Beer from corn, is collected and left empty.
- **Put bottles away** (setting `PutBottlesAway`, off by default): when you collect a barrel, every bottle of that drink in your bag moves to a home storage that already holds it.
- You get a toast when a barrel finishes or starts brewing again.
- The UI size setting in Exiled's Toolkit (`UiScale`) makes the Brewing Hub column bigger or smaller, up to the point where the whole brewing screen still fits. The quality line, the one-click changes and the buttons under the barrel stay at the game's size. Brewing Hub's `UiScale` setting under Interface sets a size for this mod alone. At 0, the default, it follows the Toolkit's size.

Brewing Hub adds nothing to your save and does not edit game files. You can remove it at any time.

## Requirements

- Survival Log 1.2.24806. Built for this version. A game update can break it until the mod is updated.
- The [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12), the BepInEx 6 (IL2CPP) build for the game.
- Optional: [Stacking](https://www.nexusmods.com/survivallog/mods/74). Brewing Hub moves food Stacking made stackable one unit at a time, the way Stacking expects. Without Stacking, nothing changes.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.38.0 or newer. Brewing Hub does not load without it. It shows Brewing Hub's messages as toasts, applies settings changed on the Mod Manager's Mods screen without a restart, and its UI size setting sizes the Brewing Hub column.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `BrewingHub-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-BrewingHub/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/93).
4. Extract the zip into the game folder. It holds a `BepInEx` folder, so the DLL lands in the right place. When asked, merge the folders. The result should be:
   `C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\BrewingHub.dll`

## Uninstall

Delete `BrewingHub.dll` from the `BepInEx\plugins` folder. For a clean slate, also delete `BepInEx\config\com.dev.survivallog.brewinghub.cfg` and, if it exists, `BepInEx\brewing-hub.log`.

## Configuration

Settings live in `BepInEx\config\com.dev.survivallog.brewinghub.cfg`, created the first time the game starts with the mod. See [CONFIG.md](CONFIG.md) for every setting.

## Troubleshooting

Built against BepInEx `6.0.0-be.788`.

Check `BepInEx\LogOutput.log` for `===== Brewing Hub 0.3.12 started`. A line starting with `could not` means part of the mod does not work on this game version.

The mod's text follows the game's language: English, Chinese, Korean, Japanese, Russian or French. Korean, Japanese, Russian and French are machine translations and need Exiled's Toolkit 0.47.0 or later. The game has no French pack, so to get French, pick it in the Toolkit's `Language` setting.

## Known issues

- The "Brew again when collected" switch is not saved, so it turns off when you leave the game.
- The Barrels tab can collect a finished barrel but cannot fill or start one. Open the barrel for that.

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). When reporting a bug, attach `BepInEx\LogOutput.log` and, if you turned on `LogToFile`, `BepInEx\brewing-hub.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

Check out my [Survival Log wiki](https://sldb.core-directive.com/en/) for items, crafting, maps and more.

## Build

This is a BepInEx 6 IL2CPP plugin. It compiles against BepInEx and the game's IL2CPP interop assemblies, so a game install with BepInEx set up and started once is required. Those assemblies come from the game and are not part of this repo. The .NET 8 SDK is required.

```
dotnet build src/BrewingHub -c Release -p:GameDir="C:\path\to\Survival Log"
```

`GameDir` is the game folder. The default in the project file is a local path you will almost certainly need to override. Compiling also needs Exiled's Toolkit 0.38.0 or newer: point `-p:ToolkitDll="C:\path\to\ExiledToolkit.dll"` at its DLL. The output DLL is at `src\BrewingHub\bin\Release\BrewingHub.dll`.

The unit tests cover the brewing math, the planner and the page script, and need nothing from the game:

```
dotnet test tests/BrewingHub.Tests
```

## License

MIT. Copyright (c) 2026 AnExiledDev. See [LICENSE](LICENSE).

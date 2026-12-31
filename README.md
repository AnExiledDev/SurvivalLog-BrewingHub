# Brewing Hub

Know what a barrel will brew before you start it. Brewing Hub gives the brewing barrel a new screen. Every drink you can brew is a card with how many bottles your food makes. Pick one to see what goes in, how long it takes and what the drink is for, then fill and start the barrel with one click. As you fill a barrel by hand, it shows the quality, the drink, the bottles and the brewing time, with one-click changes that make a better drink or one more bottle. Every barrel in your base is in a row along the bottom.

## Features

- **Every drink on one screen**: Strong, Average and Poor Alcohol and the drinks made from one food, like Craft Beer from corn. Each card shows the bottles your food makes and how long it takes. The cards with a green edge can be made right now from your bag and home storages.
- **The best barrel of each drink**: pick a card to see what goes in and where it comes from, the quality, the time and how many bottles you already have. Each barrel makes the most bottles from the fewest foods, with as little satiety left over as possible, so when you have Watermelons, a few of them can be the whole barrel. Food that spoils within a day is marked. If two foods make an equally good barrel, the one closest to spoiling goes in, or the freshest if you prefer (setting `FillSpoilingFirst`). Spoiled food is never used.
- **Load**: moves what's in the barrel back to your bag, then fills it from your bag and storages. "Load and start" starts the barrel too.
- **What each drink is for**: its description, the best foods for it, what it is used in and how many relief requests ask for it. Your talents' effect on brewing time and satiety per bottle is listed too.
- **Quality as you fill**: under the barrel you see its quality (total morale divided by total satiety), the quality the next drink up starts at, how much satiety is left over and how much more fills the next bottle. A barrel that holds only the foods of one brew recipe, like corn alone, shows the drink that recipe makes, with its bottle size and brewing time. The Aged Brew bonus is counted too: it makes the next drink up and takes longer. The three drink names on the brewing screen also show the quality range for each drink.
- **One-click changes**: when adding or taking out a food would make a better drink or one more bottle, a button for it shows under the barrel, with what the barrel would make after the change. Added food comes from your bag or storage.
- **Ingredients**: every food you can brew with, with its satiety, morale, quality, how many it takes for one bottle, how many you have, how many more would take the barrel to the next drink, and when it spoils if that is within three days. Search, filter by raw food or food you have, and sort by satiety, quality or how many you have. Click a row to put one in the barrel.
- **Every barrel in your base**: in a row along the bottom, finished ones first, with what each is brewing and the time left. Collect a finished one from there, or fill and start an empty one with the drink you picked.
- **Collect and brew again**: on a finished barrel, one button takes the bottles, fills the barrel again and starts the same drink. A "Brew again when collected" switch does the same thing whenever the barrel's bottles are taken, however you take them. The switch lasts until you leave the game.
- **Put bottles away** (setting `PutBottlesAway`, off by default): when you collect a barrel, every bottle of that drink in your bag moves to a home storage that already holds it.
- You get a toast when a barrel finishes or starts brewing again.
- With [Storage Hub](https://www.nexusmods.com/survivallog/mods/75) 0.19.0 or later, its bag column takes the place of the bag, so you can move food from any storage without leaving the screen.
- The UI size setting in Exiled's Toolkit (`UiScale`) makes the middle of the screen bigger or smaller, up to the point where the whole brewing screen still fits. Brewing Hub's `UiScale` setting under Interface sets a size for this mod alone. At 0, the default, it follows the Toolkit's size.

Brewing Hub adds nothing to your save and does not edit game files. You can remove it at any time.

## Requirements

- Survival Log 1.3.25706. Built for this version. A game update can break it until the mod is updated.
- The [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12), the BepInEx 6 (IL2CPP) build for the game.
- Optional: [Stacking](https://www.nexusmods.com/survivallog/mods/74). Brewing Hub moves food Stacking made stackable one unit at a time, the way Stacking expects. Without Stacking, nothing changes.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.51.0 or newer. Brewing Hub does not load without it. It shows Brewing Hub's messages as toasts, applies settings changed on the Mod Manager's Mods screen without a restart, and its UI size setting sizes the brewing screen.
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

Check `BepInEx\LogOutput.log` for `===== Brewing Hub 0.4.0 started`. A line starting with `could not` means part of the mod does not work on this game version.

The mod's text follows the game's language: English, Chinese, Korean, Japanese, Russian, French or Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The game has no French pack, so to get French, pick it in the Toolkit's `Language` setting.

## Known issues

- The "Brew again when collected" switch is not saved, so it turns off when you leave the game.

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). When reporting a bug, attach `BepInEx\LogOutput.log` and, if you turned on `LogToFile`, `BepInEx\brewing-hub.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

Check out my [Survival Log wiki](https://sldb.core-directive.com/en/) for items, crafting, maps and more.

## Build

This is a BepInEx 6 IL2CPP plugin. It compiles against BepInEx and the game's IL2CPP interop assemblies, so a game install with BepInEx set up and started once is required. Those assemblies come from the game and are not part of this repo. The .NET 8 SDK is required.

```
dotnet build src/BrewingHub -c Release -p:GameDir="C:\path\to\Survival Log"
```

`GameDir` is the game folder. The default in the project file is a local path you will almost certainly need to override. Compiling also needs Exiled's Toolkit 0.51.0 or newer: point `-p:ToolkitDll="C:\path\to\ExiledToolkit.dll"` at its DLL. The output DLL is at `src\BrewingHub\bin\Release\BrewingHub.dll`.

The unit tests cover the brewing math, the planner and the page script, and need nothing from the game:

```
dotnet test tests/BrewingHub.Tests
```

## License

MIT. Copyright (c) 2026 AnExiledDev. See [LICENSE](LICENSE).

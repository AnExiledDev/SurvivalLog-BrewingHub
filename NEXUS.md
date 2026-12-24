Name: Brewing Hub
Summary: A better brewing barrel screen. See the best barrel of each drink you can make from your food, the quality and bottles as you fill, and one-click changes for a better drink or one more bottle. Load fills the barrel from your bag and storages. It also lists what each drink is for, each food's numbers and every barrel you own. Six languages.

Description (BBCode):
[center][img]https://sldb.core-directive.com/media/save/1-save-safe.png[/img][/center]

Know what a barrel will brew before you start it. Brewing Hub adds a column to the brewing barrel screen. It shows the best barrel of each drink you can make from your bag and home storages, what each drink is for, the numbers for every food you can brew with, and every barrel in your base. As you fill a barrel, it shows the quality, the drink, the bottles and the brewing time, with one-click changes that make a better drink or one more bottle.

[size=5]Main features[/size]
[list]
[*][b]Brew now[/b]: the best barrel of Strong, Average and Poor drink you can make, with the bottles, the quality, the brewing time and where each food comes from. Food that spoils within a day is marked. Each barrel makes the most bottles from the fewest foods, with as little satiety left over as possible, so when you have Watermelons, a few of them can be the whole barrel. The same food in one storage shows as one line. Load moves what's in the barrel back to your bag, then fills it from your bag and storages. If two foods make an equally good barrel, the one closest to spoiling goes in, or the freshest if you prefer (setting [font=Courier New]FillSpoilingFirst[/font]). Spoiled food is never used.[/*]
[*][b]Quality as you fill[/b]: under the barrel you see its quality (total morale divided by total satiety), the quality the next drink up starts at, how much satiety is left over and how much more fills the next bottle. A barrel that holds only the foods of one brew recipe, like corn alone, shows the drink that recipe makes, with its bottle size and brewing time. Brew now never fills a barrel that way. The Aged Brew bonus is counted too: it makes the next drink up and takes longer.[/*]
[*][b]One-click changes[/b]: when adding or taking out a food would make a better drink or one more bottle, a button for it shows above the start button, with what the barrel would make after the change. Added food comes from your bag or storage.[/*]
[*][b]Recipes[/b]: each drink with its quality range, its description, the best foods for it, what it is used in and how many relief requests ask for it, plus your talents' effect on brewing time and satiety per bottle.[/*]
[*][b]Ingredients[/b]: every food you can brew with, with its satiety, morale, quality, how many it takes for one bottle, how many you have, and how many more would take the barrel to the next drink. Search, filter and sort. Click a row to put one in the barrel.[/*]
[*][b]Barrels[/b]: every brewing barrel in your base, what it is brewing, the time left, and a Collect button on finished ones.[/*]
[*][b]Collect and brew again[/b]: on a finished barrel, one button takes the bottles, fills the barrel again and starts the same drink. A "Brew again when collected" switch does the same thing whenever the barrel's bottles are taken. The switch lasts until you leave the game. Brew again only repeats Poor, Average and Strong drinks. A barrel that made a brew recipe's drink, like Craft Beer from corn, is collected and left empty.[/*]
[*][b]Put bottles away[/b] (setting [font=Courier New]PutBottlesAway[/font], off by default): when you collect a barrel, every bottle of that drink in your bag moves to a home storage that already holds it.[/*]
[/list]
You get a message when a barrel finishes or starts brewing again. The UI size setting in Exiled's Toolkit (UiScale) makes the Brewing Hub column bigger or smaller, up to the point where the whole brewing screen still fits. Brewing Hub's own UiScale setting sets a size for this mod alone.

Brewing Hub adds nothing to your save and does not edit game files. You can remove it at any time.

Works in English, Chinese, Korean, Japanese, Russian and French. Korean, Japanese, Russian and French are machine translations and need Exiled's Toolkit 0.47.0 or later. The game has no French pack, so to get French, pick it in the Toolkit's Language setting.

[center][img]https://sldb.core-directive.com/img/mods-banner.jpg[/img]
[size=4][url=https://www.nexusmods.com/survivallog/mods/73]Get Mod Manager[/url] to set up all your mods in game  |  [url=https://sldb.core-directive.com/en/]Open the Survival Log wiki[/url] for items, recipes and maps[/size][/center]

[size=5]Requirements[/size]
[list]
[*]Survival Log 1.2.24806. A game update can break it until the mod is updated.[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/12]BepInEx for Survival Log[/url]. Install it first.[/*]
[*]Optional: [url=https://www.nexusmods.com/survivallog/mods/74]Stacking[/url]. Brewing Hub moves food Stacking made stackable one unit at a time, the way Stacking wants it. Without Stacking, nothing changes.[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/61]Exiled's Toolkit[/url] 0.38.0 or newer. Brewing Hub does not load without it. It shows Brewing Hub's messages as toasts, applies settings changed on the Mod Manager's Mods screen without a restart, and its UI size setting sizes the Brewing Hub column.[/*]
[*]Optional: [url=https://www.nexusmods.com/survivallog/mods/73]Mod Manager[/url]. With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file.[/*]
[/list]

[size=5]Installation[/size]
[list=1]
[*]Install [url=https://www.nexusmods.com/survivallog/mods/12]BepInEx[/url] [i](if no other mods were installed before, start the game once so BepInEx finishes setup, then quit)[/i].[/*]
[*]Install Exiled's Toolkit the same way.[/*]
[*]Download the zip from the Files tab.[/*]
[*]Extract it into the game folder (the folder with [font=Courier New]SurvivalLog.exe[/font]). The zip holds a BepInEx folder, so the DLL lands in the right place. When asked, merge the folders. The result should be:
[code]C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\BrewingHub.dll[/code][/*]
[/list]

[size=5]Uninstall[/size]
Delete [font=Courier New]BrewingHub.dll[/font] from the [font=Courier New]BepInEx\plugins[/font] folder.

[size=5]Configuration[/size]
To change which food Load uses first, or whether bottles are put away, edit [font=Courier New]BepInEx\config\com.dev.survivallog.brewinghub.cfg[/font] while the game is closed, or use the Mod Manager's Mods screen. Every setting is listed in [url=https://github.com/AnExiledDev/SurvivalLog-BrewingHub/blob/main/CONFIG.md]CONFIG.md[/url], and the cfg file explains each one in English and Chinese.

[size=5]Feedback[/size]
Found a bug or have an idea? Come say hi in the [url=https://discord.gg/pDrQtqbZgb]unofficial modding Discord for Survival Log[/url], or post in this page's Posts tab. For bugs, please include [font=Courier New]BepInEx\LogOutput.log[/font] and, if you turned on [font=Courier New]LogToFile[/font], [font=Courier New]BepInEx\brewing-hub.log[/font].
To reach me directly, message [b]exiled.dev[/b] on Discord. You can find me in the [url=https://discord.gg/pDrQtqbZgb]unofficial modding Discord[/url] and the [url=https://discord.gg/MZGg4gQAUe]official Survival Log Discord[/url]. I'm also on X as [url=https://x.com/AnExiledDev]@AnExiledDev[/url]. My mods are on the [url=https://steamcommunity.com/id/AnExiledDev/myworkshopfiles?appid=4164790]Steam Workshop[/url] too.

[size=5]Source and license[/size]
Open source under MIT: [url=https://github.com/AnExiledDev/SurvivalLog-BrewingHub]github.com/AnExiledDev/SurvivalLog-BrewingHub[/url]

[line]
[size=5]简体中文[/size]

开桶之前就知道能酿出什么。Brewing Hub 在游戏的酿酒桶界面加入一栏，显示用背包和家中储物能酿出的每种酒的最佳一桶、每种酒和它的用途、每种可酿食材的数值，以及基地里的所有酿酒桶。装桶时会显示品质、酿出的酒、瓶数和酿造时间，并有一键改进按钮，让酒更好或多出一瓶。

[size=5]主要功能[/size]
[list]
[*][b]现在能酿[/b]：用你的食材能酿出的烈性、普通和劣质酒的最佳一桶，显示瓶数、品质、酿造时间和每种食材的位置。一天内会变质的食材会标出。每一桶都用最少的食材装出最多的瓶数，剩下装不满一瓶的饱腹也最少，所以有西瓜时，一桶只放几个西瓜就够了。同一储物里的同一种食材只显示为一行。「放入」会先把桶里的食材取回背包，再从背包和储物装桶。两种食材能酿出一样好的一桶时，默认优先放入快变质的那种，也可改为优先放入最新鲜的（设置 [font=Courier New]FillSpoilingFirst[/font]）。变质的食材不会被使用。[/*]
[*][b]装桶时显示品质[/b]：酿酒桶下方显示这桶的品质（总心态除以总饱腹）、下一种更好的酒从多少品质开始、多出多少饱腹，以及再加多少饱腹能多装一瓶。桶里只有某个酿酒配方的食材时（比如只放玉米），会显示这个配方酿出的酒，以及它的每瓶饱腹和酿造时间。「现在能酿」不会这样装桶。「陈年佳酿」的加成也会算进去：酒会好一档，酿造时间更长。[/*]
[*][b]一键改进[/b]：加入或取出一种食材能让酒更好或多出一瓶时，开始按钮上方会出现对应的按钮，并标出改完后能酿出什么。加入的食材来自背包或储物。[/*]
[*][b]酒谱[/b]：每种酒的品质范围、说明、最适合的食材、可用于什么，以及有多少个救济委托需要它，并列出天赋对酿造时间和每瓶所需饱腹的影响。[/*]
[*][b]食材[/b]：每种可酿食材的饱腹、心态、品质、一瓶需要几份、你有多少，以及再加几份能让这桶升到下一种酒。可搜索、筛选和排序。点击一行可放一份进桶。[/*]
[*][b]酿酒桶[/b]：基地里的所有酿酒桶、正在酿什么、还剩多久，酿好的桶有「取出」按钮。[/*]
[*][b]取出并再酿一桶[/b]：酿好的桶上，一个按钮就能取出酒瓶、重新装桶，并开始酿同一种酒。打开「取出后再酿一桶」开关后，无论怎样取出这个桶的酒瓶，都会自动这样做。离开游戏后开关关闭。再酿一桶只会酿劣质、普通和烈性这三种酒。按酿酒配方酿酒的桶（比如只放玉米酿的精酿啤酒）只会取出酒瓶，不会再装桶。[/*]
[*][b]自动收酒[/b]（设置 [font=Courier New]PutBottlesAway[/font]，默认关闭）：取出一桶酒时，背包里所有这种酒都会移到已经放有这种酒的家中储物里。[/*]
[/list]
酿酒桶酿好或重新开始酿造时会弹出提示。可以用 Exiled's Toolkit 的界面大小设置（UiScale）放大或缩小 Brewing Hub 这一栏，最大放到整个酿酒界面仍能完整显示为止。还可以用 Brewing Hub 自己的 UiScale 设置单独调整本模组的大小。

Brewing Hub 不会向存档添加任何内容，也不会修改游戏文件，可以随时移除。

支持英文、中文、韩文、日文、俄文和法文。韩文、日文、俄文和法文是机器翻译，需要 Exiled's Toolkit 0.47.0 或更高版本。游戏没有法语翻译包，想用法语请在 Toolkit 的「Language」设置中选择。

[url=https://www.nexusmods.com/survivallog/mods/73]获取 Mod Manager[/url]，在游戏里设置所有模组。[url=https://sldb.core-directive.com/zh/]打开 Survival Log 维基[/url]，物品、配方、地图一查就有。

[size=5]前置要求[/size]
[list]
[*]Survival Log 1.2.24806。游戏更新后模组可能暂时失效，直到模组更新为止。[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/12]BepInEx for Survival Log[/url]，请先安装。[/*]
[*]可选：[url=https://www.nexusmods.com/survivallog/mods/74]Stacking[/url]。Brewing Hub 会按 Stacking 的规则，把它变成可堆叠的食材一份一份放入桶中。未安装 Stacking 时不受影响。[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/61]Exiled's Toolkit[/url] 0.38.0 或更新版本。没有它本模组不会加载。它把 Brewing Hub 的消息显示为弹出提示，让在 Mod Manager 的模组界面修改的设置无需重启游戏即可生效，它的界面大小设置还能调整 Brewing Hub 这一栏的大小。[/*]
[*]可选：[url=https://www.nexusmods.com/survivallog/mods/73]Mod Manager[/url]。装了它，可以在游戏里它的「模组」界面修改每项设置，并看到每项的说明，不用打开配置文件。[/*]
[/list]

[size=5]安装[/size]
[list=1]
[*]安装 [url=https://www.nexusmods.com/survivallog/mods/12]BepInEx[/url] [i]（如果之前没有装过其他模组，先启动一次游戏，让 BepInEx 完成初始化，然后退出）[/i]。[/*]
[*]用同样的方式安装 Exiled's Toolkit。[/*]
[*]在「文件」页下载压缩包。[/*]
[*]把压缩包解压到游戏目录（[font=Courier New]SurvivalLog.exe[/font] 所在的文件夹）。压缩包里带有 BepInEx 文件夹，DLL 会自动放到正确位置。如果提示合并文件夹，选择合并。解压后应为：
[code]C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\BrewingHub.dll[/code][/*]
[/list]

[size=5]卸载[/size]
从 [font=Courier New]BepInEx\plugins[/font] 文件夹中删除 [font=Courier New]BrewingHub.dll[/font]。

[size=5]配置[/size]
如需修改放入食材的顺序或是否自动收酒，请在游戏关闭时编辑 [font=Courier New]BepInEx\config\com.dev.survivallog.brewinghub.cfg[/font]，或使用 Mod Manager 的模组界面。配置文件中每项设置都有中文说明，完整说明见 [url=https://github.com/AnExiledDev/SurvivalLog-BrewingHub/blob/main/CONFIG.md]CONFIG.md[/url]（英文）。

[size=5]反馈[/size]
发现 bug 或有好点子？欢迎来 [url=https://discord.gg/pDrQtqbZgb]Survival Log 非官方模组 Discord[/url] 打个招呼，或在这里留言。报告 bug 时，请附上 [font=Courier New]BepInEx\LogOutput.log[/font]，如果打开了 [font=Courier New]LogToFile[/font]，也请附上 [font=Courier New]BepInEx\brewing-hub.log[/font]。
想直接联系我，可以在 Discord 上给 [b]exiled.dev[/b] 发消息，我在 [url=https://discord.gg/pDrQtqbZgb]Survival Log 非官方模组 Discord[/url] 和 [url=https://discord.gg/MZGg4gQAUe]Survival Log 官方 Discord[/url] 里。也可以在 X 上找我：[url=https://x.com/AnExiledDev]@AnExiledDev[/url]。我的模组也发布在 [url=https://steamcommunity.com/id/AnExiledDev/myworkshopfiles?appid=4164790]Steam 创意工坊[/url]。

[size=5]源代码与许可[/size]
基于 MIT 许可开源：[url=https://github.com/AnExiledDev/SurvivalLog-BrewingHub]github.com/AnExiledDev/SurvivalLog-BrewingHub[/url]

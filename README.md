# Beaver Engineering

Beaver Engineering is a Timberborn mod for the very late game: motors, batteries, a power plant that grows piece by piece and a tower that shares out scarce power, so that a few beavers can do the work of many. For Folktails and Iron Teeth.

[Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3865946383) · [mod.io page](https://mod.io/g/timberborn/m/beaver-engineering) · [All my Timberborn mods](https://github.com/IsaacMujica/timberborn-mods)

![A Folktails power plant with a control hall, two generators, a gatehouse and a gas dome](pictures/01-power-plant-folktails.jpg)

## What it does for players

- Put a motor against a workshop or mine and its beavers do 2, 4 or 8 times the work.
- Build a power plant on a floor of riveted plates, up to 4,000 hp in one machine.
- Put parts against a generator for more power, less fuel or fewer operators.
- Stack batteries on each other, and build a dam with a wheel inside.
- Decide which buildings stop first when power runs short.

## Requirements

- Timberborn 1.1.2.9 or newer
- Optional: [Mod Settings](https://steamcommunity.com/sharedfiles/filedetails/?id=3283831040) 1.1.1 or newer, to change the settings

No other mod is needed.

## Motors

| Building | Faction | Size | Workers | Cost | Science |
|---|---|---|---|---|---|
| Electricians' Hall | Both | 4 × 3 × 4 | 5 | 100 planks, 50 gears, 40 metal blocks | 5,000 |
| Motor Mk I | Both | 2 × 1 × 2 |  | 20 gears, 10 metal blocks | 2,500 |
| Motor Mk II | Both | 2 × 1 × 2 |  | 40 treated planks, 40 gears, 25 metal blocks | 8,000 |
| Motor Mk III | Both | 2 × 1 × 2 |  | 100 treated planks, 80 gears, 60 metal blocks | 15,000 |

| Motor | Work of the beavers | Power of building and motor together | Motor points for each worker place |
|---|---|---|---|
| Mk I | 2 times | 2.5 times | 1 |
| Mk II | 4 times | 6.25 times | 2 |
| Mk III | 8 times | 15.6 times | 4 |

- A motor helps one workshop or mine, and one motor is enough for it. Its back, the side with the belt, must touch the building. While you place or select a motor, coloured squares show that side: green with a workshop or mine there, orange without.
- A building that uses little or no power counts as 50 hp for each worker place.
- Motors only help beavers, not bots, and not the making of science.
- Each electrician at work gives 8 motor points. A settlement can use 80 at most, one less for every beaver or bot above 60, and never less than 40.

![The three motors at three lumber mills, with the Electricians' Hall and a Grid Tower](pictures/03-motors.jpg)

![Motor Mk III and its window](pictures/04-motor-window.jpg)

## Power plant

Generators stand on **Machine Floor**. Lay the floor first: a machine waits until all of it is finished, and a floor under a machine can't be removed. It comes in three sizes, and you can drag to lay many pieces at once. Pieces that touch make one plant. The Template Maker makes the Riveted Plates for it, two from a metal block and a plank.

| Generator | Faction | Size | Makes | Uses in a full day | Cost | Science |
|---|---|---|---|---|---|---|
| Biofuel Generator | Folktails | 4 × 4 × 3 | 750 hp | 30 biofuel | 30 treated planks, 40 gears, 35 metal blocks | 3,000 |
| Boiled Water Generator | Both | 4 × 4 × 3 | 750 hp | 4.5 logs, 13.5 water | 30 treated planks, 40 gears, 35 metal blocks | 3,000 |
| Boosted Fermenting Generator | Both | 4 × 4 × 3 | 750 hp | 4 carrots, 1 catalyst (Folktails) or 4 kohlrabi, 1 extract (Iron Teeth) | 30 treated planks, 40 gears, 35 metal blocks | 1,000 |
| Canola Generator | Iron Teeth | 4 × 4 × 3 | 750 hp | 4.8 canola oil | 30 treated planks, 40 gears, 35 metal blocks | 3,000 |
| Fermenting Generator | Both | 4 × 4 × 3 | 750 hp | 12 carrots (Folktails) or 12 kohlrabi (Iron Teeth) | 30 treated planks, 40 gears, 35 metal blocks | 3,000 |
| Large Biofuel Generator | Folktails | 8 × 8 × 8 | 4,000 hp | 160 biofuel | 150 treated planks, 200 gears, 180 metal blocks | 10,000 |
| Large Boiled Water Generator | Both | 8 × 8 × 8 | 4,000 hp | 24 logs, 72 water | 150 treated planks, 200 gears, 180 metal blocks | 10,000 |
| Large Canola Generator | Iron Teeth | 8 × 8 × 8 | 4,000 hp | 19.2 canola oil | 150 treated planks, 200 gears, 180 metal blocks | 10,000 |
| Large Fermenting Generator | Both | 8 × 8 × 8 | 4,000 hp | 21.3 carrots, 5.33 catalyst (Folktails) or 21.3 kohlrabi, 5.33 extract (Iron Teeth) | 150 treated planks, 200 gears, 180 metal blocks | 10,000 |
| Medium Biofuel Generator | Folktails | 8 × 4 × 5 | 1,800 hp | 72 biofuel | 70 treated planks, 90 gears, 80 metal blocks | 6,000 |
| Medium Boiled Water Generator | Both | 8 × 4 × 5 | 1,800 hp | 10.8 logs, 32.4 water | 70 treated planks, 90 gears, 80 metal blocks | 6,000 |
| Medium Canola Generator | Iron Teeth | 8 × 4 × 5 | 1,800 hp | 9.6 canola oil | 70 treated planks, 90 gears, 80 metal blocks | 6,000 |
| Medium Fermenting Generator | Both | 8 × 4 × 5 | 1,800 hp | 9.6 carrots, 2.4 catalyst (Folktails) or 9.6 kohlrabi, 2.4 extract (Iron Teeth) | 70 treated planks, 90 gears, 80 metal blocks | 6,000 |

A generator burns only as much as the grid needs. The fuel in the table is for a whole day at full power.

![An Iron Teeth power plant](pictures/02-power-plant-iron-teeth.jpg)

### Helpers of the plant

| Building | Faction | Size | Workers | Cost | Science |
|---|---|---|---|---|---|
| Boiler House | Both | 4 × 4 × 5 |  | 30 treated planks, 20 gears, 40 metal blocks | 3,000 |
| Plant Control Hall | Both | 4 × 4 × 3 | 4 | 40 treated planks, 30 gears, 30 metal blocks | 1,000 |
| Cooling Tower | Both | 4 × 4 × 4 |  | 80 planks, 20 gears, 25 metal blocks | 3,000 |
| Crew Room | Both | 4 × 4 × 4 | 2 | 60 planks, 20 treated planks, 10 gears | 2,000 |
| Fuel Store | Both | 4 × 4 × 3 |  | 40 logs, 60 planks, 10 gears | 1,000 |
| Fuel Tank | Both | 4 × 4 × 4 |  | 40 treated planks, 30 metal blocks | 1,000 |
| Gas Dome | Both | 4 × 4 × 3 |  | 40 planks, 20 treated planks, 15 metal blocks | 1,500 |
| Machine Floor | Both | 4 × 4 × 1 |  | 10 logs, 10 planks, 16 riveted plates | 500 |
| Medium Machine Floor | Both | 2 × 2 × 1 |  | 3 logs, 3 planks, 4 riveted plates | 0 |
| Small Machine Floor | Both | 1 × 1 × 1 |  | 1 log, 1 plank, 1 riveted plate | 0 |
| Repair Shop | Both | 4 × 4 × 3 | 1 | 50 planks, 40 gears, 40 metal blocks | 4,000 |
| Template Maker | Both | 2 × 3 × 3 | 1 | 30 planks, 20 gears, 15 metal blocks | 500 |

- **Plant Control Hall** and **Crew Room**: each operator keeps 4,000 hp of generators going.
- **Boiler House**: boiled water generators burn 30% fewer logs. **Cooling Tower**: they use half the water. **Repair Shop**: all fuel generators give 10% more power. One of each is enough for a plant.
- **Fuel Store** and **Fuel Tank** hand fuel and water to the generators without haulers.
- **Gas Dome** keeps up to 18,000 hph of gas for a Fermenting Generator, and stands on its roof.

### Parts for your generators

Set a part with its back against a generator to make that one better. A small generator has room for one, a medium one for two and a large one for four. A part can't block the generator's door.

| Building | Faction | Size | Workers | Uses in a full day | Cost | Science |
|---|---|---|---|---|---|---|
| Log Firebox | Folktails | 2 × 2 × 3 |  | 2 logs | 15 treated planks, 15 gears, 20 metal blocks | 2,500 |
| Blower | Iron Teeth | 2 × 2 × 3 |  | 0.5 grease | 15 gears, 15 metal parts, 20 metal blocks | 2,500 |
| Straw Jacket | Folktails | 2 × 2 × 3 |  |  | 30 planks, 10 treated planks, 5 metal blocks | 2,000 |
| Heat Coil | Iron Teeth | 2 × 2 × 3 |  |  | 15 metal parts, 5 metal blocks | 2,000 |
| Drip Minder | Folktails | 2 × 2 × 3 |  | 0.5 gears | 20 planks, 30 gears, 10 metal blocks | 3,500 |
| Steam Governor | Iron Teeth | 2 × 2 × 3 |  | 0.25 grease | 20 gears, 20 metal parts, 10 metal blocks | 3,500 |
| Drying Loft | Folktails | 2 × 4 × 3 | 1 |  | 40 planks, 20 gears, 10 metal blocks | 3,000 |
| Hot Room | Iron Teeth | 2 × 4 × 3 | 1 |  | 30 planks, 20 gears, 15 metal parts | 3,000 |
| Reed Screen | Folktails | 2 × 2 × 3 |  |  | 30 planks, 10 treated planks | 1,500 |
| Sealed Cabin | Iron Teeth | 2 × 2 × 3 |  |  | 20 metal parts, 10 metal blocks | 1,500 |

- **Log Firebox** and **Blower** add 250 hp each.
- **Straw Jacket** and **Heat Coil** save 25% of the fuel for up to 1,000 hp of the generator. They don't fit a generator that boils water, which has the Boiler House for this.
- **Drip Minder** and **Steam Governor** let 1,000 hp of the generator run without an operator, but at most half of a larger one.
- **Drying Loft** makes treated planks or paper and **Hot Room** treated planks or coffee, without power. The generator must run at half power or more, and only one of them can use its heat. A motor does not help them.
- **Reed Screen** at a Froth Mill and **Sealed Cabin** at a Badwater Engine keep its worker from falling ill.

![Folktails: a Log Firebox and a Straw Jacket at a medium generator, a Drying Loft at a small one](pictures/09-generator-parts-folktails.jpg)

![Iron Teeth: a Blower and a Heat Coil at a medium generator, a Hot Room at a small one](pictures/10-generator-parts-iron-teeth.jpg)

### Ways and joints

| Building | Faction | Size | Workers | Cost | Science |
|---|---|---|---|---|---|
| Corner Room | Both | 2 × 2 × 4 |  | 15 planks, 6 gears | 500 |
| Covered Corridor | Both | 4 × 2 × 3 |  | 25 planks, 6 gears | 500 |
| Gatehouse | Both | 4 × 4 × 5 |  | 60 planks, 10 gears, 15 metal blocks | 1,500 |
| Sky Bridge | Both | 6 × 2 × 3 |  | 50 planks, 8 gears, 10 metal blocks | 1,500 |
| Stair Tower | Both | 2 × 2 × 5 |  | 30 planks, 10 logs | 500 |

They join floors and roofs into one plant and carry its power. Beavers climb the Stair Tower and cross the Sky Bridge.

![A Stair Tower and a Sky Bridge between two roofs](pictures/07-stairs-and-sky-bridge.jpg)

## Rivers

| Building | Faction | Size | Workers | Makes | Cost | Science |
|---|---|---|---|---|---|---|
| Badwater Engine | Iron Teeth | 4 × 6 × 5 | 1 | 3,000 hp | 200 gears, 150 metal parts, 100 metal blocks | 3,000 |
| Dam Wheel House | Both | 3 × 2 × 3 |  | 600 hp | 60 treated planks, 40 gears, 30 metal blocks | 3,000 |
| Froth Mill | Folktails | 4 × 6 × 5 | 1 | 3,000 hp | 200 gears, 150 treated planks, 100 metal blocks | 3,000 |

- **Dam Wheel House** holds back one level of water. What runs over its sill turns the wheel: 600 hp for each cubic metre a second.
- **Badwater Engine** and **Froth Mill** give up to 3,000 hp, more when the river is dirtier. The engine burns a few logs and the mill uses catalyst. A beaver has a 0.3% chance to fall ill in each hour of work there, unless a Reed Screen or Sealed Cabin protects it. Bots are safe.

## Batteries

| Building | Faction | Size | Stores | Cost | Science |
|---|---|---|---|---|---|
| Tub Battery | Folktails | 4 × 4 × 4 | 48,000 hph | 200 planks, 100 gears, 40 metal blocks | 1,000 |
| Reservoir Tub | Folktails | 4 × 4 × 3 | 36,000 hph | 160 planks, 60 gears, 25 metal blocks | 0 |
| Coil Battery | Iron Teeth | 4 × 4 × 3 | 36,000 hph | 60 planks, 60 metal parts, 70 metal blocks | 1,000 |
| Weight Tower | Both | 4 × 4 × 5 | 65,000 hph | 120 planks, 100 gears, 95 metal blocks | 1,500 |
| Roofed Tub Battery | Folktails | 4 × 4 × 7 | 48,000 hph | 220 planks, 100 gears, 40 metal blocks | 1,000 |
| Roofed Reservoir Tub | Folktails | 4 × 4 × 6 | 36,000 hph | 180 planks, 60 gears, 25 metal blocks | 0 |
| Roofed Coil Battery | Iron Teeth | 4 × 4 × 5 | 36,000 hph | 80 planks, 60 metal parts, 70 metal blocks | 1,000 |
| Roofed Weight Tower | Both | 4 × 4 × 9 | 65,000 hph | 140 planks, 100 gears, 95 metal blocks | 1,500 |

Another battery or a tank can stand on top. Each of the four also exists as a separate building with a roof: Roofed Tub Battery, Roofed Reservoir Tub, Roofed Coil Battery and Roofed Weight Tower. They store the same, and nothing fits on their roof. A Reservoir Tub stands on a Tub Battery or on another Reservoir Tub.

![Stacked batteries and a large generator, Folktails](pictures/05-large-wheel-and-batteries-folktails.jpg)

![Stacked batteries and a large generator, Iron Teeth](pictures/06-large-wheel-and-batteries-iron-teeth.jpg)

## Grid Tower

| Building | Faction | Size | Workers | Cost | Science |
|---|---|---|---|---|---|
| Grid Tower | Both | 2 × 2 × 4 |  | 20 gears, 20 metal blocks | 750 |

When power runs short and the batteries are below a fifth, the tower stops the least important buildings of its grid. They start again one by one when there is power to spare. You rank groups of buildings as vital, normal or spare, and you can give a single building its own rank. The tower also tells motors to rest when the stores are full, or to leave materials for builders. It sends an automation signal while it holds something back.

![A Grid Tower and its order](pictures/08-grid-tower-window.jpg)

The "Group" row in this picture comes from another mod.

## How it works

The game's own workshops keep doing the work. When a workshop makes progress, its motor adds its share on top. All generators, batteries and wheels are nodes of the game's power grid.

There are no patches. What is saved: the order of the Grid Tower and its marks, the charge of batteries, gas in domes, and which workshop a motor belongs to.

## Settings

With Mod Settings installed:

| Setting | At first |
|---|---|
| Motors need electricians | On |
| Limit motor points by settlement size | On |
| Fuel generators need operators | On |
| Beavers can fall ill at badwater engines | On |

## Works with other mods

- **[Better Toolbar](https://steamcommunity.com/sharedfiles/filedetails/?id=3860876701)** 0.6.8 or newer: the buildings go into the game's Power group, with filters for motors, batteries and the power plant. Without it they have a toolbar group of their own.
- **[Package Beaver](https://steamcommunity.com/sharedfiles/filedetails/?id=3865357342)** 0.4.0.0 or newer gives electricians, plant workers, badwater workers and plate makers a hat.
- **[Better Statistics](https://steamcommunity.com/sharedfiles/filedetails/?id=3863612334)**: filters and details for motors, plants and held back buildings.
- **[Beaver Library](https://steamcommunity.com/sharedfiles/filedetails/?id=3865763618)**: experienced electricians give more motor points. A motor does not multiply what experience adds to the work of the beavers beside it, and its window shows the number that is left.

### For modders
`BeaverEngineering.Api.Motors.Drives(workplace)` tells whether a motor adds work there. A workshop of another mod can have a motor without doing anything, if it uses the game's `Manufactory` and `Workplace`.

## Removing the mod

Save once with the mod installed, then remove it. In that save:

- batteries are written as the game's Gravity Batteries,
- a Dam Wheel House is written as a solid block of levees. It holds the water but closes the outflow, so the river can rise and run over lower walls beside it,
- a building that carries something on its roof is written as platforms,
- the others disappear.

If you put the mod back before you save again, everything returns. The list is in [removal/standins.txt](removal/standins.txt). Keep a copy of your save.

In the game, a town of each faction opened without the mod. What takes the place of each building is described from the code.

## Build it yourself

You need the .NET SDK and your own copy of Timberborn. Their files are not included here. The projects target .NET Standard 2.1. Point them at the Steam library that holds the game:

```
dotnet build BeaverEngineering.csproj -c Release -o out -p:SteamLibrary="C:/Program Files (x86)/Steam"
dotnet build stubs/ModSettings.Core.csproj -c Release -o out/stub -p:SteamLibrary="C:/Program Files (x86)/Steam"
dotnet build optional/BeaverEngineering.ModSettings.csproj -c Release -o out/settings -p:SteamLibrary="C:/Program Files (x86)/Steam" -p:ModSettingsDirectory="<full path>/out/stub" -p:EngineeringAssembly="<full path>/out/BeaverEngineering.dll"
dotnet build removal/SafeRemoval.csproj -c Release -o out/removal -p:SteamLibrary="C:/Program Files (x86)/Steam" -p:AssemblyName=BeaverEngineering.SafeRemoval -p:StandInMap=standins.txt
```

Copy the `BeaverEngineering` folder to `Documents/Timberborn/Mods` and put these into it: `BeaverEngineering.dll`, `BeaverEngineering.SafeRemoval.dll`, and `BeaverEngineering.ModSettings.dll` renamed to `BeaverEngineering.ModSettings.bin`. Without that last file the mod works, but it has no settings page. `stubs` holds only the signatures that the settings page calls, so that you can build without Mod Settings.

## Report a problem

Post in the Discussions tab of the [Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3865946383) and attach your full log:

1. Close the game right after the problem happens, because the log is replaced each time the game starts.
2. Press Win+R, paste `%USERPROFILE%\AppData\LocalLow\Mechanistry\Timberborn` and press Enter.
3. Take `Player.log`, or `Player-prev.log` if you already restarted the game.
4. If the game showed an error window, also take the newest zip from `Documents\Timberborn\Error reports`.
5. Upload the files to a file host and paste the link in your post, with what you were doing and your mod list.

## About

- Version described: 0.7.1.0. The version history is in the Workshop page's Change Notes.
- Made with the help of AI: AI tools were used to write, test and document this mod.
- Licence: [MIT](LICENSE). You may reuse and change this code if you keep the copyright notice. It covers this repository only, not the game or other mods.
- This is a fan-made mod. It is not made or endorsed by Mechanistry.

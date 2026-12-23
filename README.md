# From Cells

An evolution game about a planet where every species remembers what you did to it. Built in Unity 6.3
(URP) with entirely procedural art and sound: no imported assets.

You begin as a cell in a pool, walk out of the sea as an animal, and end around a fire with a tribe. The
species you meet at the start are the same ones you face at the end, shaped by how you treated them.

**Devlog:** the development history in screenshots lives in [`docs/`](docs/index.html) and is published
with GitHub Pages at <https://progklb.github.io/cell/> once Pages is enabled (Settings → Pages → deploy
from a branch → `main`, folder `/docs`). New milestones go in `docs/index.html`, with screenshots copied
into `docs/img` as JPEGs; the originals in `Screenshots/` are never moved or changed.

## Running it

1. Run `git submodule update --init` to fetch the shared Groundwork library.
2. Open the project in Unity 6000.3.17f1.
3. Open `Assets/Game/Scenes/Main.unity` and press Play. If the scene is missing, run **From Cells >
   Rebuild Main Scene**.

Press **`** (backquote) in the Editor or a development build to open the debug panel: god mode, infinite resources, game speed (¼× to 4×), next stage, and controls for each stage (nutrients, growth, discovery, skipping the tutorial and spawning in the pool; biomass, awakening, learning all genes and finding an ancient fossil on the shore; food, kin and settling rivals at the fire). **F9** still skips the current stage. Tools and tests can press any control by its label: `DevPanel.Instance.Run("Grow a size")`; `DevPanel.Instance.Controls()` lists them.

The pool in brief: everything you eat is one of four nutrients (sugar, protein, minerals, lumen). Each
part is built from its own mix, and parts must be discovered before you can build them. Filling the growth
bar takes you up a size tier: the world scales, the water deepens, the body gains room for more genes, and
new formations and life appear. Fill the fourth tier and the shore appears. Each world has one of thirteen
pool biomes (basalt, glacial, kelp, vent, brine, bloom, trench, tidal, acid, silt, ice-locked, dead,
crater), each with its own layout, food, crowding, danger and climate, and some with a rule of their own
(corrosion, murk, frozen food, long memories); each is an asset in `Assets/Game/Data/Biomes`. On land, genes the line never
found in the water lie in ancient fossils under amber beacons.

**The tide (experimental, on by default).** The pool, shore and fire can be replaced by one continuous
chapter seen through a fixed isometric camera. You keep one body from a speck in a tidal pool to a
walker on the dunes, and every upgrade is your choice. Eat to gather nutrients (sugar and lumen from
motes, minerals from grit, protein from other creatures), and press Tab to open the genome editor
in place: place parts on the body, or pay to grow to the next size (protocell, plankton, krill, shrimp,
crawler), which gives the body room for more genes. Every verb comes from a gene:
jets dash, jaws snap and eat meat, spines prick, shells armour you and keep you wet, glands leave venom,
eyes widen the view, and two pairs of cilia on a body big enough to stand are legs. You start as the
pool's flat cell, nearly blind, in shallows too thin for anything big; field notes pace the first minutes
as they do in the pool. Genes are items: the pale husks of older lines, found by exploring new water, and
seeds left by creatures you kill. The deep water past the shallows holds the grit and lumen you need, and
the hunters, which give up after a few lunges and leave you a quiet spell. The editor keeps a field-guide
entry for your creature as it changes. The camera frames you at a constant number of body lengths, so the
world grows as you do. Ashore you dry out, puddles wet you again, and gulls dive;
reach the cairn on the dunes to lay your eggs. Turn `JourneySettings.Enabled` off to play the classic
Pool, Shore and Fire chapters instead.

## Controls

| Stage | Controls |
| --- | --- |
| **Title** | Type a name for your world or press New to roll another; toggle field notes; Enter to begin |
| **Intro** | Space, Esc or Enter skips the impact cinematic and the hatching |
| **Tide** | WASD or hold LMB to move, Tab for the genome editor (Tab or Esc to leave; with uncommitted edits it asks whether to commit or discard), Space or Shift to dash with a jet, RMB or F to snap with jaws, wheel to zoom, Space to carry on at the end |
| **Pool** | WASD or hold LMB to swim, Shift (or Space) to dash once you have jets, E to signal peace, Tab for the genome editor (with field notes on, once you have seen a hunter feed), wheel to zoom, Esc skips a cutscene |
| **Shore** | WASD to move, LMB to attack, Space to jump, R to answer a call (then 1 2 3), Tab at the nest for the editor, hold RMB to orbit, wheel to zoom |
| **Fire** | Drag LMB to select; RMB orders them to a camp, a bush, your fire or open ground; WASD to pan, Q and E to rotate, wheel to zoom; on the overview map LMB looks and RMB orders. Idle kin gather and spears guard the fire |
| **Genome editor** | Select a gene, LMB on the body to attach, RMB to remove; scroll to sculpt girth on land |
| **Any chapter** | Esc or P pauses (resume, music and effects volume, return to menu) |

## How the code is organised

The code is in two layers, each in its own assembly. The scene holds one GameObject (`GameRoot`); the
rest is assembled in code.

**The rule:** generic, reusable code goes in **Core**; anything that knows about this game goes in
**Game**. Core never references Game, and the assembly definitions enforce it: Core cannot compile
against game types. When game code needs something Core can't know, such as a sound to play on click or
a material to draw with, Core takes it as a parameter or a hook.

### `Assets/Core`: generic, no knowledge of this game

| Folder | Assembly | Contents |
| --- | --- | --- |
| `Runtime` | `Core` | Mesh helpers, jelly and pop-in effects, particle bursts, the volume settings, debug helpers (skeleton overlay, infinite stash), the code-built uGUI toolkit (`Ui`, `Column`, hold to continue, letterbox, edge tint) and its `UiTheme`, and `SettingsAsset<T>`. |
| `Editor` | `Core.Editor` | **Core > Create Missing Settings Assets**. |
| `Tests` | `Core.Tests` | EditMode tests for Core. |

### `shared/groundwork`: shared with other projects

A git submodule holding [Groundwork](https://github.com/progklb/groundwork), engine-agnostic packages with their own tests.
`Packages/manifest.json` lists the ones used here: `Groundwork.Sound` (the synth and its recipes), `Groundwork.Geometry` (mesh and shape builders), `Groundwork.Motion` (springs and easing), `Groundwork.Names` (planet and
species names) and the Unity adapters for sound (AudioClips and the Inspector) and geometry (Unity meshes). Code that would be useful outside
Unity belongs there rather than in Core.

### `Assets/Game`: From Cells (assembly `LongMemory`, references Core and Groundwork)

| Folder | Purpose |
| --- | --- |
| `Code/Flow` | `GameRoot`, `Stage`, the session and debug switches. |
| `Code/Genetics` | `Genome`, gene catalogue, lineage instinct, metamorphosis, editor rules, and the tide's rules: `TideDiscovery` (which gene a husk or kill gives), `HuntPatience` (when a hunter gives up), `FieldEntry` (the field-guide text). Plain C#. |
| `Code/Memory` | `SpeciesRegistry`: kinship, grudges, extinction, co-evolution, and the chronicle. Plain C#. |
| `Code/Planet` | Planet identity, the climate state machine, pool biomes, the planet's log lines. |
| `Code/Settings` | The game's settings asset types (see below). |
| `Code/Art`, `Code/Audio` | Materials for the game's shaders, the palette, camera rig, climate visuals, sounds and music. |
| `Code/UI` | HUD, field notes, genome editor panels, pause menu, overview map, debug panel. |
| `Code/Stages` | One `Stage` subclass per chapter, each owning everything beneath its transform. |
| `Code/Stages/Journey` | The tide: `JourneyStage` and its collaborators (the land and water, the player and its body, `TideCell` and `GenomeBody` behind `ITideBody`, the wildlife, husks and gene seeds as `GeneRelic`, the field notes in `TideLessons`, the iso camera, gulls, the trail). |
| `Data/Biomes` | One `BiomeProfile` asset per kind of pool. |
| `Data/Forms` | One `LifeForm` asset per body plan the wildlife of the tide can wear. |
| `Resources/Settings` | The settings assets. |
| `Resources/Shaders` | Flat, Cell, Dish, VoidGrid, Water, Shard, Glow and Shallows shaders, and the shared `LMSunbeams.hlsl` that lights the tide's sunbeams. |
| `Editor`, `Tests` | Scene builder; EditMode tests for the game. |

### Tuning with settings assets

Balance, colours and timings live in ScriptableObjects, not in code. Each settings type derives from
Core's `SettingsAsset<T>` and has one asset at `Resources/Settings/<TypeName>.asset`. Code reads values
through `Instance` every time it needs them, so **Inspector edits take effect immediately, even in
play mode**. Play-mode edits to an asset are not undone when play stops; that is how tuning sticks.

| Asset | Holds |
| --- | --- |
| `UiTheme` (Core) | Fonts, interface colours, type sizes (with a global font scale), hold-to-continue timings, hover and letterbox. |
| `GamePalette` | Every game colour: light, matter, food, lineage pigments, pool water and land by mood. |
| `PlanetSettings` | Planet name parts, the list of pool biomes, hue jitter, climate timings and lean chance. |
| `PoolSettings` | The size tiers (scale, growth needed, gene room, formation odds), vitals, growth and healing per nutrient, swimming and dashing, bending, wild cells, hazards, discovery thresholds, the hunter scene, camera. |
| `GeneCatalog` | Every gene: prices in the pool and on land, names, blurbs (and what each does in the tide), clues, trait effects; the innate genes; body-shape limits and reshape cost. |
| `ShoreSettings` | Awakening goal, vitals, population, companions and calls, moving and fighting on land, food and fossils. |
| `FireSettings` | The starting tribe, costs, gathering, rivals, fighting, serenades, the camp and its fire. |
| `SpeciesSettings` | Attitude thresholds and what a kill does to a species. |
| `SoundBank` | Every sound effect as a synth recipe (layers of waveform, pitch, envelope, wobble), and the music: bell, drone, scale, and each mood's key and tempo. In play mode, editing a recipe plays it. |
| `InterfaceSettings` | Event log length, banner time, standing meter, field note pacing, chapter transitions, pause easing. |
| `JourneySettings` | The tide: the switch back to the classic chapters, the sizes (gene room, cost to grow, soft or jointed), the bodies of the wild, the camera, feeding, vitals, what each gene does there, how husks and gene seeds are found, how long hunters chase and how deep they need, population, the shallows and trenches, the shape of the pool, beach and dunes, how bright the sunbeams are, life on land, and the ending. |

**To add a world:** *Create > From Cells > Pool Biome*, fill it in (blurb, colours, feeding, life,
hazards, climate lean, terrain rules), and add it to `PlanetSettings.Biomes`. No code is needed. Terrain
rules change a size tier's formation odds: `clamp(odds × Scale + Add + PerTier × tier, Floor, Cap)` from
`FromTier` on.

**To add a creature body:** *Create > From Cells > Life Form*, fill it in (size, speed, habitat,
colours, body parts), and add it to `JourneySettings.Bodies`. Creatures wear whichever body is nearest
their size. No code is needed. *From Cells > Create Default Life Forms* writes the default seven.

**To add a size:** add an entry to `JourneySettings.Sizes` with its length, gene room, cost to grow into
it, and whether it is jointed or can leave the water. No code is needed.

**To add a settings type:** derive from `SettingsAsset<T>`, give its fields defaults, and run *Core >
Create Missing Settings Assets*. Read values through `Instance` in code, never in a field initialiser of
a MonoBehaviour (Unity can't load assets while one is being constructed).

The central idea of the game is that a gene is only a kind and a body coordinate. Each stage expresses
those coordinates in its own way, so there is no conversion step between a cell and a creature: cilia
*are* legs, read differently.

See [PROGRESS.md](PROGRESS.md) for design notes and known gaps.

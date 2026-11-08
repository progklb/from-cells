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

1. Open the project in Unity 6000.3.17f1.
2. Open `Assets/Game/Scenes/Main.unity` and press Play. If the scene is missing, run **From Cells >
   Rebuild Main Scene**.

Press **`** (backquote) in the Editor or a development build to open the debug panel: god mode, infinite resources, game speed (¼× to 4×), next stage, and controls for each stage (nutrients, growth, discovery, skipping the tutorial and spawning in the pool; biomass, awakening, learning all genes and finding an ancient fossil on the shore; food, kin and settling rivals at the fire). **F9** still skips the current stage. Tools and tests can press any control by its label: `DevPanel.Instance.Run("Grow a size")`; `DevPanel.Instance.Controls()` lists them.

The pool in brief: everything you eat is one of four nutrients (sugar, protein, minerals, lumen). Each
part is built from its own mix, and parts must be discovered before you can build them. Filling the growth
bar takes you up a size tier: the world scales, the water deepens, the body gains room for more genes, and
new formations and life appear. Fill the fourth tier and the shore appears. Each world has one of thirteen
pool biomes (basalt, glacial, kelp, vent, brine, bloom, trench, tidal, acid, silt, ice-locked, dead,
crater), each with its own layout, food, crowding, danger and climate, and some with a rule of their own
(corrosion, murk, frozen food, long memories); they are defined in `Planet/BiomeProfile.cs`. On land, genes the line never
found in the water lie in ancient fossils under amber beacons.

## Controls

| Stage | Controls |
| --- | --- |
| **Title** | Type a name for your world or press New to roll another; toggle field notes; Enter to begin |
| **Intro** | Space, Esc or Enter skips the impact cinematic and the hatching |
| **Pool** | WASD or hold LMB to swim, Shift (or Space) to dash once you have jets, E to signal peace, Tab for the genome editor (with field notes on, once you have seen a hunter feed), wheel to zoom, Esc skips a cutscene |
| **Shore** | WASD to move, LMB to attack, Space to jump, R to answer a call (then 1 2 3), Tab at the nest for the editor, hold RMB to orbit, wheel to zoom |
| **Fire** | Drag LMB to select; RMB orders them to a camp, a bush, your fire or open ground; WASD to pan, Q and E to rotate, wheel to zoom; on the overview map LMB looks and RMB orders. Idle kin gather and spears guard the fire |
| **Genome editor** | Select a gene, LMB on the body to attach, RMB to remove; scroll to sculpt girth on land |
| **Any chapter** | Esc or P pauses (resume, music and effects volume, return to menu) |

## How the code is organised

Everything lives under `Assets/Game`. The scene holds one GameObject (`GameRoot`); the rest is assembled
in code.

| Folder | Purpose |
| --- | --- |
| `Code/Genetics` | `Genome`, gene catalogue, lineage instinct, metamorphosis, editor rules. Plain C#. |
| `Code/Memory` | `SpeciesRegistry`: kinship, grudges, extinction, co-evolution, and the chronicle. Plain C#. |
| `Code/Planet` | Climate state machine and the planet's log lines. Plain C#. |
| `Code/Art`, `Code/Audio` | Procedural toolkit: mesh builders, materials, springs, particles, camera, synth. |
| `Code/UI` | Instrument-panel UI kit, HUD, genome editor panels, overview map, transitions. |
| `Code/Stages` | One `Stage` subclass per chapter, each owning everything beneath its transform. |
| `Resources/Shaders` | Flat, Cell, Dish, VoidGrid, Water and Shard shaders. |
| `Tests` | EditMode tests for the domain layer. |

The central idea is that a gene is only a kind and a body coordinate. Each stage expresses those
coordinates in its own way, so there is no conversion step between a cell and a creature: cilia *are*
legs, read differently.

See [PROGRESS.md](PROGRESS.md) for design notes and known gaps.

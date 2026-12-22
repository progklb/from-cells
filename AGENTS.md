# Agent instructions: From Cells

These are the architectural rules for this Unity 6.3 (URP) project. Follow them for every change.
When a rule here conflicts with a habit, the rule wins. When the code and this file disagree, raise it
instead of guessing.

The README's "How the code is organised" section is the map of folders and settings assets. This file
explains how to write code that fits into it.

## Principles

1. **Designers tune; code decides.** Every number, colour, timing or name that someone might want to
   change belongs in a ScriptableObject that can be edited in the Inspector, not in a constant.
2. **Generic code knows nothing about the game.** Reusable code goes in Core. Game code goes in Game.
3. **Each object owns one thing and gets its dependencies handed to it.** Nothing goes looking for its
   collaborators at runtime.
4. **The rules of the game are plain C#.** Unity is where the rules are shown on screen, not where they
   are kept.

## 1. Layers and assemblies

| Layer | Path | Assembly | Namespace | May reference |
| --- | --- | --- | --- | --- |
| Groundwork | `shared/groundwork` (submodule) | `Groundwork.*` | `Groundwork.*` | see its README |
| Core | `Assets/Core/Runtime` | `Core` | `Core` | Unity, Groundwork |
| Core editor | `Assets/Core/Editor` | `Core.Editor` | `Core.EditorTools` | Core |
| Game | `Assets/Game/Code` | `LongMemory` | `LongMemory` | Core, Groundwork |
| Game editor | `Assets/Game/Editor` | `LongMemory.Editor` | `LongMemory` | Game, Core |
| Tests | `Assets/*/Tests` | `*.Tests` | `*.Tests` | their layer |

- **Decide Core or Game before you write anything.** Ask: would this code make sense in a different
  game? If it would, it goes in Core. If it would also make sense outside Unity, it goes in Groundwork.
- **Core never references Game.** The asmdefs enforce this. When Core needs something only the game
  knows (a click sound, a material, a debug toggle), take it as a parameter, a delegate or a settable
  hook: see `Ui.ClickSound`, `Bursts.Create(parent, material)` and `SkeletonOverlay.Enabled`.
- Don't add asmdef references to get around the rule. Move the code, or invert the dependency.
- Don't give a Core type the same name as a Unity or URP type. `Vignette` clashed with URP's and had to
  be renamed `EdgeTint`.

## 2. ScriptableObject architecture

There are two kinds of data asset.

### Settings assets: one per project

These hold tuning values such as `PoolSettings`, `GamePalette`, `SoundBank` and `UiTheme`.

```csharp
[CreateAssetMenu(menuName = "From Cells/Pool Settings", fileName = "PoolSettings")]
public sealed class PoolSettings : SettingsAsset<PoolSettings>
{
    [Header("Vitals")]
    [Tooltip("Vigor lost per second just by being alive.")]
    public float HungerDrain = 0.55f;
}
```

- Derive from `Core.SettingsAsset<T>`. The asset lives at `Resources/Settings/<TypeName>.asset`. Game
  assets go in `Assets/Game/Resources/Settings`.
- **Read through `Instance` on every use, and never cache the value.** Caching breaks live Inspector
  tuning in play mode. To keep call sites short, use a property that reads through `Instance`:
  ```csharp
  static PoolSettings Tuning => PoolSettings.Instance;
  static float KillKinship => SpeciesSettings.Instance.KillKinship;
  ```
- **Never read `Instance` in a field initialiser or constructor of a MonoBehaviour or ScriptableObject.**
  Unity can't load assets during serialization. Read it in `Awake`, `Start` or a method.
- Write the defaults in the field initialisers. A missing asset falls back to them with a warning, and
  *Core > Create Missing Settings Assets* writes a new asset from them.
- After adding a settings type, run *Core > Create Missing Settings Assets*. Then add a row to the
  README's settings table.
- Group fields by system: one settings type per chapter or domain (pool, shore, fire, species,
  interface, palette, sound). Don't use one giant "GameConfig", and don't make a new type for three
  fields that belong with an existing one.

### Content assets: one per thing

These hold authored content that comes in many instances. For example, each kind of pool is a
`BiomeProfile` in `Assets/Game/Data/Biomes`.

- Make a plain `ScriptableObject` with `[CreateAssetMenu(menuName = "From Cells/...")]`.
- List the assets in a settings asset, as `PlanetSettings.Biomes` does. Don't load them by path or
  name.
- **Adding content must need no code.** If a designer can't add a new biome, gene or sound without a
  programmer, the data model is incomplete. Express rules as data that the code interprets, such as
  terrain rules of the form `clamp(odds × Scale + Add + PerTier × tier, Floor, Cap)`, rather than as a
  `switch` on the asset's name.
- Lists of records, such as genes and sound effects, can be `[Serializable]` classes in a `List<>` in a
  settings asset (`GeneCatalog.Genes`, `SoundBank.Effects`) while they stay small. Promote them to
  content assets when they grow.

### Making assets designer-friendly

- **Every field the designer sees gets a `[Tooltip]`** in plain English. Say what the value does and
  in what unit ("Seconds between dashes.", "Multiplies the damage of a ram."). Don't describe what the
  code does.
- Use `[Header]` to group fields in the order a designer thinks about them. Use `[Range]` for values
  with real bounds such as chances and 0–1 hues, and `[TextArea]` for prose.
- Name fields for what they mean in the game (`RespawnDelay`, `WildDamage`), not for how they are used
  (`respawnTimerMax`, `dmgMult2`).
- Prefer multipliers around 1 and values in real units such as seconds, metres and per-second rates.
  Avoid magic scales that need a comment to decode.
- Where hearing or seeing a change helps, give the asset live feedback. `SoundBank.OnValidate` raises
  `Edited` in play mode, and the sound is rendered again and played.
- Play-mode edits to an asset are not undone when play stops. That is deliberate, so don't "fix" it.

### What stays in code

- Structural constants that no designer would tune: `const int Voices = 16`, array sizes, layer
  indices.
- Rules and algorithms. The asset holds the numbers that a rule uses; the code holds the rule.
- Enums that name kinds (`PartKind`, `Sound`, `Nutrient`). Data about each kind goes in an asset, keyed
  by the enum.

## 3. Object-oriented, modular code

### How the game is assembled

- The scene holds one GameObject: `GameRoot`. It is the **composition root**. It builds the shared
  services, collects them in a `GameContext`, and runs the stages in order. Everything else is built
  in code. There are no prefabs and no imported art or audio. Meshes, materials and sounds are all
  procedural.
- Build objects in code through a static factory, `public static X Create(Transform parent, ...)`, which
  makes the GameObject, adds the component and calls its setup method.

### Stages

- Each chapter of the game is one sealed `Stage` subclass. It **owns everything beneath its own
  transform**, and destroying the stage cleans all of it up.
- A stage receives its dependencies through `Begin(GameContext ctx)` and reports that it is done
  through `Finish()`, which raises the `Finished` event. A stage never refers to another stage, and it
  never reaches into `GameRoot`.
- **Shared services go in `GameContext`.** Don't use globals for them. Add a field to `GameContext`
  only for something that genuinely spans chapters.
- Don't let a stage grow into a god class. Split it into collaborators that each own one concern, give
  them their dependencies in the constructor, and let the stage orchestrate. For the pool, `CellStage`
  delegates to `PoolWorld`, `PoolGrowth`, `PoolGuide`, `HatchSequence`, `DiscoveryWatch` and others.
  If a stage file passes about 500 lines, look for the next concern to extract.
- Put debug-only code in a partial file, `XStage.Dev.cs`, that implements `IDevControls`. Don't mix it
  into the gameplay file.

### Domain model

- The game's rules are plain C# classes with no MonoBehaviour: `Genome`, `Lineage`, `SpeciesRegistry`,
  `PlanetClimate` and `Chronicle`. They live in `Genetics`, `Memory` and `Planet`, hold their state, and
  can be unit-tested without a scene.
- Views (MonoBehaviours, meshes, HUD) read the model and show it. They don't hold game state that the
  model should own.
- The model reports changes through C# `event`s (`Lineage.Discovered`, `SpeciesRegistry.Befriended`,
  `PoolGrowth.Grew`). Views and stages subscribe to them. The model never calls into the UI.
- A gene is a kind plus a body coordinate. Each stage expresses that coordinate in its own way. Keep
  that idea: don't add conversion steps between stages.

### Dependencies

- **Pass dependencies explicitly**, through constructors, `Create` parameters or `GameContext`.
- Don't use `FindObjectOfType`, `GameObject.Find`, `SendMessage`, string-keyed lookups or tag
  searches to find collaborators.
- `GetComponent` is fine on an object you just built yourself. Don't use it to discover services.
- Static `Instance` is reserved for a few app-wide services that already have one (`GameRoot`, `Sfx`,
  `DevPanel`) and for settings assets. Don't add a new singleton without a reason that you'd defend in
  review. Usually the thing belongs in `GameContext`.
- Use small interfaces for capabilities and for things you want to swap: `ICellBrain`,
  `ICreatureBrain`, `IObstacle`, `IFlow`, `IGround`, `IGenePricing`, `IPoolLessons`, `IDevControls`.
  Depend on the interface when there is more than one implementation or a test needs a fake. Don't
  write an interface that has only one implementation and no test using it.

### Class design

- **Make classes `sealed` by default.** Leave them unsealed only for a real extension point such as
  `Stage` or `SettingsAsset<T>`.
- Prefer composition to inheritance. A class hierarchy deeper than base plus subclass needs a reason.
- Encapsulate state. Make fields private, and expose read-only views such as
  `IReadOnlyList<Species> All => _all`. Expose methods that keep invariants, not setters.
- Mark fields `readonly` when they are set once. Value types that are copied around (`NutrientBag`,
  `Traits`) should behave like values.
- Each class has one reason to change. If its summary needs "and" twice, split it.

## 4. Code style

- **Naming.** Use PascalCase for types, methods, properties, events and the public serialized fields of
  assets (`public float HungerDrain`). Private fields are `_camelCase`. Constants are PascalCase.
- **Every type gets an XML `<summary>`.** Write it in plain English: what the type is in the game and
  why it exists, not a restatement of its name. Document non-obvious members the same way.
- Write comments, tooltips and docs in British spelling ("colour", "organised"), in the same calm,
  plain voice as the game's text.
- Aim for one main public type per file, named after the file. Small types that go with it (an enum,
  a struct the main type owns) may share the file.
- Don't allocate in `Update` hot paths: no LINQ, closures or `new List` every frame. Reuse buffers.
- Read input through the Input System (`Keyboard.current`, `Mouse.current`), never through the old
  `Input` class.

## 5. Tests and dev tools

- EditMode tests go in `Core.Tests` and `LongMemory.Tests`. Every domain-model change gets a test,
  because the model is plain C# and easy to test. Test behaviour ("mirrored parts count twice"), not
  implementation.
- Tests that depend on tuning values should read them from the settings type rather than hard-coding
  the current number, unless the test is pinning that value on purpose.
- Every new mechanic gets a debug panel control in its stage's `.Dev.cs`, so it can be reached without
  playing up to it. Tools and tests can press any control by its label:
  `DevPanel.Instance.Run("Grow a size")`.

## 6. Checklists

**Adding a tunable value:** find the settings type it belongs to. Add a field with a default, a
`[Tooltip]` and the right `[Header]`. Read it through `Instance` at the point of use.

**Adding a settings type:** create the type and derive it from `SettingsAsset<T>`. Add
`[CreateAssetMenu(menuName = "From Cells/...")]`, give its fields defaults and tooltips, then run
*Core > Create Missing Settings Assets*. Add it to the README's settings table.

**Adding a kind of content:** create a `ScriptableObject` with a create-menu entry. Add a list of it to
the relevant settings asset, so that a new instance needs no code. Then document *"To add a ..."* in
the README.

**Adding a mechanic:** model it in plain C# and test it. Put its numbers in settings. Give the stage
or a collaborator the job of showing it, wire it with events, and add a dev control for it.

**Adding reusable machinery** (a mesh builder, a UI widget, a maths helper): put it in Core with no game
types. Pass anything game-specific in as parameters. Give it its own tunables in a Core settings asset
if it needs them, as `UiTheme` and `SoundSettings` do.

## 7. Project workflow

- Commit locally after each logical block of work, once it compiles and works. Don't push. Use the
  repository's local git identity; don't override it. Check `git status` after committing.
- Art direction is mature, clean and flat-shaded: a dark void, a muted palette, and an
  instrument-panel UI with hairline borders and monospace values. Don't add cartoon faces, thick
  outlines or silly names. Colours come from `GamePalette` and `UiTheme`, not from inline `Color`
  literals.
- Never overwrite, rename or delete anything in `Screenshots/`. New captures get date-time-prefixed
  names, such as `2026-11-08_143005_name.png`.
- At each milestone (a new stage, a big mechanic, an art change), add a chapter to the devlog in
  `docs/index.html`. Copy screenshots into `docs/img` as JPEGs.
- Keep the README's code map and settings table current when you add folders or settings types.

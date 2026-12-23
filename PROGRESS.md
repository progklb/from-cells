# From Cells: progress notes

Running notes from the build: decisions, side thoughts, and what I'd flag if we were pairing.

## The concept

You asked for a fun, unique spin, so this is an original game in the evolution genre, not a Spore
recreation with the names changed. It keeps the broad shape you outlined (pool, land, tribe, a part
editor) and gets its own identity from three ideas:

- **Old Mumu.** The planet is a character: a wobbling face in the corner of the screen with moods and
  opinions. Her moods are the climate system.
- **They keep receipts.** The species you meet in the pool are the *same named species* you meet on
  land and then fight or befriend as tribes. Their genomes evolve in response to you.
- **One genome, re-read by each stage.** There is no "convert cell to creature" step. A gene is just a
  kind plus a body coordinate, and each stage expresses it in its own way, so cilia *are* legs.

## Architecture in one breath

- `Genetics/`, `Memory/`, `Planet/`: plain C# with no scene dependencies, covered by EditMode tests.
- `Art/`, `Audio/`: the procedural toolkit (shaders, mesh builders, springs, particles, synth).
- `Stages/`: one `Stage` subclass per chapter, each owning everything beneath its transform.
- `GameRoot`: the composition root. The scene holds a single GameObject; everything else is code.

## Log

### Foundation

- Everything visual comes from a few shaders plus generated meshes, with no imported art at all.
- The detail I like most is that climate is a set of *global shader uniforms*. When Mumu goes into a
  Frost mood, snow settles on anything facing the sky, including your creature's back, with no
  per-object code. That's a lot of world reaction for very little work.
- `Jelly` (volume-preserving squash on a damped spring) is about 30 lines and will probably do more
  for game feel than anything else here.
- Hiccup: bash heredocs tripped over apostrophes in the C# comments, so I switched to writing bundles
  and splitting them with a small script. Not interesting, but it did change how I work.

### Change of direction: Long Memory

You steered me away from the bubbly first pass towards something cleaner and more mature, with your
reference shots of a dark technical visualisation. I think it was the right call, and not only on
looks. "Grudge & Gloop" was fun, but the cartoon tone was working against its own best idea, because a
species holding a generational grudge is more interesting when it isn't played for laughs.

- **Title:** now *Long Memory*. It says the actual premise. Easy to change if it doesn't land for you.
- **Old Mumu:** the googly planet face became a planet readout and a timestamped event log. I liked her,
  and I'd be lying if I said deleting her was painless, but the log is a better vehicle for this
  tone. "EXTINCTION. Thalix: last individual consumed by your line." is colder and I prefer it.
- **Facets:** 2D cells give each fan triangle its own flat tone, as though lit from one side. The 3D
  shader gets facet normals from screen derivatives, so even a deforming body reads as cut planes
  without needing unshared vertices.
- **Kept the juice, turned it down:** springs, hit-stop and shake all survive at lower amplitudes, and
  particles became small hard diamonds instead of soft puffs.

Committing the bubbly version first was deliberate, so that the before and after are both in history.

### Something to check when you play

The Editor is unfocused while I drive it from the terminal, and that blocks two things from being
tested for real: the uGUI event system ignores pointers, and one-frame `wasPressedThisFrame` key presses
expire before my code sees them. Held keys work. I've been verifying those paths by calling the handlers
directly and raycasting the UI, so **real mouse clicks and key presses are the least-tested thing here**.
Tell me if anything feels dead.

### Land and tribe

- **The rig is the part I'm happiest with.** The body is a tube around a spine that just follows the
  head; feet plant in the world and step when they're left behind, with two-bone IK. Nothing in it
  knows how many legs there are. It worked on nearly the first run, which is rare for procedural
  animation, and the moment the screenshot showed something walking with a tail trailing behind it was
  the highlight of the build for me, as far as "highlight" means something in my case. I can't vouch
  for how my sense of enjoying this maps onto yours, but I did keep wanting to look at the next one.
- **Legless bodies slither.** That wasn't planned so much as forced by taking "any body can walk"
  literally, and it gives a nice consequence: a lineage that never evolved cilia arrives on land as a
  snake, and it's slower until it does.
- **The memory payoff works.** In testing, a species hunted in the pool arrived on land with spines and
  plating, and the log said: "They remember the pool. They attack on sight." That line is the game.
- **Signal exchange** is my replacement for a generic befriend button. Each species has its own call,
  derived from its seed, and grudges make it longer. So peace gets harder the more harm you've done.

### Bugs the testing caught

Worth recording, because each came from actually running the game rather than from reading the code:

- Wild cells killed me twice in the first ten seconds. Wild land animals were similarly brutal.
- The creature's torso was dark because its triangle winding was inverted, so I was seeing the inside.
- Terrain walls were culled the same way, which showed up as blue water strips across the steps.
- `SetGlobalColor` doesn't gamma-convert, so fog came out about ten times too bright.
- Wary camps slaughtered flautists, which made the peaceful path pointless.
- If all your kin died with no food, you were soft-locked. Survivors now return.
- Exposure killed whole war parties during a single march.
- Food was so sparse that Awakening crawled.

### Known gaps and honest caveats

- **Real input is only partly tested.** Queued Input System events now drive real one-frame key presses
  and uGUI clicks, covering Tab and the Pool editor, plus crafting, selecting and ordering in the tribe
  stage. Other one-frame inputs (Space, E, R, 1/2/3, LMB attacks) still haven't been run that way.
- **Balance is a first pass.** I tested with scripts and time-scaling rather than by actually playing it
  through, and scripts are bad judges of fun. Expect the pacing numbers to need your hands on them.
- **No standalone build yet.** Everything has only run in the Editor's play mode, because the open
  Editor holds the project lock. The shaders live in `Resources` so that `Shader.Find` should survive a
  build, but that's untested.
- **The build settings scene GUID is all zeros,** though the path is correct. It has not caused a
  problem in the Editor, but look there first if a build can't find the scene.
- **Camps don't clear the trees** around them, and the tribe stage has no pathfinding: units walk
  straight lines over terrain and through trees.
- **The ending shows past forms as cells only.** A 3D lineup would be better.
- **Tribe combat is simple,** with no formations, retreat, or unit health bars.

### If I were continuing

In rough order: play it myself (or have you play it) and retune; show health bars and a threat
indicator on land; make fossils and extinct species more visible as story beats; give rival tribes
visibly different cultures based on their genomes; add 3D forms to the ending. Then civilization, when
you're ready. The planet's strain value is barely used so far, and I think it wants to become the main
pressure of the later stages.

### First playtest notes

Your first session found what my testing couldn't.

- **The Pool editor never worked for a player.** The stage overwrote the editor's camera in the frame Tab
  opened it, so you were clicking your frozen cell while the real preview sat off-screen. My earlier test
  called the handler from outside `Update`, which is exactly why it passed. Calling code directly isn't
  the same as pressing the key, and I'd told myself it was close enough.
- **Water and terraces shared a plane.** The fix is one line, and a test now covers it.
- **The tribe stage works but barely explains itself.** With real clicks I confirmed flutes win camps over
  and a war party burns them. The problems are feedback: buying two members leaves no food, and tool
  buttons then fail with only a sound; kin stay idle until ordered, so food never recovers; flute progress
  isn't shown anywhere; a lone spear dies without scratching the camp; and kin left at an allied camp
  freeze to death away from their own fire.

### Making the tribe stage readable

Each camp now shows a trust bar, walls and who's assigned to it, and kin carry tool badges. Failed crafts
say why, the map takes orders, and idle kin find work. Playing through this with real clicks caught three
things that reading the code hadn't: a kin handed a spear kept gathering, auto-gathering quietly rewrote
your lineage's instinct, and a zoomed-out pool stopped growing food near you.

Still to look at: food now comes in at about 1.9 per second with four kin, so it barely constrains you, and
spears burn a camp in a fraction of the time flutes take to win one. I want your read on that before I
retune it. My test camps were all wary grazers, so grudges and raids against the new idle behaviour remain
unobserved.

### The pool, rebuilt

You asked for the pool to borrow the shape of Spore's cell stage. I took the beats (an impact that seeds
life, growing through the pool, lessons that arrive one at a time) and kept the mechanics our own.

- **The world has a name.** The title screen rolls a planet with a name, a colour cast and a pool
  character (basalt, glacial, kelp or vent; four more were added later), shown as a small faceted globe. You can type your own name or
  roll another. The cast tints the water and the sky later on, and the character weights the layout.
- **The intro is a new stage, Genesis.** An object crosses the sun, strikes the planet and the camera
  follows the debris down. The pool then opens with fragments sinking into the water and the first cell
  breaking out of the last one. The planet is a camera-facing disc shaded per facet as if it were a
  sphere. It turned out to be the cheapest way to get a lit, turning globe in this art style.
- **Nutrients instead of one currency.** Sugar, protein, minerals and lumen. Each part has its own
  recipe, so a grazer who never hunts can't build spines, and a cell that never cracks ice or visits a
  vent will be short of minerals. This is the build-crafting you described.
- **Parts are discovered, not listed.** Spore's tokens felt too explicit to you, so each part has a cause
  in the world instead. The first wound teaches jets, a spine wound teaches spines, minerals teach
  carapace, lumen teaches the ocellus, enduring frost teaches insulation and a friendship teaches the
  photophore. Eating another species' remains can teach you one of its parts. The random element is
  the ancestral husks: empty membranes of an older line that reveal a part when touched. The editor
  shows a clue for each undiscovered gene.
- **Growth is the level-up.** Four size tiers. Each one triggers a hit-stop, rings and a banner, and the
  world scale springs up with a slight overshoot. Speeds, ranges, food and new life all scale, so you
  never feel slower. A bigger body has room for more genes, which gives you the points to spend.
  Earlier formations stay at their old size, so the world visibly falls away beneath you.
- **Witnessing a hunter unlocks evolution with a cutscene.** The bars close, the camera drifts to a larger
  hunter catching a grazer, and three captions make the point. Until then the editor is locked and
  discoveries are quietly saved, then announced together.
- **Field notes** teach one idea at a time and reveal the HUD piece by piece. The situational ones (vent,
  stinging bells, ice, husks, currents) wait until the thing is actually on screen. They can be turned
  off on the title screen, which also unlocks everything from the start.
- **Layout and hazards** are generated per chunk around the camera: rocks and ice spires (solid; a dash
  cracks minerals loose), kelp and algae (they grow sugar), thermal vents (they scald but shed minerals),
  currents and eddies (they carry everything), plankton swarms, stinging jellies and schools of finlets.
  Chunks never appear on screen.
- **Depth** comes from layering: faint light shafts that fade as you go deeper, very large silhouettes
  passing far below with parallax (cells, then jellies, then fish, then something much longer), lens
  haze in front, and bubbles of fixed size that look smaller as you grow.
- **Jets** are a part now, and dashing needs them. Shift fires them, and a dash is a ram: spines and
  jaws hit 1.6 times harder for a moment, and ice shatters.

What testing caught: the witness scene's hunter killed me within seconds of the scene ending; the
tier-four pool fell to 45 fps because old chunks were never dropped and every obstacle was tested
against every food item; jellies and plankton spawned in far chunks were culled the same frame; the
first impact flash covered the whole screen. All fixed and re-checked.

Honest caveats:

- **Not played by hand end to end.** I drove it with real queued input for the title, Enter, the
  skips, Tab, clicking a gene onto the membrane, Commit and a Shift dash. To reach the later tiers I
  added growth from a script and gave myself invulnerability, so the pacing of a real run is unmeasured.
- **Balance is a first guess.** Growth needs 24, 38, 52 and 66 points; sugar is worth 1, protein 3. Wild
  hunters are as aggressive as before and now also scale with you. Early deaths were common in my blind
  swims, so tier one may want gentler hunters.
- **No true refraction.** The "distortion" is the existing lens-distortion and aberration pulses on big
  moments, plus moving water drawn as streaks. A real refraction pass would need the camera's colour
  texture and a grab of transparent objects, which this renderer setup doesn't provide cheaply.
- **Finlets and jellies are pool-only.** They aren't species with a memory, so they won't follow you to
  land the way the five named lineages do.

### Pacing the field notes

First hand playtest: the notes came too fast and stacked up after the hunter scene, so they were
rushed rather than read.

- **The pool slows to a tenth of normal speed while a new note is read,** and stays slow until you
  hold any key or mouse button for a second (see below). Presses in the first 1.5 seconds don't count,
  so a note that arrives mid-keypress isn't skipped unseen. After that, "hold any key to continue" fades in at the note's corner.
  Notes are paced in real time, with 4 quiet seconds between them.
- **The hunter scene no longer follows the first growth.** The core sequence is now: swim, eat, grow,
  vigor, then a *Taste the pool* checklist (sugar, minerals and lumen, each with what it looks like,
  ticked off as eaten). Then a persistent *Others* note asks you to signal peace (E) to another cell.
  The note stays up until you do it. The hunter scene follows 20 seconds later, leaving time to try
  signalling on more cells. While you are still learning
  your foods, minerals and lumen spawn more often, and the checklist scatters some just past the edge
  of the view.
- **After the scene, one note instead of a burst of cards.** *Your body can change* says the line already
  knows several adaptations and stays up until you press Tab; the editor shows which. Discovery cards
  resume once the editor has been seen. Situational notes (currents, ice, husks, bells, vents, mood)
  wait until all of this is done.
- Protein (the fourth food) is introduced in that note, since eating it needs the mandibles the scene
  reveals.

### Second playtest notes

- **Editing is free until you commit.** The genome editor keeps a running bill of everything changed
  since it opened: parts added (full price), parts the body already had taken off (half back), and net
  steps of reshaping. Elongate twice and shorten once and you owe one step. *Undo all changes* puts the
  body back at no cost, and only *Commit genome* pays. The wallet shows what will be left after commit,
  and part prices are coloured against that.
- **Notes need a one-second hold, not a tap.** After the lock-out, a fresh press has to be held while a
  small wheel beside "hold any key to continue" charges; letting go drains it. A key that was already
  down when the note arrived (steering) doesn't count. The same hold now moves the hunter scene's
  captions on: each stays until read, and the hunter keeps feeding until the last one is.
- **No hunters before the hunter scene.** While the guided pool is still teaching feeding and
  befriending, random spawns are grazers only. The scene introduces the first hunter. Spawns named
  explicitly (the scene, the debug panel) are unaffected. Jellies don't appear before size III anyway.
- **Befriending shows its progress.** Every call (or kill) that changes how a species sees you rings
  that lineage's members on screen, floats the change over the nearest ("+7% Kryith"), and brings up a
  meter above the hint bar: species, attitude, a bar for how far through that attitude you are, and
  "57% of the way to friendly". The percentage is the share of the way to the next attitude, so a
  wary species needs about seven calls to become friendly. Crossing into a new attitude says so.
- **Bodies bend.** A pool cell's midline is a few damped springs: a C curl, an S kink, and a swimming
  wave from head to tail. Turning curls the body along the path its head took, swimming ripples it, and
  collisions with cells or rocks bend it where they land (and nudge its heading). The membrane, parts
  and part tips follow the bend, so spines and jaws hit where they appear to be. Long bodies are supple
  and turn a little more slowly; round cells barely bend. The editor preview stays rigid so parts land
  where you click. This is pool-only; the shore's creatures use their own rig.

### Working title: From Cells

The game is now called *From Cells* (title screen, product name, editor menu, docs). The code
namespace and shader names stay `LongMemory`: they are internal, and renaming them would touch every
file for no player-visible gain. The species-remember-you premise lives on in the tagline.

### Seeing the bones

The debug panel has a **Skeletons** toggle that draws every body's structure over the game, through
the flesh, in all three chapters. Cyan is the live spine (the pool's springs, or the land's chain of
nodes following the head), grey is that spine at rest, green ties each part to the spine, orange is
each leg's IK (hip, knee, foot) with red for a foot mid-step, and violet is tail chains. Lines are drawn
after the camera renders, as camera-facing strips of constant pixel width, because GL lines are one
pixel. The devlog's *Try it* cell has the same view, with live meters for the three springs.

### A pause menu, and Infinite that gives back

- **Pause:** Esc or P in any of the three chapters, but not during a cutscene or with the editor open.
  Game time eases to a stop over about a third of a second while the world dims behind a panel with
  Resume, music and effects volume sliders (saved between sessions), and Return to menu, which asks for
  a second click before abandoning the run. While paused the stage reads no input; on resume time eases
  back in. The menu runs before the stages each frame, so the Escape that skips a cutscene never also
  pauses.
- **Infinite** now puts the stage's currency aside when switched on and restores it when switched off,
  keeping anything bought in between.

### Keeping the surprise, and more worlds

- **No spoilers in the HUD.** The Pool / Shore / Fire tabs at the bottom of the screen are gone, and
  the stage card reads "EVOLUTION · 01" without saying how many chapters there are.
- **Unfound genes stay hidden on land.** Leaving the pool used to teach every gene. Now the line keeps
  what it found, whatever its body carries after the metamorphosis, and leg pairs (no walking line can
  be without them). The land editor lists only those; there is no "Undiscovered" row to count. Each
  missing gene lies in an *ancient fossil* further inland, marked by a tall amber beacon (your own dead
  are violet). Touching one teaches a gene with a banner and a log line. The pool editor keeps its
  clue rows, because there they teach how discovery works. Debug: *Learn all genes*, *Go to an ancient
  fossil*.
- **Eight worlds.** A pool biome is now one `BiomeProfile`: its formations per tier, how much food
  drifts and what share of it is mineral or lumen, how crowded the pool is, what share of wild cells
  hunt, the colour of its crystal spires, and a mood the planet keeps drifting back to (35% of shifts,
  when it isn't already in it). The four originals keep their layouts; Glacial now leans to frost,
  Kelp to bloom and Vent to scorch. New:
  - **Brine:** pink salt towers, half the food, three times the minerals, fewer cells. You can afford
    parts sooner than you can afford to grow. Leans to scorch.
  - **Bloom:** a plankton boom. Food and lumen everywhere, and a third more cells, mostly grazers,
    come for it. Jellies drift in from the shallows. Leans to bloom.
  - **Trench:** cold and deep. Little grows, half again as many hunters, and vents come early as the
    warm places to feed. Leans to frost.
  - **Tidal:** currents and eddies from the very first size, carrying food (and you).

### Five stranger worlds

Each of these adds one rule of its own, set on its `BiomeProfile` (thirteen worlds in all):

- **Acid:** a dark acid-green stain closes in from the screen edges (the same vignette as Silt's murk;
  each world can set its own `Haze`). The water takes 0.5 vigor a second, roughly doubling hunger; armour turns it aside (each
  pair of carapace plates removes about a third). Living there adds strain to the planet, so moods
  shorten and turn harsher the longer you stay. Leans to scorch.
- **Silt:** you see about a third less, and a murk vignette in the world's colour closes in from the
  screen edges (drawn under the panels). Hunters are a little more common. The Ocellus matters here.
- **Ice-locked:** about two thirds of drifting food arrives frozen, shown as an ice shell around it.
  Nothing can eat it until a scorch thaws the whole pool, a vent warms the water around it, or you
  dash through it. Never during the first lessons. Vents appear from the shallows on.
- **Dead pool:** three species instead of five, fewer cells overall, more food each, and every kill or
  kindness moves a species twice as far. The species count is settled when the title screen is left,
  so rerolling the world there gets the right number. The HUD blanks unused species rows.
- **Crater:** three times the ancestral husks, so parts are found fast, but less food and more grit.

Checked in play: the Silt murk, 160 frozen foods all thawing within four seconds of a scorch, Acid
draining about double and raising strain, the Dead pool's three species carried through the shore,
the fire and the record without errors, and Crater's extra husks.

### Two layers, and tuning in assets

The code now has a strict generic layer. `Assets/Core` (assembly `Core`, with `Core.Editor` and
`Core.Tests`) holds code that knows nothing about this game: mesh builders, springs and easing,
particle bursts, the synth and volume settings, debug helpers, the code-built uGUI toolkit and its theme,
and `SettingsAsset<T>`. The game (`Assets/Game`, assembly `LongMemory`) references Core, and Core cannot
reference the game. Where Core needs something game-specific (the click sound, the material bursts draw
with, whether the skeleton overlay is on), the game passes it in. The README's *How the code is
organised* has the rule and the layout. The game's own `Code/Core` folder became `Code/Flow`.

Balance, colours and timings moved out of code into settings assets (ScriptableObjects at
`Resources/Settings`, read live so Inspector edits apply even in play mode): `UiTheme` (Core),
`GamePalette`, `PlanetSettings`, `PoolSettings` and `InterfaceSettings`. Each pool biome is now its own
asset in `Data/Biomes`, so a new world needs no code; the `PoolBiome` enum is gone. Terrain went from
code to data: each size tier carries its own formation odds, and each biome a list of rules that reshape
them. A one-off migration wrote the thirteen biome assets; all 572 terrain odds (13 biomes × 4 tiers × 11
formations) were checked against the old formulas and match exactly, and a full run from title to
record plays without errors.

Still in code, and next in line for assets: the gene catalogue (costs and trait modifiers), the shore's
and the fire's balance numbers, nutrient growth worths, and the synth's sound recipes.

### The rest of the numbers, and sounds you can read

- **Gene catalogue and balance in assets.** `GeneCatalog` now holds every gene (prices, names, blurbs,
  clues, trait effects, pairing) and the land editor's body-shape rules. New `ShoreSettings`,
  `FireSettings` and `SpeciesSettings`, plus additions to `PoolSettings` (growth and healing per
  nutrient, swimming, bending, wild cells, hazards, discovery thresholds, the hunter scene) and
  `InterfaceSettings` (note pacing, transitions, the standing meter), cover the game's balance. Every
  field has a tooltip. All 113 migrated numbers were checked against the constants they replaced.
  What stays in code is structure rather than balance: mesh resolutions, world-grid geometry, the
  genesis animation's timeline, and layout sizes.
- **Sound recipes.** Each sound used to be a line of synth maths. It is now a `SynthRecipe` (in Core):
  layers of a waveform at a pitch that slides, accelerates or steps through notes, shaped by a hold,
  pluck or swell envelope, with optional fade, vibrato, warble and flutter. The `SoundBank` asset holds
  the twenty effects and the music (bell, drone, scale, each mood's key and tempo). Every sound was
  rendered both ways and matches sample for sample. In play mode, editing a recipe plays it at once.
- **Devlog chapter 19** maps the game's systems: what drives what, from the run of chapters through the
  shared memory down to Core.

### The synth moves to a shared library

`Synth` and `SynthRecipe` left Core for Groundwork, a library of engine-agnostic packages shared with other projects, as a
git submodule in `shared/groundwork`. A small Unity package beside it turns recipes into AudioClips and keeps the
Inspector's headings, tooltips and slider. The `SoundBank` asset is unchanged. All 22 sounds were rendered both ways and
match to within rounding. Noise now starts from the same seed for every sound, so a recipe always gives the same samples.

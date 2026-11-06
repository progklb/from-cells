# Long Memory: progress notes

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

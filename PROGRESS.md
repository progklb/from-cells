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

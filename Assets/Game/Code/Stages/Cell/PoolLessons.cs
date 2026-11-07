namespace LongMemory
{
    /// <summary>What the pool's field notes need to know about the player's progress.</summary>
    public interface IPoolLessons
    {
        bool Guidance { get; }
        bool Hatched { get; }
        bool InCutscene { get; }
        float Travelled { get; }
        int Eaten { get; }
        float VigorFraction { get; }
        bool OtherInView { get; }
        bool Pulsed { get; }
        bool Witnessed { get; }
        bool LabOpened { get; }
        int Capacity { get; }
        bool KnowsJets { get; }
        bool HasJets { get; }
        bool Dashed { get; }
        bool InCurrent { get; }
        bool NearVent { get; }
        bool NearJelly { get; }
        bool NearIce { get; }
        bool NearHusk { get; }
        int MoodShifts { get; }
        Mood Mood { get; }
    }

    /// <summary>
    /// The pool's curriculum. Core lessons come in a fixed order, each waiting for the last; the
    /// situational ones wait for the thing they describe to actually be on screen.
    /// </summary>
    public static class PoolLessons
    {
        public static void Teach(PoolGuide guide, IPoolLessons s)
        {
            if (!s.Guidance) return;
            bool swum = false, fed = false, grown = false, met = false, evolved = false;
            bool Calm() => s.Hatched && !s.InCutscene;

            guide.Add(new Lesson
            {
                Title = "Welcome to the pool",
                Body = "WASD, or hold the left mouse button, to swim towards the cursor. The wheel zooms.",
                Ready = Calm,
                Learned = () => s.Travelled > 14f,
                MinTime = 3f, MaxTime = 25f,
                Shown = () => swum = true,
            });
            guide.Add(new Lesson
            {
                Title = "Eat",
                Body = "The green motes are sugars. Your filter mouth takes them in: swim through them.",
                Reveal = HudPart.Hint,
                Ready = () => swum && Calm(),
                Learned = () => s.Eaten >= 4,
                MaxTime = 40f,
                Shown = () => fed = true,
            });
            guide.Add(new Lesson
            {
                Title = "Grow",
                Body = "Everything you eat feeds your growth. Fill the bar and your line grows larger.",
                Reveal = HudPart.Summary | HudPart.Growth,
                Ready = () => fed && s.Eaten >= 4 && Calm(),
                MinTime = 6f,
                Shown = () => grown = true,
            });
            guide.Add(new Lesson
            {
                Title = "Vigor",
                Body = "Living costs vigor; eating restores it. When it runs out this generation ends, and the next hatches with a little less.",
                Reveal = HudPart.Vigor,
                Ready = () => grown && Calm(),
                MinTime = 7f,
            });
            guide.Add(new Lesson
            {
                Title = "Others",
                Body = "Other lineages share the pool. A red core marks a hostile cell. Every species remembers how you treat it: E signals peace.",
                Reveal = HudPart.Readouts,
                Ready = () => grown && s.OtherInView && Calm(),
                Learned = () => s.Pulsed,
                MinTime = 5f, MaxTime = 16f,
                Shown = () => met = true,
            });
            guide.Add(new Lesson
            {
                Title = "Your body can change",
                Body = $"What you absorb is material for new parts: sugar, protein, minerals and lumen, each building different things. TAB opens the genome editor.",
                Reveal = HudPart.Wallet | HudPart.Log | HudPart.Tabs | HudPart.Readouts,
                Ready = () => s.Witnessed && Calm(),
                Learned = () => s.LabOpened,
                MinTime = 4f, MaxTime = 45f,
                Shown = () => evolved = true,
            });
            guide.Add(new Lesson
            {
                Title = "Discovery",
                Body = "No line starts out knowing every part. Yours learns from what it eats, what wounds it and where it goes. Undiscovered genes show a clue in the editor.",
                Ready = () => evolved && s.LabOpened && Calm(),
                MinTime = 8f,
            });
            guide.Add(new Lesson
            {
                Title = "Room to grow",
                Body = "A small body only has room for a few genes. Each size you reach makes room for more.",
                Ready = () => evolved && s.LabOpened && s.Capacity > 4 && Calm(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Jets",
                Body = "SHIFT fires your jets: ram prey with spines, crack ice for its minerals, or get away.",
                Ready = () => evolved && s.HasJets && Calm(),
                Learned = () => s.Dashed,
                MinTime = 3f, MaxTime = 25f,
            });
            guide.Add(new Lesson
            {
                Title = "Currents",
                Body = "Moving water carries everything in it, food included. Cross at an angle, or ride it.",
                Ready = () => met && s.InCurrent && Calm(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Ice",
                Body = "Mineral locked in crystal. Too hard to graze, but a dash will shatter it.",
                Ready = () => met && s.NearIce && Calm(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Ancestral husk",
                Body = "The empty membrane of an older line. Touch it: your line can read what that body knew how to build.",
                Ready = () => grown && s.NearHusk && Calm(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Stinging bells",
                Body = "Their threads sting anything that brushes them. Killed, they spill lumen.",
                Ready = () => s.NearJelly && Calm(),
                MinTime = 6f,
            });
            guide.Add(new Lesson
            {
                Title = "Thermal vent",
                Body = "It scalds any cell without heat tolerance, but sheds minerals constantly. A carapace resists the heat.",
                Ready = () => s.NearVent && Calm(),
                MinTime = 7f,
            });
            guide.Add(new Lesson
            {
                Title = "The planet's mood",
                Body = "The climate has shifted. Frost slows cells without insulation; scorch burns those without a carapace. The planet log tracks it.",
                Reveal = HudPart.Readouts | HudPart.Log,
                Ready = () => s.MoodShifts > 0 && grown && Calm(),
                MinTime = 8f,
            });
        }
    }
}

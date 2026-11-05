namespace LongMemory
{
    /// <summary>What a genome can actually do. Summed from parts, then nudged by instinct.</summary>
    public struct Traits
    {
        public float Speed, Bite, Thorns, Armor, Sight, Charm, Venom, FrostGuard, HeatGuard;
        public bool EatsPlants, EatsMeat;

        public static Traits operator +(Traits a, Traits b) => new Traits
        {
            Speed = a.Speed + b.Speed, Bite = a.Bite + b.Bite, Thorns = a.Thorns + b.Thorns,
            Armor = a.Armor + b.Armor, Sight = a.Sight + b.Sight, Charm = a.Charm + b.Charm,
            Venom = a.Venom + b.Venom, FrostGuard = a.FrostGuard + b.FrostGuard, HeatGuard = a.HeatGuard + b.HeatGuard,
            EatsPlants = a.EatsPlants || b.EatsPlants, EatsMeat = a.EatsMeat || b.EatsMeat,
        };

        public Traits Scaled(float s) => new Traits
        {
            Speed = Speed * s, Bite = Bite * s, Thorns = Thorns * s, Armor = Armor * s, Sight = Sight * s,
            Charm = Charm * s, Venom = Venom * s, FrostGuard = FrostGuard * s, HeatGuard = HeatGuard * s,
            EatsPlants = EatsPlants, EatsMeat = EatsMeat,
        };
    }
}

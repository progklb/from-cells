namespace LongMemory
{
    /// <summary>What a genome can actually do. Summed from parts, then nudged by instinct.</summary>
    [System.Serializable]
    public struct Traits
    {
        public float Speed, Bite, Thorns, Armor, Sight, Charm, Venom, FrostGuard, HeatGuard;
        /// <summary>Dash strength. Zero means the body has no way to burst forward.</summary>
        public float Jets;
        public bool EatsPlants, EatsMeat;

        public bool CanDash => Jets > 0f;

        public static Traits operator +(Traits a, Traits b) => new Traits
        {
            Speed = a.Speed + b.Speed, Bite = a.Bite + b.Bite, Thorns = a.Thorns + b.Thorns,
            Armor = a.Armor + b.Armor, Sight = a.Sight + b.Sight, Charm = a.Charm + b.Charm,
            Venom = a.Venom + b.Venom, FrostGuard = a.FrostGuard + b.FrostGuard, HeatGuard = a.HeatGuard + b.HeatGuard,
            Jets = a.Jets + b.Jets,
            EatsPlants = a.EatsPlants || b.EatsPlants, EatsMeat = a.EatsMeat || b.EatsMeat,
        };

        public Traits Scaled(float s) => new Traits
        {
            Speed = Speed * s, Bite = Bite * s, Thorns = Thorns * s, Armor = Armor * s, Sight = Sight * s,
            Charm = Charm * s, Venom = Venom * s, FrostGuard = FrostGuard * s, HeatGuard = HeatGuard * s,
            Jets = Jets * s,
            EatsPlants = EatsPlants, EatsMeat = EatsMeat,
        };
    }
}

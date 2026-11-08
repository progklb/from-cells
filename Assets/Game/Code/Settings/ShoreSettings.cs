using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>The shore's balance: how the chapter is won, who lives there, and how bodies move and fight on land.</summary>
    [CreateAssetMenu(menuName = "From Cells/Shore Settings", fileName = "ShoreSettings")]
    public sealed class ShoreSettings : SettingsAsset<ShoreSettings>
    {
        [Header("Progress")]
        [Tooltip("Awakening needed to finish the shore. Earned by feeding, fighting, making peace and finding fossils.")]
        public int AwakeningGoal = 110;
        [Tooltip("Biomass given on landing, on top of what the pool's leftover nutrients became.")]
        public int BiomassGift = 25;
        [Tooltip("Most fossils of your own dead placed on the land.")]
        public int MaxFossils = 14;
        [Tooltip("Seconds before a new generation hatches at the nest after a death.")]
        public float RespawnDelay = 2f;

        [Header("Vitals")]
        [Tooltip("Vigor lost per second just by being alive.")]
        public float HungerDrain = 0.35f;
        [Tooltip("Vigor lost per second at full exposure to frost or scorch.")]
        public float ClimateDrain = 1.2f;

        [Header("Population")]
        [Tooltip("Wild animals kept around you.")]
        public int WildTarget = 18;
        [Tooltip("Wild animals appear between these distances from you...")]
        public float SpawnNear = 45f, SpawnFar = 70f;
        [Tooltip("...and are removed beyond this one.")]
        public float CullRange = 110f;
        [Tooltip("Multiplies wild animals' speed against yours (grudges make them a little faster).")]
        public float WildSpeed = 0.62f;
        [Tooltip("How far wild animals notice you.")]
        public float WildSight = 22f;

        [Header("Companions and calls")]
        [Tooltip("Most animals that can follow you at once.")]
        public int MaxCompanions = 3;
        [Tooltip("How close a companion stays before it walks after you.")]
        public float FollowDistance = 7f;
        [Tooltip("How close an animal must be to answer its call.")]
        public float CallRange = 11f;
        [Tooltip("Seconds between the notes of a call.")]
        public float NoteGap = 0.5f;
        [Tooltip("Seconds you have to answer a call.")]
        public float AnswerTime = 7f;

        [Header("The nest")]
        [Tooltip("How close to the nest you must be to open the editor.")]
        public float NestRange = 9f;

        [Header("Moving")]
        [Tooltip("Walking speed before traits.")]
        public float BaseSpeed = 5f;
        [Tooltip("Multiplies speed for a line with no legs.")]
        public float LeglessPenalty = 0.6f;
        [Tooltip("Multiplies speed in water.")]
        public float WaterPenalty = 0.55f;
        public float Acceleration = 26f;
        [Tooltip("How quickly a body turns to face where it walks.")]
        public float TurnRate = 7f;
        public float JumpSpeed = 7.5f;
        public float Gravity = 20f;

        [Header("Fighting")]
        [Tooltip("Seconds between attacks.")]
        public float AttackCooldown = 0.7f;
        [Tooltip("Speed of the lunge that comes with an attack.")]
        public float LungeSpeed = 9f;
        [Tooltip("Damage every attack does, on top of bite and thorns.")]
        public float BaseHit = 3f;
        [Tooltip("Share of a defender's thorns that hurts whoever attacks it.")]
        public float ThornReturn = 0.3f;

        [Header("Food and finds")]
        [Tooltip("How close you must be to eat.")]
        public float EatRange = 2.4f;
        [Tooltip("How close you must be to unearth a fossil.")]
        public float FossilRange = 3.2f;
        [Tooltip("Seconds a grazed plant takes to grow back.")]
        public float Regrow = 20f;
        [Tooltip("Seconds a carcass lies before it is gone.")]
        public float CarrionLife = 26f;
    }
}

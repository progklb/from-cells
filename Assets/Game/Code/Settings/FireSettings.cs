using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>The fire's balance: what the tribe starts with, what things cost, and how its people, rivals and camps behave.</summary>
    [CreateAssetMenu(menuName = "From Cells/Fire Settings", fileName = "FireSettings")]
    public sealed class FireSettings : SettingsAsset<FireSettings>
    {
        [Header("Starting out")]
        public int StartMembers = 4;
        public int StartFood = 30;

        [Header("Costs, in food")]
        [Tooltip("A new member of the tribe.")]
        public int MemberCost = 15;
        public int SpearCost = 8, FluteCost = 8, BasketCost = 6;

        [Header("Gathering")]
        [Tooltip("Food a gatherer brings home with a basket...")]
        public int FoodPerBasket = 6;
        [Tooltip("...and with bare hands.")]
        public int FoodPerHands = 3;
        [Tooltip("Food a friendly camp gives as a gift.")]
        public int GiftFood = 8;

        [Header("Rivals")]
        public int RivalCamps = 3;
        [Tooltip("People in each rival camp.")]
        public int RivalUnits = 5;
        [Tooltip("How far from your fire rival camps are placed (searched inwards if there's no room).")]
        public float RivalRing = 78f;
        [Tooltip("Seconds before the first rival raid; each further camp waits 25 seconds more.")]
        public float FirstRaid = 75f;
        [Tooltip("How close a threat to a rival camp must be before it defends itself.")]
        public float DefendRange = 22f;

        [Header("Fighting")]
        public float AttackRange = 2.8f;
        [Tooltip("Seconds between attacks.")]
        public float AttackCooldown = 0.9f;
        [Tooltip("How far an idle member will go to meet an enemy.")]
        public float AggroRange = 11f;
        [Tooltip("Damage to a camp per hit (spears double it).")]
        public float SiegeDamage = 7f;

        [Header("Peace")]
        [Tooltip("How close a flute player must be to serenade a camp.")]
        public float SerenadeRange = 16f;
        [Tooltip("Kinship a serenade earns per second, scaled by charm.")]
        public float SerenadeRate = 0.011f;

        [Header("The camp")]
        [Tooltip("How far the fire's warmth reaches.")]
        public float WarmRadius = 15f;
        [Tooltip("Vigor the fire restores per second to those near it.")]
        public float FireHeal = 2.5f;
        [Tooltip("Vigor lost per second at full exposure to frost or scorch, away from the fire.")]
        public float ClimateDrain = 0.4f;
        [Tooltip("How much damage a camp takes before it falls.")]
        public float MaxIntegrity = 300f;
        [Tooltip("An order given this close to a camp means that camp.")]
        public float CampOrderRadius = 11f;
        [Tooltip("How close to the fire counts as home.")]
        public float HomeArrival = 7f;
        [Tooltip("Walking speed of the tribe's people.")]
        public float WalkSpeed = 3.6f;

        [Header("Pacing")]
        [Tooltip("Seconds after the last member dies before survivors drift back to the fire.")]
        public float SurvivorDelay = 8f;
        [Tooltip("Seconds a notice stays on screen.")]
        public float NoticeTime = 6f;
    }
}

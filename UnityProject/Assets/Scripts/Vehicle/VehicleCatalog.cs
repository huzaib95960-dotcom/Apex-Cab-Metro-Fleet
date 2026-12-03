using UnityEngine;

namespace ApexCab.Vehicle
{
    public enum TaxiTier
    {
        UrbanExpress,
        CargoShortcut,
        AllWeatherExpedition,
        VipExecutive,
        HyperLegend
    }

    public class VehicleSpec
    {
        public int Index;
        public string DisplayName;
        public string Subtitle;
        public string ResourcePath;
        public TaxiTier Tier;
        public int UnlockCost;
        public float TargetLengthMeters;
        public float MaxSpeedKmh;
        public float Acceleration;
        public float BrakeForce;
        public float HandlingResponsiveness;
        public float DriftGripFactor;
        public float NitroBoostMultiplier;
        public float FareMultiplier;
        public float OffroadPenaltyResistance;
        public float RainGripBonus;
        public float MassKg;
        public Color AccentColor;
        public Color FallbackBodyColor;
    }

    /// <summary>
    /// Defines all 5 user-provided GLB vehicles with distinct handling physics and taxi contract classes.
    /// </summary>
    public static class VehicleCatalog
    {
        public static readonly VehicleSpec[] Fleet = new VehicleSpec[]
        {
            new VehicleSpec
            {
                Index = 0,
                DisplayName = "Apex GT-S Coupe",
                Subtitle = "Agile Urban Express Taxi",
                ResourcePath = "Vehicles/sports-car",
                Tier = TaxiTier.UrbanExpress,
                UnlockCost = 0,
                TargetLengthMeters = 4.45f,
                MaxSpeedKmh = 185f,
                Acceleration = 27f,
                BrakeForce = 36f,
                HandlingResponsiveness = 1.08f,
                DriftGripFactor = 0.58f,
                NitroBoostMultiplier = 1.38f,
                FareMultiplier = 1.0f,
                OffroadPenaltyResistance = 0.25f,
                RainGripBonus = 0.0f,
                MassKg = 1420f,
                AccentColor = new Color(1.0f, 0.78f, 0.12f),
                FallbackBodyColor = new Color(0.95f, 0.68f, 0.08f)
            },
            new VehicleSpec
            {
                Index = 1,
                DisplayName = "Titan Hauler 4x4",
                Subtitle = "Cargo & Park-Shortcut Utility Cab",
                ResourcePath = "Vehicles/pickup-truck",
                Tier = TaxiTier.CargoShortcut,
                UnlockCost = 1200,
                TargetLengthMeters = 5.05f,
                MaxSpeedKmh = 162f,
                Acceleration = 23f,
                BrakeForce = 32f,
                HandlingResponsiveness = 0.94f,
                DriftGripFactor = 0.64f,
                NitroBoostMultiplier = 1.32f,
                FareMultiplier = 1.35f,
                OffroadPenaltyResistance = 0.90f,
                RainGripBonus = 0.20f,
                MassKg = 2150f,
                AccentColor = new Color(0.96f, 0.45f, 0.14f),
                FallbackBodyColor = new Color(0.20f, 0.46f, 0.74f)
            },
            new VehicleSpec
            {
                Index = 2,
                DisplayName = "Summit Rover 4x4",
                Subtitle = "All-Weather Storm & Luggage SUV",
                ResourcePath = "Vehicles/boxy-off-roader",
                Tier = TaxiTier.AllWeatherExpedition,
                UnlockCost = 2600,
                TargetLengthMeters = 4.78f,
                MaxSpeedKmh = 172f,
                Acceleration = 25f,
                BrakeForce = 35f,
                HandlingResponsiveness = 0.98f,
                DriftGripFactor = 0.68f,
                NitroBoostMultiplier = 1.35f,
                FareMultiplier = 1.75f,
                OffroadPenaltyResistance = 1.0f,
                RainGripBonus = 0.45f,
                MassKg = 2300f,
                AccentColor = new Color(0.22f, 0.88f, 0.62f),
                FallbackBodyColor = new Color(0.84f, 0.80f, 0.70f)
            },
            new VehicleSpec
            {
                Index = 3,
                DisplayName = "Sovereign Executive Limo",
                Subtitle = "Black-Tie VIP Chauffeur (2.5x Smooth Bonus)",
                ResourcePath = "Vehicles/luxury-limousine",
                Tier = TaxiTier.VipExecutive,
                UnlockCost = 4800,
                TargetLengthMeters = 5.48f,
                MaxSpeedKmh = 180f,
                Acceleration = 22f,
                BrakeForce = 34f,
                HandlingResponsiveness = 0.88f,
                DriftGripFactor = 0.72f,
                NitroBoostMultiplier = 1.30f,
                FareMultiplier = 2.5f,
                OffroadPenaltyResistance = 0.20f,
                RainGripBonus = 0.15f,
                MassKg = 2450f,
                AccentColor = new Color(0.88f, 0.66f, 1.0f),
                FallbackBodyColor = new Color(0.38f, 0.10f, 0.14f)
            },
            new VehicleSpec
            {
                Index = 4,
                DisplayName = "Valkyrie Hyper-Cab",
                Subtitle = "Midnight Hyper-Express Legend (3.5x Payout)",
                ResourcePath = "Vehicles/mid-engine-supercar",
                Tier = TaxiTier.HyperLegend,
                UnlockCost = 8500,
                TargetLengthMeters = 4.46f,
                MaxSpeedKmh = 248f,
                Acceleration = 36f,
                BrakeForce = 46f,
                HandlingResponsiveness = 1.20f,
                DriftGripFactor = 0.56f,
                NitroBoostMultiplier = 1.48f,
                FareMultiplier = 3.5f,
                OffroadPenaltyResistance = 0.15f,
                RainGripBonus = 0.10f,
                MassKg = 1360f,
                AccentColor = new Color(0.18f, 0.88f, 1.0f),
                FallbackBodyColor = new Color(0.98f, 0.82f, 0.10f)
            }
        };
    }
}

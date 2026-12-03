using UnityEngine;
using ApexCab.Audio;
using ApexCab.Gameplay;
using ApexCab.UI;
using ApexCab.Vehicle;
using ApexCab.World;

namespace ApexCab.Core
{
    /// <summary>
    /// Master bootstrapper & runtime coordinator for Apex Cab: Metro Fleet.
    /// Opening MainCity.unity and pressing Play automatically initializes the 4-district city,
    /// lighting/weather, 5-vehicle GLB fleet, AI traffic, fare dispatch, audio, and HUD.
    /// </summary>
    public class ApexCabGameManager : MonoBehaviour
    {
        public CareerSaveData SaveData { get; private set; }
        public MetroCityBuilder CityBuilder { get; private set; }
        public AtmosphereController Atmosphere { get; private set; }
        public TaxiVehicleController PlayerCar { get; private set; }
        public TaxiCameraRig CameraRig { get; private set; }
        public TrafficManager Traffic { get; private set; }
        public TaxiFareManager FareManager { get; private set; }
        public TaxiAudioManager AudioMgr { get; private set; }
        public TaxiHudController Hud { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            SaveData = SaveDataManager.Load();

            // 1. Build 4-District Metropolis
            CityBuilder = gameObject.AddComponent<MetroCityBuilder>();
            CityBuilder.BuildCity();

            // 2. Spawn Player Taxi on Downtown Avenue
            var carGo = new GameObject("PlayerTaxi");
            float startRoadX = CityBuilder.RoadCenters[3];
            float startRoadZ = CityBuilder.RoadCenters[2];
            carGo.transform.position = new Vector3(startRoadX + 4.2f, 0.2f, startRoadZ + 22f);
            carGo.transform.rotation = Quaternion.identity;
            PlayerCar = carGo.AddComponent<TaxiVehicleController>();
            EquipActiveVehicle();

            // 3. Setup Camera Rig
            var camObj = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            CameraRig = camObj.GetComponent<TaxiCameraRig>();
            if (CameraRig == null) CameraRig = camObj.AddComponent<TaxiCameraRig>();
            CameraRig.Target = PlayerCar;

            // 4. Atmosphere (Golden Sunset / Neon Night / Crisp Day + Rain)
            Atmosphere = gameObject.AddComponent<AtmosphereController>();
            Atmosphere.Initialize(CityBuilder, PlayerCar.transform);

            // 5. Autonomous AI Traffic
            Traffic = gameObject.AddComponent<TrafficManager>();
            Traffic.Initialize(CityBuilder, PlayerCar.transform, 22);

            // 6. Taxi Fare Dispatch & 3D GPS Arrow
            FareManager = gameObject.AddComponent<TaxiFareManager>();
            FareManager.Initialize(CityBuilder, PlayerCar);

            // 7. Dynamic Audio Engine
            AudioMgr = gameObject.AddComponent<TaxiAudioManager>();
            AudioMgr.Initialize(PlayerCar, SaveData.masterVolume);

            // 8. HUD, Minimap, Garage & Pause
            Hud = gameObject.AddComponent<TaxiHudController>();
            Hud.Initialize(this);

            // Android touch controls are generated at runtime and do not alter scene/prefab GUIDs.
            var touchControls = gameObject.AddComponent<AndroidTouchControls>();
            touchControls.Initialize(PlayerCar, CameraRig, Hud);

            // Wire Events
            PlayerCar.OnCollisionImpact += HandleCollision;
            PlayerCar.OnDriftStyleTick += amt => FareManager.RecordDriftStyle(amt);
            PlayerCar.OnHornPressed += () => AudioMgr.PlayHorn();

            FareManager.OnPassengerPickedUp += msg =>
            {
                AudioMgr.PlayPickup();
                Hud.ShowToast(msg);
            };
            FareManager.OnFareCompleted += (msg, payout, stars) =>
            {
                AudioMgr.PlayDropoff();
                SaveData.cash += payout;
                SaveData.totalFaresCompleted++;
                SaveData.rating = Mathf.Lerp(SaveData.rating, stars, 0.25f);
                if (FareManager.CurrentStreak > SaveData.bestCombo) SaveData.bestCombo = FareManager.CurrentStreak;
                SaveDataManager.Save(SaveData);
                Hud.ShowToast(msg, 5.0f);
            };
            FareManager.OnFareFailed += msg => Hud.ShowToast(msg, 4.0f);

            Hud.ShowToast($"Welcome to Apex Cab! Press G or 1-5 to drive all 5 custom GLB cars.", 5.5f);
        }

        private void Update()
        {
            if (PlayerCar != null && Atmosphere != null)
                PlayerCar.RainWetness = Atmosphere.IsRaining ? 1f : 0f;

            if (Hud != null)
                PlayerCar.InputEnabled = !Hud.IsModalOpen;

            if (Hud != null && !Hud.IsModalOpen)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) TryQuickSwap(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) TryQuickSwap(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) TryQuickSwap(2);
                else if (Input.GetKeyDown(KeyCode.Alpha4)) TryQuickSwap(3);
                else if (Input.GetKeyDown(KeyCode.Alpha5)) TryQuickSwap(4);
            }
        }

        private void HandleCollision(float impulse)
        {
            AudioMgr?.PlayCollision();
            CameraRig?.TriggerShake(Mathf.Clamp01(impulse / 18f));
            FareManager?.RecordCollision(impulse);
        }

        public void TryQuickSwap(int index)
        {
            if (index < 0 || index >= VehicleCatalog.Fleet.Length) return;
            if (!SaveData.freeRoamAllCars && !SaveData.unlockedVehicles[index])
            {
                Hud?.ShowToast($"Locked! Press G to unlock {VehicleCatalog.Fleet[index].DisplayName} or enable Free-Roam All 5 Cars.", 3.5f);
                return;
            }
            SaveData.activeVehicleIndex = index;
            EquipActiveVehicle();
            SaveDataManager.Save(SaveData);
            Hud?.ShowToast($"Switched to {VehicleCatalog.Fleet[index].DisplayName} ({VehicleCatalog.Fleet[index].Subtitle})", 3.2f);
        }

        public void SelectOrBuyVehicle(int index)
        {
            if (index < 0 || index >= VehicleCatalog.Fleet.Length) return;
            var spec = VehicleCatalog.Fleet[index];
            bool unlocked = SaveData.freeRoamAllCars || SaveData.unlockedVehicles[index];
            if (!unlocked)
            {
                if (SaveData.cash >= spec.UnlockCost)
                {
                    SaveData.cash -= spec.UnlockCost;
                    SaveData.unlockedVehicles[index] = true;
                    SaveData.activeVehicleIndex = index;
                    EquipActiveVehicle();
                    SaveDataManager.Save(SaveData);
                    Hud?.ShowToast($"Purchased & equipped {spec.DisplayName}!", 3.5f);
                }
                else
                {
                    Hud?.ShowToast($"Need ${spec.UnlockCost - SaveData.cash:N0} more to buy {spec.DisplayName}.", 3.0f);
                }
                return;
            }

            SaveData.activeVehicleIndex = index;
            EquipActiveVehicle();
            SaveDataManager.Save(SaveData);
        }

        public void UpgradeVehicle(int index)
        {
            if (index < 0 || index >= VehicleCatalog.Fleet.Length) return;
            int lv = SaveData.engineUpgrades[index];
            if (lv >= 5) return;
            int cost = 400 + lv * 350;
            if (SaveData.cash < cost)
            {
                Hud?.ShowToast($"Need ${cost - SaveData.cash:N0} more for Tune Lv.{lv + 1}.", 3.0f);
                return;
            }
            SaveData.cash -= cost;
            SaveData.engineUpgrades[index] = lv + 1;
            SaveData.nitroUpgrades[index] = lv + 1;
            if (SaveData.activeVehicleIndex == index) EquipActiveVehicle();
            SaveDataManager.Save(SaveData);
        }

        public void ToggleFreeRoamAllCars()
        {
            SaveData.freeRoamAllCars = !SaveData.freeRoamAllCars;
            SaveDataManager.Save(SaveData);
        }

        public void ResetCareer()
        {
            SaveData = SaveDataManager.Reset();
            EquipActiveVehicle();
            FareManager?.GenerateNextFare();
            Hud?.ShowToast("Career progress reset.", 3.0f);
        }

        private void EquipActiveVehicle()
        {
            int idx = Mathf.Clamp(SaveData.activeVehicleIndex, 0, VehicleCatalog.Fleet.Length - 1);
            PlayerCar.EquipVehicle(VehicleCatalog.Fleet[idx], SaveData.engineUpgrades[idx], SaveData.nitroUpgrades[idx]);
        }

        private void OnApplicationQuit()
        {
            SaveDataManager.Save(SaveData);
        }
    }
}

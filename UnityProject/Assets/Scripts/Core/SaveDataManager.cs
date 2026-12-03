using System;
using UnityEngine;

namespace ApexCab.Core
{
    [Serializable]
    public class CareerSaveData
    {
        public int cash = 500;
        public float rating = 4.6f;
        public int totalFaresCompleted = 0;
        public int bestCombo = 0;
        public int activeVehicleIndex = 0;
        public bool freeRoamAllCars = true;
        public bool[] unlockedVehicles = new bool[] { true, false, false, false, false };
        public int[] engineUpgrades = new int[] { 0, 0, 0, 0, 0 };
        public int[] nitroUpgrades = new int[] { 0, 0, 0, 0, 0 };
        public float masterVolume = 0.85f;
    }

    public static class SaveDataManager
    {
        private const string SaveKey = "ApexCabMetroFleet_Save_v1";

        public static CareerSaveData Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try
                {
                    string json = PlayerPrefs.GetString(SaveKey, "");
                    if (!string.IsNullOrEmpty(json))
                    {
                        var data = JsonUtility.FromJson<CareerSaveData>(json);
                        if (data != null && data.unlockedVehicles != null && data.unlockedVehicles.Length == 5)
                            return data;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[ApexCab] Save load fallback: " + ex.Message);
                }
            }
            return new CareerSaveData();
        }

        public static void Save(CareerSaveData data)
        {
            if (data == null) return;
            try
            {
                PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ApexCab] Save failed: " + ex.Message);
            }
        }

        public static CareerSaveData Reset()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            return new CareerSaveData();
        }
    }
}

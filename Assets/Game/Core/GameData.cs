using System;
using UnityEngine;

namespace OtKassy.Game
{
    [Serializable]
    public sealed class GameData
    {
        public int schemaVersion = 1;
        public string playerName = "Игрок";
        public string gender = "Мужчина";
        public int age = 21;
        public string difficulty = "Сложная";

        public int money = 300;
        public int totalEarned;
        public int completedShifts;
        public int cashierMistakes;
        public int cashierRating = 100;

        [Range(0, 100)] public float health = 100f;
        [Range(0, 100)] public float energy = 82f;
        [Range(0, 100)] public float hunger = 24f;
        [Range(0, 100)] public float thirst = 20f;
        [Range(0, 100)] public float stress = 12f;
        [Range(0, 100)] public float hygiene = 82f;
        [Range(0, 100)] public float mood = 75f;
        public float sleepDebtHours;

        public int day = 1;
        public int minuteOfDay = 8 * 60;
        public string lastScene = "Apartment";
        public string nextSpawnPoint = "Spawn_Default";
        public bool hasPlayerPosition;
        public float playerX;
        public float playerY;
        public float playerZ;
        public float playerYaw;

        public int breadCount;
        public int eggsCount;
        public int pastaCount;
        public int waterCount;
        public int milkCount;

        public int followers;
        public long totalViews;
        public int totalLikes;
        public string channelName = "Мой первый канал";

        public bool hasPet;
        public string petType = "";
        public string petName = "Питомец";
        public float petHunger = 20f;
        public float petMood = 80f;
        public bool ownsCatCarrier;
        public bool ownsDogLeash;
        public bool ownsHamsterCage;
        public bool ownsParrotCage;
        public bool ownsTurtleHabitat;
        public bool ownsRoachContainer;

        // Cashier shift is serialized so quitting mid-shift never silently resets progress.
        public bool cashierShiftActive;
        public bool cashierShiftPaid;
        public int cashierOrdersCompleted;
        public int[] cashierOrderCounts = new int[6];
        public int[] cashierCartCounts = new int[6];
        public int cashierPhase;

        public string lastSavedUtc = "";

        public void Normalize()
        {
            schemaVersion = 1;
            playerName = string.IsNullOrWhiteSpace(playerName) ? "Игрок" : playerName.Trim();
            gender = string.IsNullOrWhiteSpace(gender) ? "Мужчина" : gender;
            age = Mathf.Clamp(age, 18, 65);
            difficulty = "Сложная";
            money = Mathf.Max(0, money);
            health = Mathf.Clamp(health, 0f, 100f);
            energy = Mathf.Clamp(energy, 0f, 100f);
            hunger = Mathf.Clamp(hunger, 0f, 100f);
            thirst = Mathf.Clamp(thirst, 0f, 100f);
            stress = Mathf.Clamp(stress, 0f, 100f);
            hygiene = Mathf.Clamp(hygiene, 0f, 100f);
            mood = Mathf.Clamp(mood, 0f, 100f);
            sleepDebtHours = Mathf.Clamp(sleepDebtHours, 0f, 72f);
            day = Mathf.Max(1, day);
            minuteOfDay = Mathf.Clamp(minuteOfDay, 0, 1439);
            lastScene = string.IsNullOrWhiteSpace(lastScene) ? "Apartment" : lastScene;
            nextSpawnPoint = string.IsNullOrWhiteSpace(nextSpawnPoint) ? "Spawn_Default" : nextSpawnPoint;
            breadCount = Mathf.Max(0, breadCount);
            eggsCount = Mathf.Max(0, eggsCount);
            pastaCount = Mathf.Max(0, pastaCount);
            waterCount = Mathf.Max(0, waterCount);
            milkCount = Mathf.Max(0, milkCount);
            followers = Mathf.Max(0, followers);
            totalViews = Math.Max(0L, totalViews);
            cashierRating = Mathf.Clamp(cashierRating, 0, 100);
            cashierOrdersCompleted = Mathf.Clamp(cashierOrdersCompleted, 0, 5);
            cashierOrderCounts = NormalizeCounts(cashierOrderCounts);
            cashierCartCounts = NormalizeCounts(cashierCartCounts);
            if (!cashierShiftActive) cashierPhase = 0;
        }

        private static int[] NormalizeCounts(int[] values)
        {
            int[] result = new int[6];
            if (values == null) return result;
            for (int i = 0; i < Mathf.Min(result.Length, values.Length); i++)
                result[i] = Mathf.Clamp(values[i], 0, 20);
            return result;
        }
    }

    [Serializable]
    internal sealed class LegacySaveData
    {
        public string playerName;
        public string gender;
        public int age;
        public int money;
        public int totalEarned;
        public int completedShifts;
        public int cashierMistakes;
        public int cashierRating;
        public float health;
        public float energy;
        public float hunger;
        public float thirst;
        public float stress;
        public float hygiene;
        public float mood;
        public float sleepDebt;
        public int day;
        public int minuteOfDay;
        public string currentScene;
        public int breadCount;
        public int eggsCount;
        public int pastaCount;
        public int waterCount;
        public int milkCount;

        public int followers;
        public long totalViews;
        public int totalLikes;
        public bool petOwned;
        public string petType;
        public string petName;
    }
}

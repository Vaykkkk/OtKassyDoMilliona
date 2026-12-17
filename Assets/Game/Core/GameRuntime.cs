using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OtKassy.Game
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameRuntime : MonoBehaviour
    {
        public static GameRuntime Instance { get; private set; }
        public GameData Data { get; private set; }

        private float minuteAccumulator;
        private float saveAccumulator;
        private bool isQuitting;
        private bool preserveSavedPositionOnLoad;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Data = GameSession.Data ?? GameSaveService.Load() ?? new GameData();
            Data.Normalize();
            GameSession.Data = Data;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.targetFrameRate = 60;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private void Update()
        {
            if (Data == null || SceneManager.GetActiveScene().name == "MainMenu") return;
            minuteAccumulator += Time.deltaTime * 2f; // 1 real second = 2 game minutes.
            if (minuteAccumulator >= 1f)
            {
                int minutes = Mathf.FloorToInt(minuteAccumulator);
                minuteAccumulator -= minutes;
                AdvanceMinutes(minutes);
            }

            saveAccumulator += Time.unscaledDeltaTime;
            if (saveAccumulator >= 30f)
            {
                saveAccumulator = 0f;
                CapturePlayerPosition();
                Save();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Data == null) return;
            if (scene.name != "MainMenu")
            {
                Data.lastScene = scene.name;
                if (!preserveSavedPositionOnLoad) Data.hasPlayerPosition = false;
                preserveSavedPositionOnLoad = false;
                Save();
            }
        }

        public static void EnsureRuntime()
        {
            if (Instance != null) return;
            GameObject root = new GameObject("GameRuntime_Persistent");
            root.AddComponent<GameRuntime>();
        }

        public void StartNewGame(string playerName, int age, string gender)
        {
            Data = new GameData
            {
                playerName = playerName,
                age = age,
                gender = gender,
                difficulty = "Сложная",
                money = 300,
                day = 1,
                minuteOfDay = 8 * 60,
                lastScene = "Apartment",
                nextSpawnPoint = "Spawn_ApartmentStart"
            };
            Data.Normalize();
            GameSession.Data = Data;
            Save();
            SceneManager.LoadScene("Apartment");
        }

        public void ContinueGame()
        {
            if (Data == null) Data = GameSaveService.Load() ?? new GameData();
            GameSession.Data = Data;
            string target = IsPlayableScene(Data.lastScene) ? Data.lastScene : "Apartment";
            preserveSavedPositionOnLoad = Data.hasPlayerPosition;
            SceneManager.LoadScene(target);
        }

        private static bool IsPlayableScene(string sceneName)
        {
            return sceneName == "Apartment" || sceneName == "MoscowDistrict" ||
                   sceneName == "FastFoodInterior" || sceneName == "GroceryInterior" || sceneName == "PetShopInterior";
        }

        public void Travel(string sceneName, string spawnPoint)
        {
            if (!IsPlayableScene(sceneName))
            {
                Debug.LogError("Неизвестная игровая сцена: " + sceneName);
                return;
            }
            CapturePlayerPosition();
            Data.lastScene = sceneName;
            Data.nextSpawnPoint = spawnPoint;
            Data.hasPlayerPosition = false;
            Save();
            SceneManager.LoadScene(sceneName);
        }

        public void CapturePlayerPosition()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null || Data == null) return;
            Vector3 position = player.transform.position;
            Data.playerX = position.x;
            Data.playerY = position.y;
            Data.playerZ = position.z;
            Data.playerYaw = player.transform.eulerAngles.y;
            Data.lastScene = SceneManager.GetActiveScene().name;
            Data.hasPlayerPosition = true;
        }

        public void AdvanceMinutes(int minutes)
        {
            AdvanceMinutesInternal(minutes, true);
        }

        private void AdvanceMinutesInternal(int minutes, bool drainEnergy)
        {
            if (Data == null || minutes <= 0) return;
            int total = Data.minuteOfDay + minutes;
            while (total >= 1440)
            {
                total -= 1440;
                Data.day++;
            }
            Data.minuteOfDay = total;

            float duration = minutes / 60f;
            Data.hunger = Mathf.Clamp(Data.hunger + duration * 4.2f, 0f, 100f);
            Data.thirst = Mathf.Clamp(Data.thirst + duration * 5.2f, 0f, 100f);
            Data.hygiene = Mathf.Clamp(Data.hygiene - duration * 1.4f, 0f, 100f);
            if (drainEnergy)
                Data.energy = Mathf.Clamp(Data.energy - duration * 3.0f, 0f, 100f);
            if (Data.hasPet)
            {
                Data.petHunger = Mathf.Clamp(Data.petHunger + duration * 2.4f, 0f, 100f);
                Data.petMood = Mathf.Clamp(Data.petMood - duration * 0.45f, 0f, 100f);
            }
            if (Data.hunger > 85f || Data.thirst > 90f || Data.energy < 12f)
                Data.mood = Mathf.Clamp(Data.mood - duration * 2.5f, 0f, 100f);
            if (Data.hunger >= 100f || Data.thirst >= 100f)
                Data.health = Mathf.Clamp(Data.health - duration * 0.6f, 1f, 100f);
        }

        public string Sleep(int hours)
        {
            hours = Mathf.Clamp(hours, 1, 12);
            float missed = Mathf.Max(0f, 8f - hours);
            float recovery = hours * 10.5f - missed * 5.5f;
            recovery += Mathf.Clamp(15f - Data.stress * 0.12f, -5f, 12f);
            recovery -= Data.sleepDebtHours * 0.8f;
            string petEvent = "Питомцы не повлияли на сон.";

            // Cat event probabilities are exact: 30% negative, 30% positive, 40% neutral.
            if (Data.hasPet && Data.petType == "Кот")
            {
                CatSleepOutcome outcome = PetSleepEventService.GetCatOutcome(UnityEngine.Random.Range(0, 100));
                if (outcome == CatSleepOutcome.Disturbed)
                {
                    recovery *= 0.70f;
                    petEvent = "Кот шумел ночью. Восстановление энергии уменьшено на 30%.";
                }
                else if (outcome == CatSleepOutcome.Calm)
                {
                    recovery *= 1.30f;
                    petEvent = "Кот спокойно спал рядом. Восстановление энергии увеличено на 30%.";
                }
                else petEvent = "Кот никак не повлиял на качество сна.";
            }
            else if (Data.hasPet && Data.petType == "Собака")
            {
                int roll = UnityEngine.Random.Range(0, 100);
                if (roll < 25) { recovery *= 0.80f; petEvent = "Собака беспокоилась ночью. Сон был менее спокойным."; }
                else if (roll < 50) { recovery *= 1.20f; petEvent = "Собака спокойно лежала рядом. Сон оказался приятнее."; }
                else petEvent = "Собака не повлияла на сон.";
            }
            else if (Data.hasPet && Data.petType == "Попугай")
            {
                int roll = UnityEngine.Random.Range(0, 100);
                if (roll < 25) { recovery *= 0.85f; petEvent = "Попугай рано проснулся и шумел. Сон немного ухудшился."; }
                else if (roll < 50) { recovery *= 1.15f; petEvent = "Попугай тихо посвистывал утром. Настроение после сна лучше."; }
                else petEvent = "Попугай не повлиял на сон.";
            }

            Data.energy = Mathf.Clamp(Data.energy + recovery, 0f, 100f);
            Data.sleepDebtHours = Mathf.Clamp(Data.sleepDebtHours + (hours < 8 ? (8 - hours) * 0.8f : -Mathf.Min(4f, (hours - 7) * 0.9f)), 0f, 48f);
            Data.stress = Mathf.Clamp(Data.stress - hours * 1.8f, 0f, 100f);
            Data.health = Mathf.Clamp(Data.health + hours * 0.35f, 0f, 100f);
            // Time passes and hunger/thirst/pet needs change during sleep, but sleep
            // must not immediately drain the energy that it has just restored.
            AdvanceMinutesInternal(hours * 60, false);
            Save();
            return petEvent;
        }

        public bool SpendMoney(int amount, string reason)
        {
            if (amount < 0 || Data.money < amount) return false;
            Data.money -= amount;
            Save();
            return true;
        }

        public void AddMoney(int amount, string reason)
        {
            if (amount <= 0) return;
            Data.money += amount;
            Data.totalEarned += amount;
            Save();
        }

        public void Eat(int hunger, int thirst, int mood = 0)
        {
            Data.hunger = Mathf.Clamp(Data.hunger - hunger, 0f, 100f);
            Data.thirst = Mathf.Clamp(Data.thirst - thirst, 0f, 100f);
            Data.mood = Mathf.Clamp(Data.mood + mood, 0f, 100f);
            Save();
        }

        public void Shower()
        {
            Data.hygiene = Mathf.Clamp(Data.hygiene + 65f, 0f, 100f);
            Data.stress = Mathf.Clamp(Data.stress - 4f, 0f, 100f);
            AdvanceMinutes(20);
            Save();
        }

        public void Save()
        {
            if (Data != null) GameSaveService.Save(Data);
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
            CapturePlayerPosition();
            Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && !isQuitting)
            {
                CapturePlayerPosition();
                Save();
            }
        }
    }

    public static class GameSession
    {
        public static GameData Data;
    }
}

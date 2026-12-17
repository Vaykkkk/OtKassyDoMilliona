using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class GameSaveData
{
    public int saveVersion = 3;

    [Header("Character")]
    public string playerName = "Игрок";
    public int age = 18;
    public string gender = "Мужчина";
    public string difficulty = "Сложная";

    [Header("Economy")]
    public int money = 0;
    public int totalEarned = 0;
    public int completedShifts = 0;
    public int cashierMistakes = 0;
    public int cashierRating = 100;

    [Header("Needs")]
    public float health = 100f;
    public float energy = 100f;
    public float hunger = 15f;
    public float thirst = 15f;
    public float stress = 0f;
    public float hygiene = 100f;
    public float mood = 100f;
    public float sleepDebt = 0f;

    [Header("Skills")]
    public int strength = 1;
    public int charisma = 1;
    public int communication = 1;
    public int cookingSkill = 1;
    public int cashierSkill = 1;
    public int filmingSkill = 1;
    public int editingSkill = 1;
    public int popularity = 0;

    [Header("Time")]
    public int day = 1;
    public int minuteOfDay = 8 * 60;
    public string currentScene = "Apartment";
    public bool hasPlayerPosition = false;
    public float playerPositionX = 0f;
    public float playerPositionY = 0.1f;
    public float playerPositionZ = 0f;
    public float playerYaw = 0f;

    [Header("TikTok")]
    public string channelName = "Мой первый канал";
    public int followers = 0;
    public long totalViews = 0;
    public int totalLikes = 0;
    public List<string> videoHistory = new List<string>();

    [Header("Pet")]
    public bool petOwned = false;
    public string petType = "";
    public string petName = "Питомец";
    public float petHunger = 30f;
    public float petMood = 80f;
    public bool catCarrier = false;
    public bool hamsterCage = false;
    public bool turtleHabitat = false;

    [Header("Delivery")]
    public bool deliveryPending = false;
    public bool deliveryReady = false;
    public int deliveryMinutesRemaining = 0;
    public int pendingFoodHunger = 0;
    public int pendingFoodThirst = 0;
    public string pendingFoodName = "";

    [Header("Courier Side Job")]
    public bool courierOrderActive = false;
    public bool courierPickedUp = false;
    public bool courierLate = false;
    public int courierMinutesLeft = 0;
    public int courierReward = 0;
    public int courierDestinationIndex = 0;
    public int courierJobsCompleted = 0;
    public int courierLateDeliveries = 0;
    public bool courierBikeRented = false;

    public string lastSaveUtc = "";
}

public static class GameSession
{
    public static GameSaveData Data { get; private set; }

    public static GameSaveData GetData()
    {
        if (Data == null)
            Data = GameSaveSystem.Load() ?? new GameSaveData();

        Normalize(Data);
        return Data;
    }

    public static void SetData(GameSaveData data)
    {
        Data = data ?? new GameSaveData();
        Normalize(Data);
        Save();
    }

    public static void Save()
    {
        if (Data == null)
            return;

        Normalize(Data);
        GameSaveSystem.Save(Data);
    }

    public static void Clear()
    {
        Data = null;
        GameSaveSystem.DeleteSave();
    }

    private static void Normalize(GameSaveData data)
    {
        if (data == null)
            return;

        data.saveVersion = 3;
        data.playerName = string.IsNullOrWhiteSpace(data.playerName) ? "Игрок" : data.playerName.Trim();
        data.age = Mathf.Clamp(data.age, 18, 65);
        data.money = Mathf.Max(0, data.money);
        data.health = Mathf.Clamp(data.health, 0f, 100f);
        data.energy = Mathf.Clamp(data.energy, 0f, 100f);
        data.hunger = Mathf.Clamp(data.hunger, 0f, 100f);
        data.thirst = Mathf.Clamp(data.thirst, 0f, 100f);
        data.stress = Mathf.Clamp(data.stress, 0f, 100f);
        data.hygiene = Mathf.Clamp(data.hygiene, 0f, 100f);
        data.mood = Mathf.Clamp(data.mood, 0f, 100f);
        data.sleepDebt = Mathf.Clamp(data.sleepDebt, 0f, 48f);
        data.petHunger = Mathf.Clamp(data.petHunger, 0f, 100f);
        data.petMood = Mathf.Clamp(data.petMood, 0f, 100f);
        data.minuteOfDay = Mathf.Clamp(data.minuteOfDay, 0, 1439);
        data.cashierRating = Mathf.Clamp(data.cashierRating, 0, 100);
        data.courierMinutesLeft = Mathf.Max(0, data.courierMinutesLeft);
        data.courierReward = Mathf.Max(0, data.courierReward);
        data.courierDestinationIndex = Mathf.Clamp(data.courierDestinationIndex, 0, 2);
        data.courierJobsCompleted = Mathf.Max(0, data.courierJobsCompleted);
        data.courierLateDeliveries = Mathf.Max(0, data.courierLateDeliveries);
        if (!data.courierOrderActive) data.courierBikeRented = false;
        data.videoHistory = data.videoHistory ?? new List<string>();
    }
}

public static class GameSaveSystem
{
    public static string SavePath
    {
        get { return Path.Combine(Application.persistentDataPath, "savegame.json"); }
    }

    public static bool HasSave
    {
        get { return File.Exists(SavePath); }
    }

    public static void Save(GameSaveData data)
    {
        if (data == null)
        {
            Debug.LogError("[OtKassy] Нельзя сохранить пустые данные.");
            return;
        }

        try
        {
            data.lastSaveUtc = DateTime.UtcNow.ToString("o");
            string json = JsonUtility.ToJson(data, true);
            string tempPath = SavePath + ".tmp";
            string backupPath = SavePath + ".bak";

            Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
            File.WriteAllText(tempPath, json);

            if (File.Exists(SavePath))
            {
                File.Copy(SavePath, backupPath, true);
                File.Delete(SavePath);
            }

            File.Move(tempPath, SavePath);
            Debug.Log("[OtKassy] Игра сохранена: " + SavePath);
        }
        catch (Exception exception)
        {
            Debug.LogError("[OtKassy] Ошибка сохранения: " + exception.Message);
        }
    }

    public static GameSaveData Load()
    {
        if (!File.Exists(SavePath))
            return null;

        try
        {
            string json = File.ReadAllText(SavePath);
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
            if (data == null)
                throw new InvalidDataException("Файл сохранения пуст или повреждён.");

            data.videoHistory = data.videoHistory ?? new List<string>();
            return data;
        }
        catch (Exception exception)
        {
            Debug.LogError("[OtKassy] Не удалось загрузить сохранение: " + exception.Message);
            return null;
        }
    }

    public static void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(SavePath + ".tmp")) File.Delete(SavePath + ".tmp");
        }
        catch (Exception exception)
        {
            Debug.LogError("[OtKassy] Не удалось удалить сохранение: " + exception.Message);
        }
    }
}

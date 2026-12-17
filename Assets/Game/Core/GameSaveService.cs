using System;
using System.IO;
using UnityEngine;

namespace OtKassy.Game
{
    public static class GameSaveService
    {
        private const string SaveFileName = "otk_game_v1.json";
        private const string LegacyFileName = "savegame.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        public static bool HasSave => File.Exists(SavePath) || File.Exists(Path.Combine(Application.persistentDataPath, LegacyFileName));

        public static bool Save(GameData data)
        {
            if (data == null) return false;
            try
            {
                data.Normalize();
                data.lastSavedUtc = DateTime.UtcNow.ToString("o");
                string directory = Application.persistentDataPath;
                Directory.CreateDirectory(directory);
                string temp = SavePath + ".tmp";
                string backup = SavePath + ".bak";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));

                if (File.Exists(SavePath))
                    File.Copy(SavePath, backup, true);

                try
                {
                    if (File.Exists(SavePath)) File.Delete(SavePath);
                    File.Move(temp, SavePath);
                    return true;
                }
                catch
                {
                    if (!File.Exists(SavePath) && File.Exists(backup))
                        File.Copy(backup, SavePath, true);
                    throw;
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("[От кассы до миллиона] Не удалось сохранить игру: " + exception.Message);
                return false;
            }
        }

        public static GameData Load()
        {
            if (File.Exists(SavePath))
            {
                GameData current = TryRead<GameData>(SavePath);
                if (current != null)
                {
                    current.Normalize();
                    return current;
                }

                string backup = SavePath + ".bak";
                if (File.Exists(backup))
                {
                    GameData restored = TryRead<GameData>(backup);
                    if (restored != null)
                    {
                        restored.Normalize();
                        Debug.LogWarning("[От кассы до миллиона] Основное сохранение повреждено. Загружена резервная копия.");
                        return restored;
                    }
                }
            }

            // Best-effort import of the previous prototype's savegame.json.
            string legacyPath = Path.Combine(Application.persistentDataPath, LegacyFileName);
            LegacySaveData legacy = TryRead<LegacySaveData>(legacyPath);
            if (legacy == null) return null;

            GameData migrated = new GameData();
            migrated.playerName = legacy.playerName;
            migrated.gender = legacy.gender;
            migrated.age = legacy.age > 0 ? legacy.age : 21;
            migrated.money = Mathf.Max(0, legacy.money);
            migrated.totalEarned = Mathf.Max(0, legacy.totalEarned);
            migrated.completedShifts = Mathf.Max(0, legacy.completedShifts);
            migrated.cashierMistakes = Mathf.Max(0, legacy.cashierMistakes);
            migrated.cashierRating = legacy.cashierRating > 0 ? legacy.cashierRating : 100;
            migrated.health = legacy.health > 0 ? legacy.health : 100f;
            migrated.energy = legacy.energy > 0 ? legacy.energy : 82f;
            migrated.hunger = Mathf.Clamp(legacy.hunger, 0f, 100f);
            migrated.thirst = Mathf.Clamp(legacy.thirst, 0f, 100f);
            migrated.stress = Mathf.Clamp(legacy.stress, 0f, 100f);
            migrated.hygiene = legacy.hygiene > 0 ? legacy.hygiene : 82f;
            migrated.mood = legacy.mood > 0 ? legacy.mood : 75f;
            migrated.sleepDebtHours = Mathf.Max(0f, legacy.sleepDebt);
            migrated.day = legacy.day > 0 ? legacy.day : 1;
            migrated.minuteOfDay = Mathf.Clamp(legacy.minuteOfDay, 0, 1439);
            migrated.lastScene = "Apartment";
            migrated.followers = Mathf.Max(0, legacy.followers);
            migrated.totalViews = Math.Max(0L, legacy.totalViews);
            migrated.totalLikes = Mathf.Max(0, legacy.totalLikes);
            migrated.hasPet = legacy.petOwned;
            migrated.petType = legacy.petType ?? "";
            migrated.petName = string.IsNullOrWhiteSpace(legacy.petName) ? "Питомец" : legacy.petName;
            migrated.Normalize();
            Save(migrated);
            Debug.Log("[От кассы до миллиона] Импортировано сохранение предыдущей версии.");
            return migrated;
        }

        private static T TryRead<T>(string path) where T : class
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[От кассы до миллиона] Не удалось прочитать файл " + Path.GetFileName(path) + ": " + exception.Message);
                return null;
            }
        }

        public static void DeleteCurrentSave()
        {
            TryDelete(SavePath);
            TryDelete(SavePath + ".tmp");
            TryDelete(SavePath + ".bak");
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception exception) { Debug.LogWarning("Не удалось удалить " + path + ": " + exception.Message); }
        }
    }
}

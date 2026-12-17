#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OtKassy.Game.Editor
{
    public static class ProjectRebuildValidator
    {
        private static readonly string[] RequiredScenes =
        {
            "MainMenu", "Apartment", "MoscowDistrict", "FastFoodInterior", "GroceryInterior", "PetShopInterior"
        };

        [MenuItem("Tools/От кассы до миллиона/Проверить новую основу v0.4.2", priority = 20)]
        public static void ValidateProject()
        {
            List<string> errors = new List<string>();
            List<string> warnings = new List<string>();
            string folder = "Assets/Game/Scenes/";

            for (int i = 0; i < RequiredScenes.Length; i++)
            {
                string sceneName = RequiredScenes[i];
                string path = folder + sceneName + ".unity";
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
                {
                    errors.Add("Отсутствует сцена: " + path);
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                GameObject[] roots = scene.GetRootGameObjects();
                bool hasRuntime = false;
                bool hasHud = false;
                bool hasPlayer = false;
                bool hasMenu = false;
                List<ShopIdentity> shops = new List<ShopIdentity>();
                List<FacadeSign> signs = new List<FacadeSign>();
                List<InteractionTarget> interactions = new List<InteractionTarget>();
                List<SceneSpawnPoint> spawnPoints = new List<SceneSpawnPoint>();

                for (int r = 0; r < roots.Length; r++)
                {
                    GameObject root = roots[r];
                    if (root.GetComponent<GameRuntime>() != null) hasRuntime = true;
                    if (root.GetComponent<GameHud>() != null || root.GetComponentInChildren<GameHud>(true) != null) hasHud = true;
                    if (root.GetComponent<MainMenuController>() != null) hasMenu = true;
                    if (root.GetComponent<PlayerController>() != null || root.GetComponentInChildren<PlayerController>(true) != null) hasPlayer = true;
                    shops.AddRange(root.GetComponentsInChildren<ShopIdentity>(true));
                    signs.AddRange(root.GetComponentsInChildren<FacadeSign>(true));
                    interactions.AddRange(root.GetComponentsInChildren<InteractionTarget>(true));
                    spawnPoints.AddRange(root.GetComponentsInChildren<SceneSpawnPoint>(true));
                }

                if (!hasRuntime) errors.Add(sceneName + ": отсутствует GameRuntime.");
                if (sceneName == "MainMenu")
                {
                    if (!hasMenu) errors.Add(sceneName + ": отсутствует MainMenuController.");
                }
                else
                {
                    if (!hasHud) errors.Add(sceneName + ": отсутствует GameHud.");
                    if (!hasPlayer) errors.Add(sceneName + ": отсутствует PlayerController.");
                }

                for (int j = 0; j < interactions.Count; j++)
                {
                    if (interactions[j].GetComponent<Collider>() == null && interactions[j].GetComponentInChildren<Collider>() == null)
                        errors.Add(sceneName + ": интерактивный объект без Collider: " + interactions[j].name);
                }

                for (int j = 0; j < shops.Count; j++)
                {
                    ShopIdentity shop = shops[j];
                    bool foundSign = false;
                    for (int k = 0; k < signs.Count; k++)
                    {
                        if (signs[k].ShopId == shop.ShopId && signs[k].transform.IsChildOf(shop.transform))
                        {
                            TextMesh signText = signs[k].GetComponentInChildren<TextMesh>(true);
                            ShopRecord signRecord = ShopRegistry.Get(shop.ShopId);
                            if (signText == null || signRecord == null || signText.text != signRecord.displayName)
                                errors.Add(sceneName + ": текст вывески не совпадает с каталогом: " + shop.ShopId);
                            foundSign = true;
                            break;
                        }
                    }
                    if (!foundSign) errors.Add(sceneName + ": у магазина " + shop.name + " нет закреплённой вывески с тем же ID.");
                    ShopRecord record = ShopRegistry.Get(shop.ShopId);
                    if (record == null) errors.Add(sceneName + ": неизвестный ID магазина " + shop.ShopId);
                    else if (record.displayName != shop.DisplayName || record.interiorScene != shop.InteriorScene)
                        errors.Add(sceneName + ": данные магазина расходятся с ShopRegistry: " + shop.ShopId);
                }

                if (sceneName == "MoscowDistrict" && shops.Count != 3)
                    warnings.Add("MoscowDistrict: ожидалось 3 магазина, найдено " + shops.Count + ".");
                if (sceneName != "MainMenu" && interactions.Count == 0)
                    warnings.Add(sceneName + ": не найдено интерактивных объектов.");

                string[] expectedSpawns = GetExpectedSpawns(sceneName);
                for (int e = 0; e < expectedSpawns.Length; e++)
                {
                    bool found = false;
                    for (int p = 0; p < spawnPoints.Count; p++)
                    {
                        if (spawnPoints[p].SpawnId == expectedSpawns[e]) { found = true; break; }
                    }
                    if (!found) errors.Add(sceneName + ": отсутствует точка появления " + expectedSpawns[e] + ".");
                }

                EditorSceneManager.CloseScene(scene, true);
            }

            string[] requiredPaths =
            {
                "Assets/Game/Scenes/MainMenu.unity",
                "Assets/Game/Scenes/Apartment.unity",
                "Assets/Game/Scenes/MoscowDistrict.unity",
                "Assets/Game/Scenes/FastFoodInterior.unity",
                "Assets/Game/Scenes/GroceryInterior.unity",
                "Assets/Game/Scenes/PetShopInterior.unity"
            };
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            for (int r = 0; r < requiredPaths.Length; r++)
            {
                bool enabled = false;
                for (int b = 0; b < buildScenes.Length; b++)
                {
                    if (buildScenes[b].path == requiredPaths[r] && buildScenes[b].enabled) { enabled = true; break; }
                }
                if (!enabled) errors.Add("Сцена отсутствует или выключена в Build Settings: " + requiredPaths[r]);
            }

            string report = "Проверка новой основы v0.4.2\n\n";
            report += "Ошибок: " + errors.Count + "\nПредупреждений: " + warnings.Count + "\n\n";
            for (int i = 0; i < errors.Count; i++) report += "ОШИБКА: " + errors[i] + "\n";
            for (int i = 0; i < warnings.Count; i++) report += "ВНИМАНИЕ: " + warnings[i] + "\n";
            Debug.Log(report);
            EditorUtility.DisplayDialog("Проверка v0.4.2", "Ошибок структуры: " + errors.Count + "\nПредупреждений: " + warnings.Count + "\nПодробный отчёт находится в Console.", "Понятно");
        }

        private static string[] GetExpectedSpawns(string sceneName)
        {
            switch (sceneName)
            {
                case "Apartment": return new[] { "Spawn_ApartmentStart", "Spawn_FromStreet" };
                case "MoscowDistrict": return new[]
                {
                    "Spawn_FromHomeEntrance", "Spawn_OutsideFastFood", "Spawn_OutsideGrocery", "Spawn_OutsidePetShop"
                };
                case "FastFoodInterior":
                case "GroceryInterior":
                case "PetShopInterior": return new[] { "Spawn_FromStreet" };
                default: return new string[0];
            }
        }
    }
}
#endif

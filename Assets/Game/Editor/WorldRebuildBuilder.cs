#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OtKassy.Game.Editor
{
    public static class WorldRebuildBuilder
    {
        private const string Root = "Assets/Game";
        private const string SceneFolder = Root + "/Scenes";
        private const string MaterialFolder = Root + "/Data/Materials";

        private static Material asphalt;
        private static Material sidewalk;
        private static Material concrete;
        private static Material plaster;
        private static Material brick;
        private static Material glass;
        private static Material darkMetal;
        private static Material wood;
        private static Material warmWood;
        private static Material amber;
        private static Material white;
        private static Material plant;
        private static Material red;
        private static Material green;
        private static Material blue;
        private static Material fabric;
        private static Material tile;
        private static Material steel;

        [MenuItem("Tools/От кассы до миллиона/ПЕРЕСОБРАТЬ НОВУЮ ОСНОВУ v0.4.2", priority = 1)]
        public static void BuildAll()
        {
            if (!EditorUtility.DisplayDialog(
                "Новая основа v0.4.2",
                "Будут созданы новые сцены в Assets/Game/Scenes. Перед повторной сборкой существующие сцены v0.4 копируются в Assets/Game/Backups. Новые сцены будут первыми в Build Settings; другие непересекающиеся сцены сохранятся. Старые Assets/_Project не удаляются.",
                "Создать новую основу", "Отмена")) return;

            EnsureFolders();
            BackupExistingGeneratedScenes();
            CreateMaterials();
            BuildMainMenu();
            BuildApartment();
            BuildDistrict();
            BuildInterior("FastFoodInterior", ShopRegistry.FastFood.displayName, InteriorType.FastFood, "Spawn_OutsideFastFood");
            BuildInterior("GroceryInterior", ShopRegistry.Grocery.displayName, InteriorType.Grocery, "Spawn_OutsideGrocery");
            BuildInterior("PetShopInterior", ShopRegistry.PetStore.displayName, InteriorType.PetShop, "Spawn_OutsidePetShop");
            SetBuildScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(SceneFolder + "/MainMenu.unity", OpenSceneMode.Single);
            EditorUtility.DisplayDialog("Готово", "Новая основа v0.4.2 создана. Запусти MainMenu через Play. Старые Assets/_Project и копии ранее созданных сцен сохранены.", "Понятно");
        }

        private enum InteriorType { FastFood, Grocery, PetShop }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "Game");
            CreateFolderIfMissing(Root, "Scenes");
            CreateFolderIfMissing(Root, "Data");
            CreateFolderIfMissing(Root + "/Data", "Materials");
            CreateFolderIfMissing(Root, "Backups");
            CreateFolderIfMissing(Root + "/Backups", "GeneratedScenes");
        }

        private static void CreateFolderIfMissing(string parent, string folder)
        {
            string path = parent + "/" + folder;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, folder);
        }


        private static void BackupExistingGeneratedScenes()
        {
            string[] names = { "MainMenu", "Apartment", "MoscowDistrict", "FastFoodInterior", "GroceryInterior", "PetShopInterior" };
            string snapshotName = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string snapshotFolder = Root + "/Backups/GeneratedScenes/" + snapshotName;
            CreateFolderIfMissing(Root + "/Backups/GeneratedScenes", snapshotName);
            int copied = 0;
            for (int i = 0; i < names.Length; i++)
            {
                string source = SceneFolder + "/" + names[i] + ".unity";
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(source)) continue;
                string destination = snapshotFolder + "/" + names[i] + ".unity";
                if (AssetDatabase.CopyAsset(source, destination)) copied++;
            }
            if (copied > 0)
                Debug.Log("[От кассы до миллиона] Перед пересборкой сохранено копий сцен: " + copied + ". Папка: " + snapshotFolder);
        }

        private static void CreateMaterials()
        {
            asphalt = Mat("M_Asphalt", new Color(0.13f, 0.16f, 0.18f));
            sidewalk = Mat("M_Sidewalk", new Color(0.48f, 0.50f, 0.49f));
            concrete = Mat("M_Concrete", new Color(0.53f, 0.55f, 0.54f));
            plaster = Mat("M_WarmPlaster", new Color(0.72f, 0.68f, 0.59f));
            brick = Mat("M_RedBrick", new Color(0.44f, 0.25f, 0.20f));
            glass = Mat("M_GlassTint", new Color(0.25f, 0.42f, 0.48f));
            darkMetal = Mat("M_DarkMetal", new Color(0.08f, 0.12f, 0.14f));
            wood = Mat("M_Wood", new Color(0.31f, 0.21f, 0.14f));
            warmWood = Mat("M_WarmWood", new Color(0.49f, 0.32f, 0.19f));
            amber = Mat("M_Amber", new Color(0.95f, 0.62f, 0.24f), 0.18f);
            white = Mat("M_WarmWhite", new Color(0.90f, 0.88f, 0.80f));
            plant = Mat("M_Plant", new Color(0.20f, 0.34f, 0.22f));
            red = Mat("M_RedAccent", new Color(0.58f, 0.19f, 0.14f));
            green = Mat("M_GreenAccent", new Color(0.20f, 0.34f, 0.27f));
            blue = Mat("M_BlueAccent", new Color(0.17f, 0.30f, 0.39f));
            fabric = Mat("M_Fabric", new Color(0.38f, 0.34f, 0.32f));
            tile = Mat("M_Tile", new Color(0.62f, 0.61f, 0.57f));
            steel = Mat("M_Steel", new Color(0.43f, 0.48f, 0.51f), 0.72f);
        }

        private static Material Mat(string name, Color color, float metallic = 0f)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null)
                    throw new System.InvalidOperationException("Не найден шейдер URP/Lit или Standard для материала " + name + ". Проверь, что проект использует URP.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildMainMenu()
        {
            NewScene();
            GameObject runtime = new GameObject("GameRuntime_Persistent");
            runtime.AddComponent<GameRuntime>();
            GameObject menu = new GameObject("MainMenuController");
            menu.AddComponent<MainMenuController>();
            SaveScene("MainMenu");
        }

        private static void BuildApartment()
        {
            NewScene();
            SetupEnvironment(new Color(0.19f, 0.23f, 0.27f), new Color(0.16f, 0.21f, 0.25f), false);
            CreateBox("Apartment_Floor", new Vector3(0f, -0.18f, 0f), new Vector3(12f, 0.36f, 10f), warmWood);
            CreateBox("BackWall", new Vector3(0f, 1.55f, 5f), new Vector3(12f, 3.1f, 0.22f), plaster);
            CreateBox("LeftWall", new Vector3(-6f, 1.55f, 0f), new Vector3(0.22f, 3.1f, 10f), plaster);
            CreateBox("RightWall", new Vector3(6f, 1.55f, 0f), new Vector3(0.22f, 3.1f, 10f), plaster);
            // Front wall has a real opening for the entrance door instead of a door pasted onto a solid wall.
            CreateBox("FrontWall_Left", new Vector3(-3.9f, 1.55f, -5f), new Vector3(4.2f, 3.1f, 0.22f), plaster);
            CreateBox("FrontWall_Right", new Vector3(3.9f, 1.55f, -5f), new Vector3(4.2f, 3.1f, 0.22f), plaster);
            CreateBox("FrontWall_Lintel", new Vector3(0f, 2.85f, -5f), new Vector3(3.6f, 0.5f, 0.22f), plaster);
            CreateBox("Ceiling", new Vector3(0f, 3.2f, 0f), new Vector3(12f, 0.2f, 10f), white, false);
            BuildWindow("LivingWindow", new Vector3(3.0f, 1.9f, 4.86f), 2.4f, 1.55f, true);

            // Bedroom zone.
            CreateBox("Bed_Base", new Vector3(-3.6f, 0.35f, 2.3f), new Vector3(2.4f, 0.55f, 3.0f), wood);
            CreateBox("Bed_Mattress", new Vector3(-3.6f, 0.72f, 2.3f), new Vector3(2.3f, 0.24f, 2.85f), fabric);
            CreateBox("Bed_Pillow", new Vector3(-3.6f, 0.89f, 3.35f), new Vector3(1.0f, 0.15f, 0.52f), white);
            CreateInteractable("Bed_Interaction", new Vector3(-3.6f, 1.05f, 2.3f), new Vector3(2.1f, 1.5f, 2.6f), InteractionKind.Bed, "Лечь спать");
            CreateBox("Wardrobe", new Vector3(-5.0f, 1.35f, 0.0f), new Vector3(1.5f, 2.7f, 0.75f), wood);
            CreateBox("WardrobeDoor", new Vector3(-4.2f, 1.35f, -0.39f), new Vector3(0.03f, 2.4f, 0.04f), steel);

            // Living room and phone.
            CreateBox("Sofa_Base", new Vector3(0.2f, 0.42f, 1.0f), new Vector3(2.8f, 0.75f, 1.1f), blue);
            CreateBox("Sofa_Back", new Vector3(0.2f, 0.95f, 1.48f), new Vector3(2.8f, 1.0f, 0.22f), blue);
            CreateBox("CoffeeTable", new Vector3(0.3f, 0.42f, -0.3f), new Vector3(1.6f, 0.12f, 0.85f), warmWood);
            CreateBox("TV_Stand", new Vector3(3.8f, 0.45f, 2.8f), new Vector3(2.5f, 0.9f, 0.5f), wood);
            CreateBox("TV_Screen", new Vector3(3.8f, 1.55f, 3.0f), new Vector3(2.2f, 1.25f, 0.12f), darkMetal);
            CreateBox("Desk", new Vector3(3.8f, 0.8f, -0.2f), new Vector3(2.2f, 0.14f, 0.9f), warmWood);
            CreateBox("Laptop", new Vector3(3.8f, 1.0f, -0.2f), new Vector3(0.75f, 0.05f, 0.55f), darkMetal);
            CreateBox("Phone_Visual", new Vector3(3.1f, 0.91f, -0.15f), new Vector3(0.22f, 0.04f, 0.38f), darkMetal, false);
            CreateInteractable("Phone_Interaction", new Vector3(3.1f, 1.5f, -0.15f), new Vector3(0.6f, 0.55f, 0.6f), InteractionKind.Phone, "Открыть телефон");
            CreateBox("ChairSeat", new Vector3(3.8f, 0.48f, -1.2f), new Vector3(0.8f, 0.15f, 0.8f), fabric);
            CreateBox("ChairBack", new Vector3(3.8f, 1.0f, -1.55f), new Vector3(0.8f, 1.0f, 0.12f), fabric);

            // Kitchen zone.
            CreateBox("KitchenLower", new Vector3(-1.0f, 0.48f, -3.8f), new Vector3(3.8f, 0.9f, 0.9f), wood);
            CreateBox("KitchenCounter", new Vector3(-1.0f, 0.97f, -3.8f), new Vector3(3.9f, 0.12f, 1.0f), white);
            CreateBox("KitchenUpper", new Vector3(-1.0f, 2.2f, -4.35f), new Vector3(3.8f, 1.0f, 0.55f), plaster);
            CreateBox("Fridge", new Vector3(2.2f, 1.18f, -4.15f), new Vector3(0.95f, 2.35f, 0.9f), white);
            CreateBox("FridgeHandle", new Vector3(1.75f, 1.25f, -3.67f), new Vector3(0.05f, 0.7f, 0.06f), steel);
            CreateInteractable("Fridge_Interaction", new Vector3(2.2f, 1.2f, -3.5f), new Vector3(1.1f, 2.2f, 0.9f), InteractionKind.Fridge, "Открыть холодильник");

            // Bathroom zone separated by a low wall; shower has a visible enclosure.
            CreateBox("BathroomDivider", new Vector3(-3.65f, 1.3f, -2.5f), new Vector3(0.16f, 2.6f, 3.8f), plaster);
            CreateBox("ShowerBase", new Vector3(-4.7f, 0.12f, -3.8f), new Vector3(1.9f, 0.22f, 1.8f), tile);
            CreateBox("ShowerGlass_Left", new Vector3(-5.6f, 1.25f, -3.8f), new Vector3(0.06f, 2.3f, 1.8f), glass, false);
            CreateBox("ShowerGlass_Back", new Vector3(-4.7f, 1.25f, -4.68f), new Vector3(1.8f, 2.3f, 0.06f), glass, false);
            CreateInteractable("Shower_Interaction", new Vector3(-4.7f, 1.1f, -3.8f), new Vector3(1.6f, 2.1f, 1.4f), InteractionKind.Shower, "Принять душ");
            CreateBox("Toilet_Base", new Vector3(-4.5f, 0.25f, -1.6f), new Vector3(0.65f, 0.5f, 0.9f), white);
            CreateBox("Toilet_Tank", new Vector3(-4.5f, 0.78f, -1.98f), new Vector3(0.62f, 0.8f, 0.2f), white);
            CreateBox("BathroomSink", new Vector3(-5.3f, 0.82f, -1.2f), new Vector3(0.85f, 0.18f, 0.52f), white);

            BuildDoor("ApartmentExitDoor", new Vector3(0f, 1.1f, -4.88f), new Vector3(1.55f, 2.2f, 0.12f), wood, InteractionKind.ApartmentExit, "Выйти на улицу", "MoscowDistrict", "Spawn_FromHomeEntrance");
            CreateSpawn("Spawn_ApartmentStart", new Vector3(0f, 0.15f, 0f), Quaternion.Euler(0f, 180f, 0f));
            CreateSpawn("Spawn_FromStreet", new Vector3(0f, 0.15f, -2.2f), Quaternion.identity);
            CreateRuntimeAndHud();
            CreatePlayer(new Vector3(0f, 0.15f, -1.5f), Quaternion.identity);
            CreateDirectionalLight(new Color(1f, 0.83f, 0.64f), 0.9f, Quaternion.Euler(42f, -25f, 0f));
            CreatePointLight("WarmCeilingLight", new Vector3(0f, 2.85f, 0f), new Color(1f, 0.78f, 0.53f), 2.5f, 10f);
            SaveScene("Apartment");
        }

        private static void BuildDistrict()
        {
            NewScene();
            SetupEnvironment(new Color(0.30f, 0.35f, 0.40f), new Color(0.28f, 0.34f, 0.40f), true);
            RenderSettings.fogDensity = 0.0045f;

            CreateBox("District_Ground", new Vector3(0f, -0.25f, 0f), new Vector3(100f, 0.5f, 100f), concrete);
            CreateBox("Road_Main", new Vector3(0f, 0.015f, 0f), new Vector3(14f, 0.08f, 90f), asphalt);
            CreateBox("Sidewalk_Left", new Vector3(-9.5f, 0.08f, 0f), new Vector3(5f, 0.18f, 90f), sidewalk);
            CreateBox("Sidewalk_Right", new Vector3(9.5f, 0.08f, 0f), new Vector3(5f, 0.18f, 90f), sidewalk);
            CreateBox("Road_Edge_Left", new Vector3(-7.1f, 0.12f, 0f), new Vector3(0.2f, 0.24f, 90f), white);
            CreateBox("Road_Edge_Right", new Vector3(7.1f, 0.12f, 0f), new Vector3(0.2f, 0.24f, 90f), white);
            for (int z = -35; z <= 35; z += 10)
                CreateBox("LaneMark_" + z, new Vector3(0f, 0.07f, z), new Vector3(0.16f, 0.025f, 3.5f), white, false);
            BuildCrosswalk(new Vector3(0f, 0.08f, -10f));

            // Residential blocks frame the neighbourhood instead of being floating labels.
            BuildApartmentBlock("ResidentialBlock_West", new Vector3(-24f, 0f, 8f), 15f, 22f, plaster, 5);
            BuildApartmentBlock("ResidentialBlock_East", new Vector3(27f, 0f, -45f), 17f, 25f, concrete, 6);
            BuildApartmentBlock("ResidentialBlock_North", new Vector3(0f, 0f, 42f), 34f, 18f, brick, 4);

            // Three independent storefronts share one pedestrian frontage along the eastern sidewalk.
            // Their local front (-Z) is rotated toward the street (-X).
            CreateStorefront("FastFood_Building", ShopRegistry.FastFood, new Vector3(17f, 0f, 26f), red, InteractionKind.StreetFastFood, "Войти в фастфуд", "Spawn_FromStreet");
            CreateStorefront("Grocery_Building", ShopRegistry.Grocery, new Vector3(17f, 0f, 0f), green, InteractionKind.StreetGrocery, "Войти в продуктовый магазин", "Spawn_FromStreet");
            CreateStorefront("PetShop_Building", ShopRegistry.PetStore, new Vector3(17f, 0f, -26f), blue, InteractionKind.StreetPetShop, "Войти в зоомагазин", "Spawn_FromStreet");

            BuildStreetFurniture();
            CreateSpawn("Spawn_FromHomeEntrance", new Vector3(-24f, 0.15f, -8.8f), Quaternion.Euler(0f, 180f, 0f));
            CreateSpawn("Spawn_OutsideFastFood", new Vector3(10.5f, 0.15f, 26f), Quaternion.Euler(0f, -90f, 0f));
            CreateSpawn("Spawn_OutsideGrocery", new Vector3(10.5f, 0.15f, 0f), Quaternion.Euler(0f, -90f, 0f));
            CreateSpawn("Spawn_OutsidePetShop", new Vector3(10.5f, 0.15f, -26f), Quaternion.Euler(0f, -90f, 0f));
            CreateSpawn("Spawn_FromStreet", new Vector3(0f, 0.15f, -1.5f), Quaternion.identity);
            CreateRuntimeAndHud();
            CreatePlayer(new Vector3(0f, 0.15f, -1.5f), Quaternion.identity);
            CreateDirectionalLight(new Color(0.86f, 0.90f, 1f), 0.75f, Quaternion.Euler(35f, -35f, 0f));
            CreatePointLight("StreetLamp_01", new Vector3(4.5f, 5.3f, -4f), new Color(1f, 0.72f, 0.42f), 1.8f, 12f);
            CreatePointLight("StreetLamp_02", new Vector3(-8f, 5.3f, 23f), new Color(1f, 0.72f, 0.42f), 1.8f, 12f);
            SaveScene("MoscowDistrict");
        }

        private static void BuildInterior(string sceneName, string shopName, InteriorType type, string districtExitSpawn)
        {
            NewScene();
            SetupEnvironment(new Color(0.28f, 0.30f, 0.30f), new Color(0.25f, 0.27f, 0.27f), false);
            CreateBox("Shop_Floor", new Vector3(0f, -0.18f, 0f), new Vector3(16f, 0.36f, 15f), tile);
            CreateBox("Shop_BackWall", new Vector3(0f, 2.3f, 7.5f), new Vector3(16f, 4.6f, 0.2f), plaster);
            CreateBox("Shop_LeftWall", new Vector3(-8f, 2.3f, 0f), new Vector3(0.2f, 4.6f, 15f), plaster);
            CreateBox("Shop_RightWall", new Vector3(8f, 2.3f, 0f), new Vector3(0.2f, 4.6f, 15f), plaster);
            CreateBox("Shop_FrontLeft", new Vector3(-5.5f, 2.3f, -7.5f), new Vector3(5f, 4.6f, 0.2f), plaster);
            CreateBox("Shop_FrontRight", new Vector3(5.5f, 2.3f, -7.5f), new Vector3(5f, 4.6f, 0.2f), plaster);
            CreateBox("Shop_FrontHeader", new Vector3(0f, 4.0f, -7.5f), new Vector3(6f, 1.2f, 0.2f), plaster);
            CreateBox("Shop_EntrySidelite_Left", new Vector3(-1.8f, 1.55f, -7.5f), new Vector3(1.2f, 2.9f, 0.08f), glass, false);
            CreateBox("Shop_EntrySidelite_Right", new Vector3(1.8f, 1.55f, -7.5f), new Vector3(1.2f, 2.9f, 0.08f), glass, false);
            CreateBox("Shop_DoorFrame_Left", new Vector3(-0.88f, 1.1f, -7.45f), new Vector3(0.14f, 2.25f, 0.18f), darkMetal);
            CreateBox("Shop_DoorFrame_Right", new Vector3(0.88f, 1.1f, -7.45f), new Vector3(0.14f, 2.25f, 0.18f), darkMetal);
            CreateDoor("ShopExit", new Vector3(0f, 1.1f, -7.35f), new Vector3(1.6f, 2.2f, 0.12f), wood, InteractionKind.ShopExit, "Выйти на улицу", "MoscowDistrict", districtExitSpawn);

            CreateBox("Shop_Counter", new Vector3(0f, 0.58f, 3.1f), new Vector3(7.5f, 1.16f, 1.2f), wood);
            CreateBox("Shop_CounterTop", new Vector3(0f, 1.2f, 3.1f), new Vector3(7.7f, 0.14f, 1.3f), steel);
            BuildWallSign("ShopInteriorName", shopName, new Vector3(0f, 3.72f, 7.35f), 7.2f, 0.68f, amber);
            if (type == InteriorType.FastFood)
            {
                BuildWallSign("OrderMenuBoard", "МЕНЮ", new Vector3(-4.3f, 3.1f, 7.30f), 4.2f, 1.5f, darkMetal);
                CreateBox("CashRegisterBody", new Vector3(0f, 1.48f, 2.3f), new Vector3(0.9f, 0.38f, 0.65f), darkMetal);
                CreateBox("CashRegisterScreen", new Vector3(0f, 1.77f, 2.48f), new Vector3(0.72f, 0.38f, 0.08f), blue, false);
                CreateInteractable("CashRegister_Interaction", new Vector3(0f, 1.60f, 2.10f), new Vector3(1.2f, 0.9f, 1.0f), InteractionKind.CashRegister, "Начать или продолжить смену");
                CreateBox("CoffeeMachine", new Vector3(5.8f, 1.7f, 5.7f), new Vector3(1.3f, 3.0f, 1.2f), steel);
                CreateBox("KitchenPass", new Vector3(0f, 2.3f, 7.35f), new Vector3(4f, 1.2f, 0.12f), red);
                BuildDiningTable(new Vector3(-4.5f, 0f, -1.0f));
                BuildDiningTable(new Vector3(4.3f, 0f, -1.0f));
                BuildDiningTable(new Vector3(-4.5f, 0f, -4.1f));
            }
            else if (type == InteriorType.Grocery)
            {
                BuildShelf("Shelf_Left_01", new Vector3(-5.4f, 0f, 1f));
                BuildShelf("Shelf_Left_02", new Vector3(-2.7f, 0f, 1f));
                BuildShelf("Shelf_Right_01", new Vector3(2.7f, 0f, 1f));
                BuildShelf("Shelf_Right_02", new Vector3(5.4f, 0f, 1f));
                CreateInteractable("GroceryShelf_Interact", new Vector3(0f, 1.1f, 1.1f), new Vector3(1.3f, 1.7f, 1.3f), InteractionKind.GroceryShelf, "Выбрать продукты");
                BuildWallSign("GroceryInteriorTitle", "ПРОДУКТЫ И НАПИТКИ", new Vector3(0f, 3.72f, 7.35f), 7.2f, 0.68f, green);
            }
            else
            {
                BuildPetCage("CatDisplay", new Vector3(-5.0f, 0f, 1.0f));
                BuildPetCage("SmallAnimalDisplay", new Vector3(0f, 0f, 1.0f));
                BuildPetCage("BirdDisplay", new Vector3(5.0f, 0f, 1.0f));
                CreateInteractable("PetCounter", new Vector3(0f, 1.0f, 2.8f), new Vector3(2.0f, 1.8f, 1.5f), InteractionKind.PetCounter, "Поговорить с продавцом");
                BuildWallSign("PetInteriorTitle", "ЗАБОТА О ПИТОМЦАХ", new Vector3(0f, 3.72f, 7.35f), 7.2f, 0.68f, blue);
            }

            CreateSpawn("Spawn_FromStreet", new Vector3(0f, 0.15f, -4.3f), Quaternion.identity);
            CreateRuntimeAndHud();
            CreatePlayer(new Vector3(0f, 0.15f, -4.0f), Quaternion.identity);
            CreateDirectionalLight(new Color(1f, 0.88f, 0.70f), 0.8f, Quaternion.Euler(48f, -30f, 0f));
            CreatePointLight("ShopCeilingLight_01", new Vector3(-4f, 4.2f, 1f), new Color(1f, 0.86f, 0.69f), 1.8f, 10f);
            CreatePointLight("ShopCeilingLight_02", new Vector3(4f, 4.2f, 1f), new Color(1f, 0.86f, 0.69f), 1.8f, 10f);
            SaveScene(sceneName);
        }

        private static void CreateStorefront(string objectName, ShopRecord shop, Vector3 position, Material accentMaterial, InteractionKind kind, string prompt, string spawnId)
        {
            GameObject root = new GameObject(objectName);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 90f, 0f));
            root.AddComponent<ShopIdentity>().Configure(shop);
            const float width = 12f;
            const float height = 5.2f;
            const float depth = 9f;

            CreateBoxChild(root.transform, "Foundation", new Vector3(0f, 0.18f, 0f), new Vector3(width + 0.4f, 0.36f, depth + 0.4f), concrete);
            CreateBoxChild(root.transform, "LeftWall", new Vector3(-width * 0.5f, height * 0.5f, 0f), new Vector3(0.3f, height, depth), plaster);
            CreateBoxChild(root.transform, "RightWall", new Vector3(width * 0.5f, height * 0.5f, 0f), new Vector3(0.3f, height, depth), plaster);
            CreateBoxChild(root.transform, "BackWall", new Vector3(0f, height * 0.5f, depth * 0.5f), new Vector3(width, height, 0.3f), plaster);
            // Front elevation: framed windows, door opening, door leaf and lintel are physically separate pieces.
            CreateBoxChild(root.transform, "FrontLeftPier", new Vector3(-5.65f, height * 0.5f, -depth * 0.5f), new Vector3(0.7f, height, 0.3f), accentMaterial);
            CreateBoxChild(root.transform, "FrontRightPier", new Vector3(5.65f, height * 0.5f, -depth * 0.5f), new Vector3(0.7f, height, 0.3f), accentMaterial);
            CreateBoxChild(root.transform, "WindowDividerLeft", new Vector3(-2.3f, height * 0.5f, -depth * 0.5f), new Vector3(0.18f, height, 0.3f), darkMetal);
            CreateBoxChild(root.transform, "WindowDividerRight", new Vector3(2.3f, height * 0.5f, -depth * 0.5f), new Vector3(0.18f, height, 0.3f), darkMetal);
            CreateBoxChild(root.transform, "FrontHeader", new Vector3(0f, 4.35f, -depth * 0.5f), new Vector3(10.6f, 1.7f, 0.3f), accentMaterial);
            CreateBoxChild(root.transform, "DoorSidePierLeft", new Vector3(-1.25f, 1.85f, -depth * 0.5f), new Vector3(0.18f, 3.7f, 0.3f), darkMetal);
            CreateBoxChild(root.transform, "DoorSidePierRight", new Vector3(1.25f, 1.85f, -depth * 0.5f), new Vector3(0.18f, 3.7f, 0.3f), darkMetal);
            CreateBoxChild(root.transform, "WindowLeftGlass", new Vector3(-3.95f, 1.95f, -depth * 0.5f - 0.04f), new Vector3(2.8f, 2.7f, 0.08f), glass, false);
            CreateBoxChild(root.transform, "WindowRightGlass", new Vector3(3.95f, 1.95f, -depth * 0.5f - 0.04f), new Vector3(2.8f, 2.7f, 0.08f), glass, false);
            CreateBoxChild(root.transform, "DoorSideliteGlass_Left", new Vector3(-1.85f, 1.95f, -depth * 0.5f - 0.04f), new Vector3(1.0f, 2.7f, 0.08f), glass, false);
            CreateBoxChild(root.transform, "DoorSideliteGlass_Right", new Vector3(1.85f, 1.95f, -depth * 0.5f - 0.04f), new Vector3(1.0f, 2.7f, 0.08f), glass, false);
            CreateBoxChild(root.transform, "LeftWindowSill", new Vector3(-3.95f, 0.55f, -depth * 0.5f - 0.1f), new Vector3(2.9f, 0.12f, 0.2f), white);
            CreateBoxChild(root.transform, "RightWindowSill", new Vector3(3.95f, 0.55f, -depth * 0.5f - 0.1f), new Vector3(2.9f, 0.12f, 0.2f), white);

            BuildAttachedSign(root.transform, shop.displayName, shop.id, accentMaterial, new Vector3(0f, 4.15f, -depth * 0.5f - 0.24f), width: 7.8f, height: 0.78f);
            BuildDoorOnParent(root.transform, "EntranceDoor", new Vector3(0f, 1.12f, -depth * 0.5f - 0.12f), new Vector3(1.55f, 2.24f, 0.16f), wood, kind, prompt, shop.interiorScene, spawnId);
            CreateBoxChild(root.transform, "EntranceStep", new Vector3(0f, 0.08f, -depth * 0.5f - 0.65f), new Vector3(2.7f, 0.16f, 1.1f), concrete);
            CreateBoxChild(root.transform, "RoofTrim", new Vector3(0f, height + 0.15f, 0f), new Vector3(width + 0.5f, 0.3f, depth + 0.5f), darkMetal);
            CreatePointLightChild(root.transform, "SignLight", new Vector3(0f, 4.8f, -depth * 0.5f - 0.5f), new Color(1f, 0.72f, 0.38f), 1.4f, 8f);
            // Interior shelves visible through the glazing.
            for (int i = 0; i < 3; i++)
            {
                CreateBoxChild(root.transform, "InteriorShelf_" + i, new Vector3(-3.7f + i * 3.7f, 1.1f, 1.8f), new Vector3(1.7f, 1.5f, 0.45f), warmWood);
            }
        }

        private static void BuildAttachedSign(Transform parent, string title, string shopId, Material boardMaterial, Vector3 localPosition, float width, float height)
        {
            GameObject sign = new GameObject("FacadeSign_" + title.Replace(" ", "_"));
            sign.transform.SetParent(parent, false);
            sign.transform.localPosition = localPosition;
            sign.AddComponent<FacadeSign>().Configure(shopId);
            CreateBoxChild(sign.transform, "SignBoard", Vector3.zero, new Vector3(width, height, 0.18f), boardMaterial);
            CreateBoxChild(sign.transform, "MountRail", new Vector3(0f, 0f, 0.12f), new Vector3(width + 0.12f, 0.12f, 0.16f), darkMetal);
            CreateBoxChild(sign.transform, "BracketLeft", new Vector3(-width * 0.42f, -height * 0.65f, 0.18f), new Vector3(0.12f, 0.38f, 0.3f), steel);
            CreateBoxChild(sign.transform, "BracketRight", new Vector3(width * 0.42f, -height * 0.65f, 0.18f), new Vector3(0.12f, 0.38f, 0.3f), steel);
            CreateWorldTextChild(sign.transform, "SignText", title, new Vector3(0f, 0f, -0.105f), Quaternion.Euler(0f, 180f, 0f), 0.16f, white);
        }

        private static void BuildApartmentBlock(string objectName, Vector3 position, float width, float depth, Material wallMaterial, int floors)
        {
            GameObject block = new GameObject(objectName);
            block.transform.position = position;
            float height = floors * 2.8f;
            CreateBoxChild(block.transform, "MainVolume", new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), wallMaterial);
            CreateBoxChild(block.transform, "GroundLevelBand", new Vector3(0f, 0.75f, -depth * 0.5f - 0.08f), new Vector3(width, 1.5f, 0.18f), concrete);
            CreateBoxChild(block.transform, "RoofLine", new Vector3(0f, height + 0.15f, 0f), new Vector3(width + 0.4f, 0.3f, depth + 0.4f), darkMetal);
            int columns = Mathf.Max(3, Mathf.RoundToInt(width / 3.5f));
            for (int floor = 0; floor < floors; floor++)
            {
                for (int col = 0; col < columns; col++)
                {
                    float x = -width * 0.5f + (col + 0.5f) * width / columns;
                    float y = 1.35f + floor * 2.8f;
                    GameObject window = CreateBoxChild(block.transform, "Window_F" + floor + "_C" + col, new Vector3(x, y, -depth * 0.5f - 0.11f), new Vector3(1.55f, 1.45f, 0.08f), glass, false);
                    if (window != null && (floor + col) % 4 == 0)
                    {
                        GameObject glow = CreateBoxChild(block.transform, "WarmWindow_F" + floor + "_C" + col, new Vector3(x, y, -depth * 0.5f - 0.16f), new Vector3(1.3f, 1.2f, 0.02f), amber, false);
                    }
                }
            }
        }

        private static void BuildApartmentEntrance(Vector3 position)
        {
            GameObject root = new GameObject("ResidentialEntrance_BlockA");
            root.transform.position = position;
            const float width = 8.0f;
            const float height = 4.1f;
            const float depth = 4.2f;
            // Vestibule is attached to the residential block and has a real door opening.
            CreateBoxChild(root.transform, "Vestibule_Floor", new Vector3(0f, 0.12f, 0f), new Vector3(width, 0.24f, depth), concrete);
            CreateBoxChild(root.transform, "Vestibule_LeftWall", new Vector3(-width * 0.5f, height * 0.5f, 0f), new Vector3(0.25f, height, depth), plaster);
            CreateBoxChild(root.transform, "Vestibule_RightWall", new Vector3(width * 0.5f, height * 0.5f, 0f), new Vector3(0.25f, height, depth), plaster);
            CreateBoxChild(root.transform, "Vestibule_BackWall", new Vector3(0f, height * 0.5f, depth * 0.5f), new Vector3(width, height, 0.25f), brick);
            CreateBoxChild(root.transform, "FacadeLeft", new Vector3(-2.2f, height * 0.5f, -depth * 0.5f), new Vector3(3.6f, height, 0.25f), brick);
            CreateBoxChild(root.transform, "FacadeRight", new Vector3(2.2f, height * 0.5f, -depth * 0.5f), new Vector3(3.6f, height, 0.25f), brick);
            CreateBoxChild(root.transform, "FacadeHeader", new Vector3(0f, 3.55f, -depth * 0.5f), new Vector3(0.9f, 1.1f, 0.25f), brick);
            CreateBoxChild(root.transform, "DoorFrameLeft", new Vector3(-0.75f, 1.15f, -depth * 0.5f - 0.08f), new Vector3(0.16f, 2.3f, 0.18f), darkMetal);
            CreateBoxChild(root.transform, "DoorFrameRight", new Vector3(0.75f, 1.15f, -depth * 0.5f - 0.08f), new Vector3(0.16f, 2.3f, 0.18f), darkMetal);
            CreateBoxChild(root.transform, "Canopy", new Vector3(0f, 3.1f, -depth * 0.5f - 0.85f), new Vector3(4.5f, 0.18f, 1.8f), darkMetal);
            BuildDoorOnParent(root.transform, "EntranceDoor", new Vector3(0f, 1.12f, -depth * 0.5f - 0.12f), new Vector3(1.42f, 2.24f, 0.14f), wood, InteractionKind.StreetHome, "Войти в подъезд и вернуться домой", "Apartment", "Spawn_FromStreet");
            CreateBoxChild(root.transform, "EntranceStep", new Vector3(0f, 0.1f, -depth * 0.5f - 0.65f), new Vector3(2.8f, 0.2f, 1.1f), concrete);
            GameObject plaqueRoot = new GameObject("EntrancePlaqueRoot");
            plaqueRoot.transform.SetParent(root.transform, false);
            plaqueRoot.transform.localPosition = new Vector3(0f, 3.0f, -depth * 0.5f - 0.17f);
            CreateBoxChild(plaqueRoot.transform, "EntrancePlaque", Vector3.zero, new Vector3(1.8f, 0.42f, 0.08f), darkMetal, false);
            CreateWorldTextChild(plaqueRoot.transform, "EntrancePlaqueText", "ПОДЪЕЗД 1", new Vector3(0f, 0f, -0.055f), Quaternion.Euler(0f, 180f, 0f), 0.075f, white);
            CreatePointLightChild(root.transform, "EntranceLight", new Vector3(0f, 3.2f, -depth * 0.5f - 0.95f), new Color(1f, 0.76f, 0.48f), 1.4f, 7f);
        }

        private static void BuildStreetFurniture()
        {
            for (int i = 0; i < 5; i++)
            {
                float z = -28f + i * 14f;
                BuildLamp(new Vector3(-7.5f, 0f, z));
                if (i % 2 == 0) BuildLamp(new Vector3(7.5f, 0f, z + 4f));
            }
            BuildBench(new Vector3(-10.2f, 0f, -3f));
            BuildBench(new Vector3(-10.2f, 0f, 28f));
            BuildPlanter(new Vector3(-11f, 0f, 20f));
            BuildPlanter(new Vector3(-11f, 0f, -18f));
            BuildBusStop(new Vector3(-11f, 0f, -30f));
            BuildTree(new Vector3(-12f, 0f, 4f));
            BuildTree(new Vector3(-12f, 0f, 32f));
            BuildTree(new Vector3(-12f, 0f, -40f));
            BuildCar(new Vector3(-10.8f, 0f, 11f), Quaternion.Euler(0f, 90f, 0f));
            BuildApartmentEntrance(new Vector3(-24f, 0f, -4.8f));
            CreateBox("Path_To_ApartmentEntrance", new Vector3(-17f, 0.07f, -7.2f), new Vector3(14f, 0.14f, 2.4f), sidewalk, false);
        }

        private static void BuildCrosswalk(Vector3 position)
        {
            for (int i = -4; i <= 4; i++)
                CreateBox("CrosswalkStripe_" + i, position + new Vector3(i * 1.25f, 0f, 0f), new Vector3(0.75f, 0.025f, 3.2f), white, false);
        }

        private static void BuildLamp(Vector3 position)
        {
            CreateCylinder("StreetLamp_Pole", position + new Vector3(0f, 2.4f, 0f), new Vector3(0.10f, 2.4f, 0.10f), darkMetal, false);
            CreateBox("StreetLamp_Arm", position + new Vector3(0.45f, 4.7f, 0f), new Vector3(0.95f, 0.10f, 0.10f), darkMetal, false);
            CreateSphere("StreetLamp_Light", position + new Vector3(0.9f, 4.55f, 0f), new Vector3(0.35f, 0.18f, 0.35f), amber, false);
            CreatePointLight("StreetLamp_Glow", position + new Vector3(0.9f, 4.45f, 0f), new Color(1f, 0.73f, 0.42f), 1.0f, 9f);
        }

        private static void BuildBench(Vector3 position)
        {
            CreateBox("Bench_Seat", position + new Vector3(0f, 0.55f, 0f), new Vector3(2.2f, 0.15f, 0.55f), warmWood, false);
            CreateBox("Bench_Back", position + new Vector3(0f, 1.05f, 0.23f), new Vector3(2.2f, 0.9f, 0.13f), warmWood, false);
            for (int x = -1; x <= 1; x += 2)
                CreateBox("Bench_Leg", position + new Vector3(x * 0.8f, 0.28f, 0f), new Vector3(0.12f, 0.55f, 0.35f), darkMetal, false);
        }

        private static void BuildPlanter(Vector3 position)
        {
            CreateBox("Planter_Box", position + new Vector3(0f, 0.35f, 0f), new Vector3(1.6f, 0.7f, 1.1f), warmWood, false);
            CreateSphere("Planter_Shrub", position + new Vector3(0f, 1.15f, 0f), new Vector3(1.2f, 0.85f, 0.9f), plant, false);
        }

        private static void BuildBusStop(Vector3 position)
        {
            GameObject root = new GameObject("BusStop_Shelter"); root.transform.position = position;
            CreateBoxChild(root.transform, "Roof", new Vector3(0f, 2.8f, 0f), new Vector3(4.2f, 0.18f, 1.6f), darkMetal, false);
            CreateBoxChild(root.transform, "BackGlass", new Vector3(0f, 1.4f, 0.68f), new Vector3(4.0f, 2.6f, 0.08f), glass, false);
            CreateBoxChild(root.transform, "SideGlass", new Vector3(-1.98f, 1.4f, 0f), new Vector3(0.08f, 2.6f, 1.4f), glass, false);
            CreateBoxChild(root.transform, "Bench", new Vector3(0f, 0.6f, -0.35f), new Vector3(2.5f, 0.16f, 0.45f), warmWood, false);
            GameObject stopSignRoot = new GameObject("StopSignRoot");
            stopSignRoot.transform.SetParent(root.transform, false);
            stopSignRoot.transform.localPosition = new Vector3(2.4f, 2.2f, -0.55f);
            CreateBoxChild(stopSignRoot.transform, "StopSign", Vector3.zero, new Vector3(0.55f, 1.1f, 0.12f), blue, false);
            CreateWorldTextChild(stopSignRoot.transform, "StopText", "ОСТАНОВКА", new Vector3(0f, 0f, -0.07f), Quaternion.Euler(0f, 180f, 0f), 0.065f, white);
        }

        private static void BuildTree(Vector3 position)
        {
            CreateCylinder("Tree_Trunk", position + new Vector3(0f, 1.2f, 0f), new Vector3(0.35f, 1.2f, 0.35f), warmWood, false);
            CreateSphere("Tree_Crown", position + new Vector3(0f, 3.0f, 0f), new Vector3(2.2f, 2.7f, 2.2f), plant, false);
        }

        private static void BuildCar(Vector3 position, Quaternion rotation)
        {
            GameObject car = new GameObject("ParkedCar_Stylized"); car.transform.SetPositionAndRotation(position, rotation);
            CreateBoxChild(car.transform, "Body", new Vector3(0f, 0.65f, 0f), new Vector3(4.2f, 0.85f, 1.85f), blue, false);
            CreateBoxChild(car.transform, "Cabin", new Vector3(-0.2f, 1.35f, 0f), new Vector3(2.15f, 0.85f, 1.6f), glass, false);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    CreateCylinderChild(car.transform, "Wheel", new Vector3(x * 1.25f, 0.35f, z * 0.95f), new Vector3(0.38f, 0.17f, 0.38f), darkMetal, Quaternion.Euler(0f, 0f, 90f), false);
        }

        private static void BuildDiningTable(Vector3 position)
        {
            CreateBox("DiningTable_Top", position + new Vector3(0f, 0.85f, 0f), new Vector3(2.0f, 0.14f, 1.0f), warmWood, false);
            for (int x = -1; x <= 1; x += 2)
                CreateBox("DiningTable_Leg", position + new Vector3(x * 0.75f, 0.42f, 0f), new Vector3(0.12f, 0.82f, 0.12f), darkMetal, false);
            CreateBox("DiningChair_01", position + new Vector3(0f, 0.45f, 0.8f), new Vector3(0.8f, 0.1f, 0.8f), fabric, false);
            CreateBox("DiningChair_02", position + new Vector3(0f, 0.45f, -0.8f), new Vector3(0.8f, 0.1f, 0.8f), fabric, false);
        }

        private static void BuildShelf(string name, Vector3 position)
        {
            GameObject shelf = new GameObject(name); shelf.transform.position = position;
            CreateBoxChild(shelf.transform, "ShelfBack", new Vector3(0f, 1.25f, 0.25f), new Vector3(2.1f, 2.5f, 0.14f), wood, false);
            for (int level = 0; level < 4; level++)
            {
                CreateBoxChild(shelf.transform, "ShelfLevel_" + level, new Vector3(0f, 0.35f + level * 0.62f, 0f), new Vector3(2.2f, 0.08f, 0.7f), warmWood, false);
                for (int item = 0; item < 4; item++)
                    CreateBoxChild(shelf.transform, "Product_" + level + "_" + item, new Vector3(-0.78f + item * 0.52f, 0.52f + level * 0.62f, -0.1f), new Vector3(0.28f, 0.34f, 0.3f), (item % 2 == 0) ? amber : green, false);
            }
        }

        private static void BuildPetCage(string name, Vector3 position)
        {
            GameObject cage = new GameObject(name); cage.transform.position = position;
            CreateBoxChild(cage.transform, "Base", new Vector3(0f, 0.25f, 0f), new Vector3(2.2f, 0.5f, 1.3f), wood, false);
            CreateBoxChild(cage.transform, "GlassFront", new Vector3(0f, 1.15f, -0.55f), new Vector3(2.1f, 1.4f, 0.05f), glass, false);
            CreateBoxChild(cage.transform, "GlassBack", new Vector3(0f, 1.15f, 0.55f), new Vector3(2.1f, 1.4f, 0.05f), glass, false);
            CreateBoxChild(cage.transform, "GlassLeft", new Vector3(-1.05f, 1.15f, 0f), new Vector3(0.05f, 1.4f, 1.1f), glass, false);
            CreateBoxChild(cage.transform, "GlassRight", new Vector3(1.05f, 1.15f, 0f), new Vector3(0.05f, 1.4f, 1.1f), glass, false);
            CreateSphereChild(cage.transform, "DisplayObject", new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 0.35f, 0.45f), fabric, false);
        }

        private static void BuildWindow(string name, Vector3 position, float width, float height, bool withFrame)
        {
            CreateBox(name + "_Glass", position, new Vector3(width, height, 0.08f), glass, false);
            if (!withFrame) return;
            CreateBox(name + "_FrameTop", position + new Vector3(0f, height * 0.5f, 0f), new Vector3(width + 0.12f, 0.09f, 0.16f), darkMetal, false);
            CreateBox(name + "_FrameBottom", position + new Vector3(0f, -height * 0.5f, 0f), new Vector3(width + 0.12f, 0.09f, 0.16f), darkMetal, false);
            CreateBox(name + "_FrameLeft", position + new Vector3(-width * 0.5f, 0f, 0f), new Vector3(0.09f, height, 0.16f), darkMetal, false);
            CreateBox(name + "_FrameRight", position + new Vector3(width * 0.5f, 0f, 0f), new Vector3(0.09f, height, 0.16f), darkMetal, false);
        }

        private static void CreateRuntimeAndHud()
        {
            // Runtime is a standalone root: a duplicate may destroy itself on scene load,
            // but must never destroy the scene-local HUD with it.
            GameObject runtime = new GameObject("GameRuntime_SceneBootstrap");
            runtime.AddComponent<GameRuntime>();
            GameObject hud = new GameObject("GameHud");
            hud.AddComponent<GameHud>();
        }

        private static void CreatePlayer(Vector3 position, Quaternion rotation)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.SetPositionAndRotation(position, rotation);
            CharacterController character = player.AddComponent<CharacterController>();
            character.height = 1.82f;
            character.radius = 0.34f;
            character.center = new Vector3(0f, 0.91f, 0f);
            character.stepOffset = 0.32f;
            character.slopeLimit = 48f;
            player.AddComponent<PlayerController>();
            player.AddComponent<PlayerInteractor>();
        }

        private static void CreateSpawn(string id, Vector3 position, Quaternion rotation)
        {
            GameObject spawn = new GameObject(id);
            spawn.transform.SetPositionAndRotation(position, rotation);
            spawn.AddComponent<SceneSpawnPoint>().Configure(id);
        }

        private static GameObject CreateInteractable(string name, Vector3 position, Vector3 size, InteractionKind kind, string prompt)
        {
            GameObject go = new GameObject(name);
            go.transform.position = position;
            BoxCollider collider = go.AddComponent<BoxCollider>();
            collider.size = size;
            InteractionTarget target = go.AddComponent<InteractionTarget>();
            target.Configure(kind, prompt);
            return go;
        }

        private static GameObject BuildDoor(string name, Vector3 position, Vector3 size, Material material, InteractionKind kind, string prompt, string destination, string spawn)
        {
            return CreateDoor(name, position, size, material, kind, prompt, destination, spawn);
        }

        private static GameObject CreateDoor(string name, Vector3 position, Vector3 size, Material material, InteractionKind kind, string prompt, string destination, string spawn)
        {
            GameObject door = CreateBox(name, position, size, material);
            CreateBox(name + "_Handle", position + new Vector3(-size.x * 0.32f, 0f, -size.z * 0.65f), new Vector3(0.07f, 0.22f, 0.06f), amber, false);
            InteractionTarget target = door.AddComponent<InteractionTarget>();
            target.Configure(kind, prompt, destination, spawn);
            return door;
        }

        private static GameObject BuildDoorOnParent(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material, InteractionKind kind, string prompt, string destination, string spawn)
        {
            GameObject door = CreateBoxChild(parent, name, localPosition, size, material);
            CreateBoxChild(parent, name + "_Handle", localPosition + new Vector3(-size.x * 0.32f, 0f, -size.z * 0.7f), new Vector3(0.07f, 0.22f, 0.06f), amber, false);
            InteractionTarget target = door.AddComponent<InteractionTarget>();
            target.Configure(kind, prompt, destination, spawn);
            return door;
        }

        private static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material, bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            if (!collider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        private static GameObject CreateBoxChild(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, bool collider = true)
        {
            GameObject go = CreateBox(name, parent.TransformPoint(localPosition), localScale, material, collider);
            go.transform.SetParent(parent, true);
            go.transform.localPosition = localPosition;
            return go;
        }

        private static GameObject CreateCylinder(string name, Vector3 position, Vector3 scale, Material material, bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject CreateCylinderChild(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, Quaternion localRotation, bool collider = true)
        {
            GameObject go = CreateCylinder(name, parent.TransformPoint(localPosition), localScale, material, collider);
            go.transform.SetParent(parent, true);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            return go;
        }

        private static GameObject CreateSphere(string name, Vector3 position, Vector3 scale, Material material, bool collider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject CreateSphereChild(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, bool collider = true)
        {
            GameObject go = CreateSphere(name, parent.TransformPoint(localPosition), localScale, material, collider);
            go.transform.SetParent(parent, true);
            go.transform.localPosition = localPosition;
            return go;
        }

        private static void BuildWallSign(string name, string title, Vector3 position, float width, float height, Material boardMaterial)
        {
            GameObject root = new GameObject(name + "_Mounted");
            root.transform.position = position;
            CreateBoxChild(root.transform, "SignBoard", Vector3.zero, new Vector3(width, height, 0.14f), boardMaterial, false);
            CreateBoxChild(root.transform, "MountRail", new Vector3(0f, 0f, 0.12f), new Vector3(width + 0.1f, 0.10f, 0.12f), darkMetal, false);
            CreateWorldTextChild(root.transform, "SignText", title, new Vector3(0f, 0f, -0.09f), Quaternion.Euler(0f, 180f, 0f), 0.12f, white);
        }

        private static void CreateWorldTextChild(Transform parent, string name, string text, Vector3 localPosition, Quaternion localRotation, float size, Material colorMaterial)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            TextMesh mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 72;
            mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = colorMaterial.color;
            mesh.font = LoadBuiltinFont();
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && mesh.font != null) renderer.sharedMaterial = mesh.font.material;
        }

        private static Font LoadBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }

        private static void CreatePointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.position = position;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
        }

        private static void CreatePointLightChild(Transform parent, string name, Vector3 localPosition, Color color, float intensity, float range)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = localPosition;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
        }

        private static void CreateDirectionalLight(Color color, float intensity, Quaternion rotation)
        {
            GameObject lightObject = new GameObject("DirectionalLight");
            lightObject.transform.rotation = rotation;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
        }

        private static void SetupEnvironment(Color ambient, Color fog, bool enableFog)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = enableFog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = 0.0025f;
            RenderSettings.skybox = null;
        }

        private static void NewScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static void SaveScene(string sceneName)
        {
            string path = SceneFolder + "/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
        }

        private static void SetBuildScenes()
        {
            string[] names = { "MainMenu", "Apartment", "MoscowDistrict", "FastFoodInterior", "GroceryInterior", "PetShopInterior" };
            HashSet<string> newSceneNames = new HashSet<string>(names);
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            HashSet<string> includedPaths = new HashSet<string>();

            // Put the new game's entry point and scenes first.
            for (int i = 0; i < names.Length; i++)
            {
                string path = SceneFolder + "/" + names[i] + ".unity";
                scenes.Add(new EditorBuildSettingsScene(path, true));
                includedPaths.Add(path);
            }

            // Preserve unrelated scenes already configured by the user, but skip old
            // scenes with matching names to prevent ambiguous SceneManager.LoadScene calls.
            EditorBuildSettingsScene[] previous = EditorBuildSettings.scenes;
            for (int i = 0; i < previous.Length; i++)
            {
                string path = previous[i].path;
                if (string.IsNullOrEmpty(path) || includedPaths.Contains(path)) continue;
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (newSceneNames.Contains(fileName)) continue;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                scenes.Add(previous[i]);
                includedPaths.Add(path);
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds an original winter-neighbourhood art direction to the existing v0.2 scenes.
/// The upgrade is additive: it does not rebuild or replace the gameplay scenes.
/// </summary>
public static class OtKassyAtmosphereUpgradeBuilder
{
    private const string Root = "Assets/_Project";
    private const string Scenes = Root + "/Scenes";
    private const string Materials = Root + "/Materials/AtmosphereV03";
    private const string MainMenuPath = Scenes + "/MainMenu.unity";
    private const string ApartmentPath = Scenes + "/Apartment.unity";
    private const string StreetPath = Scenes + "/MoscowStreet.unity";
    private const string FastFoodPath = Scenes + "/FastFood.unity";
    private const string VisualRootName = "OtKassy_Atmosphere_v03";

    private static Material snow;
    private static Material snowShade;
    private static Material asphalt;
    private static Material concrete;
    private static Material concreteDark;
    private static Material wallWarm;
    private static Material wallCool;
    private static Material wood;
    private static Material woodLight;
    private static Material metal;
    private static Material glass;
    private static Material glassWarm;
    private static Material amber;
    private static Material teal;
    private static Material coatBlue;
    private static Material coatGreen;
    private static Material coatRust;
    private static Material skin;
    private static Material plant;
    private static Material signWhite;

    [MenuItem("Tools/От кассы до миллиона/Добавить атмосферный дизайн v0.3")]
    public static void ApplyUpgrade()
    {
        string[] paths = { MainMenuPath, ApartmentPath, StreetPath, FastFoodPath };
        for (int i = 0; i < paths.Length; i++)
        {
            if (!File.Exists(paths[i]))
            {
                EditorUtility.DisplayDialog(
                    "Сцены не найдены",
                    "Не найдена сцена: " + paths[i] + "\n\nСначала собери базовый прототип v0.2 через меню Tools.",
                    "Понятно");
                return;
            }
        }

        if (!EditorUtility.DisplayDialog(
            "Атмосферный дизайн v0.3",
            "Будут сохранены резервные копии сцен, добавлены зимние детали района, освещение, прохожие, интерьерные мелочи, обновлённый HUD и курьерская подработка. Основные игровые сцены и сохранения не удаляются.",
            "Применить дизайн", "Отмена"))
            return;

        EnsureFolders();
        CreateMaterials();

        ApplyToScene(MainMenuPath, BuildMenuBackdrop);
        ApplyToScene(ApartmentPath, BuildApartmentDetails);
        ApplyToScene(StreetPath, BuildStreetDetails);
        ApplyToScene(FastFoodPath, BuildFastFoodDetails);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

        EditorUtility.DisplayDialog(
            "Дизайн v0.3 применён",
            "Добавлены атмосферные детали и курьерская подработка.\n\nЗапусти MainMenu → Новая игра → Сложная. В игре используй E для взаимодействия; курьерский заказ можно открыть через телефон или доску на улице.",
            "Готово");
    }

    private static void EnsureFolders()
    {
        Directory.CreateDirectory(Materials);
        Directory.CreateDirectory(Root + "/Backups");
        Directory.CreateDirectory(Root + "/Scripts/World");
    }

    private static void ApplyToScene(string path, System.Action<GameObject> build)
    {
        string sceneName = Path.GetFileNameWithoutExtension(path);
        string backupPath = AssetDatabase.GenerateUniqueAssetPath(Root + "/Backups/" + sceneName + "_before_v03.unity");
        AssetDatabase.CopyAsset(path, backupPath);

        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        GameObject oldRoot = GameObject.Find(VisualRootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject root = new GameObject(VisualRootName);
        build(root);
        AddAtmosphereController(root, sceneName == "MoscowStreet");
        if (sceneName == "Apartment" || sceneName == "MoscowStreet" || sceneName == "FastFood")
            EnsureCourierSystem();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("[OtKassy v0.3] Обновлена сцена: " + path + ". Резервная копия: " + backupPath);
    }

    private static void CreateMaterials()
    {
        snow = MakeMaterial("Snow", new Color(0.76f, 0.82f, 0.84f));
        snowShade = MakeMaterial("SnowShade", new Color(0.57f, 0.66f, 0.72f));
        asphalt = MakeMaterial("Asphalt", new Color(0.105f, 0.145f, 0.18f));
        concrete = MakeMaterial("Concrete", new Color(0.48f, 0.55f, 0.58f));
        concreteDark = MakeMaterial("ConcreteDark", new Color(0.24f, 0.31f, 0.35f));
        wallWarm = MakeMaterial("WallWarm", new Color(0.69f, 0.68f, 0.62f));
        wallCool = MakeMaterial("WallCool", new Color(0.40f, 0.51f, 0.58f));
        wood = MakeMaterial("Wood", new Color(0.19f, 0.16f, 0.14f));
        woodLight = MakeMaterial("WoodLight", new Color(0.48f, 0.37f, 0.27f));
        metal = MakeMaterial("Metal", new Color(0.27f, 0.34f, 0.38f), 0.18f);
        glass = MakeMaterial("Glass", new Color(0.23f, 0.39f, 0.48f), 0.02f);
        glassWarm = MakeMaterial("GlassWarm", new Color(0.90f, 0.58f, 0.28f), 1.8f);
        amber = MakeMaterial("Amber", new Color(0.91f, 0.62f, 0.30f), 1.3f);
        teal = MakeMaterial("Teal", new Color(0.17f, 0.39f, 0.43f));
        coatBlue = MakeMaterial("CoatBlue", new Color(0.15f, 0.28f, 0.39f));
        coatGreen = MakeMaterial("CoatGreen", new Color(0.24f, 0.34f, 0.28f));
        coatRust = MakeMaterial("CoatRust", new Color(0.53f, 0.28f, 0.20f));
        skin = MakeMaterial("Skin", new Color(0.76f, 0.59f, 0.47f));
        plant = MakeMaterial("Plant", new Color(0.23f, 0.38f, 0.30f));
        signWhite = MakeMaterial("SignWhite", new Color(0.88f, 0.91f, 0.88f));
    }

    private static Material MakeMaterial(string name, Color color, float emission = 0f)
    {
        string path = Materials + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                Debug.LogError("[OtKassy v0.3] Не найден подходящий Shader для материала " + name + ". Проверь URP/Shader settings.");
                return null;
            }
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (emission > 0f && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void AddAtmosphereController(GameObject root, bool enableSnow)
    {
        AtmosphericWorldController controller = root.AddComponent<AtmosphericWorldController>();
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        Light sun = null;
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type == LightType.Directional)
            {
                sun = lights[i];
                break;
            }
        }

        ParticleSystem snowSystem = null;
        if (enableSnow)
            snowSystem = CreateSnow(root.transform);

        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("snowEnabled").boolValue = enableSnow;
        serialized.FindProperty("snowParticles").objectReferenceValue = snowSystem;
        serialized.FindProperty("keyLight").objectReferenceValue = sun;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureCourierSystem()
    {
        if (Object.FindAnyObjectByType<CourierSideJobSystem>() != null) return;
        new GameObject("CourierSideJobSystem").AddComponent<CourierSideJobSystem>();
    }

    private static void BuildMenuBackdrop(GameObject root)
    {
        ApplyEnvironment("MainMenu", false);
        CreateCube(root.transform, "Menu_SnowGround", new Vector3(0f, -0.75f, 8f), new Vector3(70f, 0.6f, 12f), snowShade);
        CreateCube(root.transform, "Menu_Road", new Vector3(0f, -0.42f, 3f), new Vector3(70f, 0.08f, 7f), asphalt);

        float[] x = { -25f, -18f, -10f, -2f, 7f, 16f, 24f };
        float[] height = { 11f, 16f, 13f, 19f, 14f, 17f, 12f };
        for (int i = 0; i < x.Length; i++)
        {
            float z = 14f + (i % 2) * 2f;
            Material building = (i % 2 == 0) ? wallCool : wallWarm;
            CreateCube(root.transform, "Menu_DistantBlock_" + i, new Vector3(x[i], height[i] * 0.5f - 0.5f, z), new Vector3(7f + (i % 3), height[i], 4f), building);
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 2; col++)
                {
                    Vector3 pos = new Vector3(x[i] - 1.7f + col * 3.4f, 1.6f + row * 3.6f, z - 2.03f);
                    CreateCube(root.transform, "Menu_Window_" + i + "_" + row + "_" + col, pos, new Vector3(1.05f, 1.0f, 0.08f), ((i + row + col) % 3 == 0) ? glassWarm : glass);
                }
            }
        }

        for (int i = -2; i <= 2; i++)
            CreateStreetLamp(root.transform, new Vector3(i * 9f + 3f, 0f, 1f), i % 2 == 0);
    }

    private static void BuildApartmentDetails(GameObject root)
    {
        ApplyEnvironment("Apartment", false);
        ApplyMaterialByName("Floor", woodLight);
        ApplyMaterialByName("BackWall", wallWarm);
        ApplyMaterialByName("LeftWall", wallWarm);
        ApplyMaterialByName("RightWall", wallWarm);
        ApplyMaterialByName("Ceiling", wallCool);
        ApplyMaterialByName("WindowGlass", glass);
        ApplyMaterialByName("BedMattress", teal);

        // Rug, soft edge stripe, and warm floor lamp.
        CreateCube(root.transform, "Apartment_Rug", new Vector3(0.1f, 0.025f, 0.15f), new Vector3(3.0f, 0.035f, 2.4f), teal);
        CreateCube(root.transform, "Apartment_Rug_Inlay", new Vector3(0.1f, 0.047f, 0.15f), new Vector3(2.78f, 0.012f, 2.18f), wallWarm);
        CreateFloorLamp(root.transform, new Vector3(-4.15f, 0f, 2.9f));

        // Curtains and a little window sill life.
        CreateCube(root.transform, "Apartment_CurtainLeft", new Vector3(-1.65f, 2.0f, 4.65f), new Vector3(0.48f, 1.5f, 0.18f), coatBlue);
        CreateCube(root.transform, "Apartment_CurtainRight", new Vector3(1.22f, 2.0f, 4.65f), new Vector3(0.48f, 1.5f, 0.18f), coatBlue);
        CreateCube(root.transform, "Apartment_CurtainRail", new Vector3(-0.2f, 2.78f, 4.63f), new Vector3(3.15f, 0.06f, 0.08f), metal);
        CreatePlant(root.transform, new Vector3(1.55f, 1.3f, 4.35f), 1.0f);
        CreateCube(root.transform, "Apartment_Radiator_Top", new Vector3(-0.2f, 0.66f, 4.58f), new Vector3(1.85f, 0.08f, 0.32f), signWhite);

        // Desk details, bookshelf, poster, and a few small personal objects.
        CreateCube(root.transform, "Apartment_Laptop_Base", new Vector3(2.85f, 1.02f, 1.88f), new Vector3(0.62f, 0.045f, 0.42f), metal);
        CreateCube(root.transform, "Apartment_Laptop_Screen", new Vector3(2.85f, 1.24f, 2.06f), new Vector3(0.62f, 0.42f, 0.045f), concreteDark);
        CreateCube(root.transform, "Apartment_Laptop_Display", new Vector3(2.85f, 1.24f, 2.03f), new Vector3(0.54f, 0.33f, 0.012f), teal);
        CreateCylinder(root.transform, "Apartment_Mug", new Vector3(2.05f, 1.08f, 1.86f), new Vector3(0.12f, 0.12f, 0.12f), signWhite);
        CreateCube(root.transform, "Apartment_Shelf", new Vector3(4.72f, 1.75f, -0.9f), new Vector3(0.2f, 1.1f, 2.5f), wood);
        CreateCube(root.transform, "Apartment_Shelf_Top", new Vector3(4.54f, 2.34f, -0.9f), new Vector3(0.5f, 0.08f, 2.7f), woodLight);
        for (int i = 0; i < 4; i++)
            CreateCube(root.transform, "Apartment_Book_" + i, new Vector3(4.45f, 1.55f + (i % 2) * 0.15f, -1.7f + i * 0.48f), new Vector3(0.22f, 0.35f + (i % 2) * 0.1f, 0.32f), i % 2 == 0 ? coatRust : coatBlue);

        CreatePictureFrame(root.transform, new Vector3(2.7f, 2.15f, 4.82f), Quaternion.identity, "МОСКВА");
        CreatePlant(root.transform, new Vector3(4.35f, 0f, 4.1f), 0.85f);
        CreateLampGlow(root.transform, new Vector3(3.95f, 2.68f, -2.35f), new Color(1f, 0.72f, 0.45f), 1.2f, 5f);
    }

    private static void BuildStreetDetails(GameObject root)
    {
        ApplyEnvironment("MoscowStreet", true);
        ApplyMaterialByName("Ground", snow);
        ApplyMaterialByName("Road", asphalt);
        ApplyMaterialByName("ApartmentBlock", wallCool);
        ApplyMaterialByName("OfficeBlock", concrete);
        ApplyMaterialByName("FarBuildingA", wallWarm);
        ApplyMaterialByName("FarBuildingB", wallCool);
        ApplyMaterialByName("HomeBuildingFront", wallWarm);
        ApplyMaterialByName("FastFoodBuilding", teal);
        ApplyMaterialByName("GroceryBuilding", wallCool);
        ApplyMaterialByName("PetShopBuilding", coatGreen);

        AddBuildingWindows(root.transform, new Vector3(-15f, 7f, 5f), new Vector3(10f, 14f, 18f), true, "Street_Apt");
        AddBuildingWindows(root.transform, new Vector3(16f, 6f, 10f), new Vector3(12f, 12f, 18f), true, "Street_Office");
        AddBuildingWindows(root.transform, new Vector3(-16f, 5f, -18f), new Vector3(11f, 10f, 14f), true, "Street_FarA");
        AddBuildingWindows(root.transform, new Vector3(17f, 8f, -18f), new Vector3(12f, 16f, 14f), true, "Street_FarB");

        // Snow banks keep the road edges readable without blocking the player path.
        for (int i = 0; i < 10; i++)
        {
            float z = -26f + i * 5.7f;
            CreateSphere(root.transform, "SnowBank_L_" + i, new Vector3(-7.3f, 0.18f, z), new Vector3(1.8f, 0.42f, 2.8f), (i % 2 == 0) ? snow : snowShade);
            CreateSphere(root.transform, "SnowBank_R_" + i, new Vector3(7.3f, 0.16f, z + 1.1f), new Vector3(1.5f, 0.34f, 2.2f), snow);
        }

        // A small bus stop: shelter, bench, timetable panel and warm overhead light.
        Vector3 stop = new Vector3(7.2f, 0f, 17f);
        CreateCube(root.transform, "BusStop_Roof", stop + new Vector3(0f, 2.55f, 0f), new Vector3(4.6f, 0.18f, 2.3f), concreteDark);
        CreateCube(root.transform, "BusStop_Back", stop + new Vector3(0f, 1.35f, 0.95f), new Vector3(4.5f, 2.45f, 0.08f), glass);
        CreateCube(root.transform, "BusStop_SideL", stop + new Vector3(-2.2f, 1.3f, 0f), new Vector3(0.08f, 2.5f, 2.0f), metal);
        CreateCube(root.transform, "BusStop_SideR", stop + new Vector3(2.2f, 1.3f, 0f), new Vector3(0.08f, 2.5f, 2.0f), metal);
        CreateCube(root.transform, "BusStop_Bench", stop + new Vector3(0f, 0.55f, 0.45f), new Vector3(2.8f, 0.14f, 0.55f), woodLight);
        CreateCube(root.transform, "BusStop_BenchLegL", stop + new Vector3(-1.1f, 0.28f, 0.45f), new Vector3(0.12f, 0.55f, 0.14f), metal);
        CreateCube(root.transform, "BusStop_BenchLegR", stop + new Vector3(1.1f, 0.28f, 0.45f), new Vector3(0.12f, 0.55f, 0.14f), metal);
        CreateCube(root.transform, "BusStop_Sign", stop + new Vector3(-2.55f, 2.6f, -0.25f), new Vector3(0.62f, 0.9f, 0.12f), teal);
        CreateText(root.transform, "BusStop_Label", "ОСТАНОВКА", stop + new Vector3(0f, 2.95f, -0.1f), Quaternion.identity, 0.16f, signWhite);
        CreateLampGlow(root.transform, stop + new Vector3(0f, 2.35f, -0.8f), new Color(1f, 0.72f, 0.43f), 1.1f, 6f);

        // Five street lamps and a few compact trees along the edge of the district.
        CreateStreetLamp(root.transform, new Vector3(-7f, 0f, -20f), true);
        CreateStreetLamp(root.transform, new Vector3(7f, 0f, -4f), false);
        CreateStreetLamp(root.transform, new Vector3(-7f, 0f, 12f), true);
        CreateStreetLamp(root.transform, new Vector3(7f, 0f, 27f), false);
        CreateTree(root.transform, new Vector3(-12f, 0f, 17f), 1.0f);
        CreateTree(root.transform, new Vector3(-19f, 0f, 5f), 1.25f);
        CreateTree(root.transform, new Vector3(17f, 0f, 18f), 1.1f);
        CreateTree(root.transform, new Vector3(20f, 0f, -7f), 0.9f);

        // Parked car outside the main road, with recognizable but simple details.
        CreateParkedCar(root.transform, new Vector3(9.8f, 0.02f, -8.5f));
        CreateBin(root.transform, new Vector3(-6.8f, 0f, 5.5f));
        CreateBin(root.transform, new Vector3(6.7f, 0f, -22f));

        // Courier app and physical route points. The active pickup/drop-off markers are controlled by the job system.
        GameObject board = CreateInteractableCube(root.transform, "Courier_Board", new Vector3(4.6f, 1.25f, 13.7f), new Vector3(0.95f, 1.45f, 0.12f), teal,
            WorldInteractionKind.CourierBoard, "Открыть доску курьерских заказов");
        CreateText(root.transform, "Courier_Board_Text", "ЗАКАЗЫ\nРАЙОНА", board.transform.position + new Vector3(0f, 0.05f, -0.08f), Quaternion.identity, 0.13f, signWhite);

        GameObject pickup = CreateInteractableCube(root.transform, "Courier_Pickup", new Vector3(13.2f, 0.42f, -11.2f), new Vector3(0.72f, 0.72f, 0.72f), woodLight,
            WorldInteractionKind.CourierPickup, "Забрать посылку в пункте выдачи");
        CreateText(pickup.transform, "Courier_Pickup_Text", "ПОСЫЛКА", pickup.transform.position + new Vector3(0f, 0.72f, 0f), Quaternion.identity, 0.12f, amber);
        pickup.SetActive(false);

        Vector3[] destinationPositions = {
            new Vector3(-20f, 0.48f, 20f),
            new Vector3(20f, 0.48f, 22f),
            new Vector3(-20f, 0.48f, -23f)
        };
        for (int i = 0; i < destinationPositions.Length; i++)
        {
            GameObject drop = CreateInteractableCube(root.transform, "Courier_Dropoff_" + i, destinationPositions[i], new Vector3(0.75f, 0.85f, 0.75f), teal,
                WorldInteractionKind.CourierDropoff, "Передать посылку клиенту — подъезд " + (char)('А' + i));
            WorldInteractable interactable = drop.GetComponent<WorldInteractable>();
            interactable.variantIndex = i;
            CreateText(drop.transform, "Courier_Dropoff_Text_" + i, "КЛИЕНТ", drop.transform.position + new Vector3(0f, 0.95f, 0f), Quaternion.identity, 0.12f, signWhite);
            drop.SetActive(false);
        }

        GameObject bikeStand = CreateInteractableCube(root.transform, "Courier_Bike_Rental", new Vector3(4.5f, 0.55f, 19.2f), new Vector3(0.8f, 1.05f, 0.35f), coatRust,
            WorldInteractionKind.BikeRental, "Арендовать электровелосипед за 150 ₽");
        CreateText(bikeStand.transform, "Courier_Bike_Label", "ПРОКАТ", bikeStand.transform.position + new Vector3(0f, 0.8f, 0f), Quaternion.identity, 0.12f, signWhite);
        CreateElectricBike(root.transform, new Vector3(5.8f, 0.05f, 20.0f));

        AddPedestrian(root.transform, "Pedestrian_Winter_01", new Vector3(-4f, 0f, -18f), new Vector3(4f, 0f, -15f), coatBlue, 0.82f, 0.1f);
        AddPedestrian(root.transform, "Pedestrian_Winter_02", new Vector3(4f, 0f, 7f), new Vector3(-3f, 0f, 11f), coatGreen, 0.72f, 1.4f);
        AddPedestrian(root.transform, "Pedestrian_Winter_03", new Vector3(-12f, 0f, 24f), new Vector3(-16f, 0f, 20f), coatRust, 0.68f, 2.5f);
        AddPedestrian(root.transform, "Pedestrian_Winter_04", new Vector3(15f, 0f, -17f), new Vector3(18f, 0f, -13f), coatBlue, 0.76f, 3.2f);
    }

    private static void BuildFastFoodDetails(GameObject root)
    {
        ApplyEnvironment("FastFood", false);
        ApplyMaterialByName("Floor", concreteDark);
        ApplyMaterialByName("BackWall", wallWarm);
        ApplyMaterialByName("LeftWall", wallWarm);
        ApplyMaterialByName("RightWall", wallWarm);
        ApplyMaterialByName("CounterBase", wood);
        ApplyMaterialByName("CounterTop", metal);
        ApplyMaterialByName("FastFoodBuilding", teal);

        // A warmer, more believable service counter and menu boards.
        CreateCube(root.transform, "FastFood_MenuBoard_Left", new Vector3(-4.2f, 2.55f, 6.75f), new Vector3(3.6f, 1.4f, 0.13f), concreteDark);
        CreateCube(root.transform, "FastFood_MenuBoard_Right", new Vector3(0f, 2.55f, 6.75f), new Vector3(3.6f, 1.4f, 0.13f), concreteDark);
        CreateText(root.transform, "FastFood_MenuText_Left", "БУРГЕРЫ   •   КОМБО\nКАРТОФЕЛЬ   •   НАПИТКИ", new Vector3(-4.2f, 2.55f, 6.66f), Quaternion.identity, 0.12f, signWhite);
        CreateText(root.transform, "FastFood_MenuText_Right", "ОБЕДЫ ОТ 250 ₽\nБЫСТРО. ТЁПЛО. РЯДОМ.", new Vector3(0f, 2.55f, 6.66f), Quaternion.identity, 0.12f, amber);

        // Simple table zone with stools: decorative, no colliders, leaving the register route free.
        CreateDiningSet(root.transform, new Vector3(-4.8f, 0f, -1.6f));
        CreateDiningSet(root.transform, new Vector3(4.8f, 0f, -1.6f));
        CreateFoodTray(root.transform, new Vector3(-3.9f, 1.28f, 2.2f));
        CreateFoodTray(root.transform, new Vector3(3.5f, 1.28f, 2.2f));
        CreateLampGlow(root.transform, new Vector3(-3.5f, 3.0f, 0.5f), new Color(1f, 0.79f, 0.55f), 1.3f, 8f);
        CreateLampGlow(root.transform, new Vector3(3.5f, 3.0f, 0.5f), new Color(1f, 0.79f, 0.55f), 1.3f, 8f);
        CreateCube(root.transform, "FastFood_WallStripe", new Vector3(0f, 2.0f, 6.82f), new Vector3(14f, 0.07f, 0.04f), amber);
        CreateText(root.transform, "FastFood_Brand", "ТЁПЛЫЙ УГОЛОК", new Vector3(0f, 3.25f, 6.72f), Quaternion.identity, 0.16f, signWhite);
    }

    private static void ApplyEnvironment(string sceneName, bool street)
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.44f, 0.50f);
        RenderSettings.fog = street;
        RenderSettings.fogColor = new Color(0.55f, 0.63f, 0.68f);
        RenderSettings.fogDensity = street ? 0.0045f : 0.0015f;

        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type == LightType.Directional)
            {
                lights[i].color = sceneName == "FastFood" || sceneName == "Apartment"
                    ? new Color(1f, 0.88f, 0.72f)
                    : new Color(0.73f, 0.82f, 0.91f);
                lights[i].intensity = sceneName == "MainMenu" ? 0.75f : 0.95f;
                lights[i].shadows = LightShadows.Soft;
            }
        }
    }

    private static void ApplyMaterialByName(string objectName, Material material)
    {
        GameObject target = GameObject.Find(objectName);
        if (target == null || material == null) return;
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
    }

    private static void AddBuildingWindows(Transform parent, Vector3 center, Vector3 size, bool warmSome, string prefix)
    {
        float faceZ = center.z - size.z * 0.5f - 0.04f;
        int columns = Mathf.Max(2, Mathf.FloorToInt(size.x / 2.6f));
        int rows = Mathf.Max(2, Mathf.FloorToInt(size.y / 3.0f));
        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                float x = center.x - size.x * 0.5f + 1.35f + col * 2.5f;
                float y = center.y - size.y * 0.5f + 2.0f + row * 2.7f;
                bool lit = warmSome && ((row * 5 + col * 3) % 4 == 1 || (row + col) % 7 == 0);
                Material material = lit ? glassWarm : glass;
                CreateCube(parent, prefix + "_Window_" + row + "_" + col, new Vector3(x, y, faceZ), new Vector3(0.95f, 1.25f, 0.09f), material);
                CreateCube(parent, prefix + "_Sill_" + row + "_" + col, new Vector3(x, y - 0.7f, faceZ - 0.03f), new Vector3(1.12f, 0.08f, 0.18f), concreteDark);
            }
        }
    }

    private static void CreateStreetLamp(Transform parent, Vector3 basePosition, bool lit)
    {
        CreateCylinder(parent, "StreetLamp_Pole", basePosition + new Vector3(0f, 2.35f, 0f), new Vector3(0.075f, 2.35f, 0.075f), metal);
        CreateCube(parent, "StreetLamp_Arm", basePosition + new Vector3(0.35f, 4.5f, 0f), new Vector3(0.8f, 0.07f, 0.07f), metal);
        CreateSphere(parent, "StreetLamp_Lantern", basePosition + new Vector3(0.72f, 4.35f, 0f), new Vector3(0.28f, 0.22f, 0.28f), amber);
        if (lit) CreateLampGlow(parent, basePosition + new Vector3(0.72f, 4.25f, 0f), new Color(1f, 0.70f, 0.39f), 0.8f, 7f);
    }

    private static void CreateFloorLamp(Transform parent, Vector3 basePosition)
    {
        CreateCylinder(parent, "Apartment_FloorLamp_Base", basePosition + new Vector3(0f, 0.08f, 0f), new Vector3(0.36f, 0.08f, 0.36f), metal);
        CreateCylinder(parent, "Apartment_FloorLamp_Pole", basePosition + new Vector3(0f, 0.85f, 0f), new Vector3(0.055f, 0.85f, 0.055f), metal);
        CreateCylinder(parent, "Apartment_FloorLamp_Shade", basePosition + new Vector3(0f, 1.7f, 0f), new Vector3(0.42f, 0.32f, 0.42f), amber);
        CreateLampGlow(parent, basePosition + new Vector3(0f, 1.58f, 0f), new Color(1f, 0.72f, 0.46f), 0.8f, 5f);
    }

    private static void CreatePlant(Transform parent, Vector3 position, float scale)
    {
        CreateCylinder(parent, "Apartment_PlantPot", position + new Vector3(0f, 0.22f * scale, 0f), new Vector3(0.34f * scale, 0.22f * scale, 0.34f * scale), coatRust);
        CreateCylinder(parent, "Apartment_PlantStem", position + new Vector3(0f, 0.72f * scale, 0f), new Vector3(0.045f * scale, 0.55f * scale, 0.045f * scale), plant);
        for (int i = 0; i < 5; i++)
        {
            float angle = i * 72f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0.25f * scale, 0.1f * scale, 0f);
            CreateSphere(parent, "Apartment_PlantLeaf_" + i, position + new Vector3(0f, 0.92f * scale, 0f) + offset,
                new Vector3(0.34f * scale, 0.12f * scale, 0.18f * scale), plant);
        }
    }

    private static void CreatePictureFrame(Transform parent, Vector3 position, Quaternion rotation, string text)
    {
        GameObject frame = CreateCube(parent, "Apartment_PictureFrame", position, new Vector3(1.4f, 0.86f, 0.08f), wood);
        frame.transform.rotation = rotation;
        GameObject canvas = CreateCube(parent, "Apartment_PictureArt", position + rotation * new Vector3(0f, 0f, -0.05f), new Vector3(1.22f, 0.68f, 0.025f), teal);
        canvas.transform.rotation = rotation;
        CreateText(parent, "Apartment_PictureText", text, position + rotation * new Vector3(0f, 0f, -0.075f), rotation, 0.18f, signWhite);
    }

    private static void CreateLampGlow(Transform parent, Vector3 position, Color color, float intensity, float range)
    {
        GameObject lamp = new GameObject("Atmosphere_WarmLight");
        lamp.transform.SetParent(parent, true);
        lamp.transform.position = position;
        Light light = lamp.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    private static void CreateTree(Transform parent, Vector3 position, float scale)
    {
        CreateCylinder(parent, "Tree_Trunk", position + new Vector3(0f, 0.9f * scale, 0f), new Vector3(0.22f * scale, 0.9f * scale, 0.22f * scale), wood);
        CreateSphere(parent, "Tree_Crown_Lower", position + new Vector3(0f, 2.2f * scale, 0f), new Vector3(1.25f * scale, 1.55f * scale, 1.25f * scale), plant);
        CreateSphere(parent, "Tree_Crown_Upper", position + new Vector3(0f, 3.2f * scale, 0f), new Vector3(0.95f * scale, 1.1f * scale, 0.95f * scale), plant);
        CreateSphere(parent, "Tree_SnowCap", position + new Vector3(0f, 4.05f * scale, 0f), new Vector3(0.55f * scale, 0.36f * scale, 0.55f * scale), snow);
    }

    private static void CreateParkedCar(Transform parent, Vector3 position)
    {
        CreateCube(parent, "ParkedCar_Body", position + new Vector3(0f, 0.62f, 0f), new Vector3(2.1f, 0.72f, 4.0f), coatBlue);
        CreateCube(parent, "ParkedCar_Roof", position + new Vector3(0f, 1.18f, -0.1f), new Vector3(1.6f, 0.55f, 2.05f), wallCool);
        CreateCube(parent, "ParkedCar_Windshield", position + new Vector3(0f, 1.2f, -1.13f), new Vector3(1.42f, 0.42f, 0.06f), glass);
        CreateCube(parent, "ParkedCar_RearGlass", position + new Vector3(0f, 1.2f, 0.91f), new Vector3(1.42f, 0.42f, 0.06f), glass);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int axle = -1; axle <= 1; axle += 2)
            {
                CreateCylinder(parent, "ParkedCar_Wheel", position + new Vector3(side * 1.05f, 0.35f, axle * 1.25f), new Vector3(0.28f, 0.22f, 0.58f), concreteDark, Quaternion.Euler(0f, 0f, 90f));
            }
        }
        CreateCube(parent, "ParkedCar_LightsFront", position + new Vector3(-0.55f, 0.7f, -2.02f), new Vector3(0.32f, 0.16f, 0.05f), glassWarm);
        CreateCube(parent, "ParkedCar_LightsFront2", position + new Vector3(0.55f, 0.7f, -2.02f), new Vector3(0.32f, 0.16f, 0.05f), glassWarm);
    }

    private static void CreateBin(Transform parent, Vector3 position)
    {
        CreateCube(parent, "Street_BinBody", position + new Vector3(0f, 0.52f, 0f), new Vector3(0.72f, 1.0f, 0.72f), concreteDark);
        CreateCube(parent, "Street_BinLid", position + new Vector3(0f, 1.05f, 0f), new Vector3(0.82f, 0.12f, 0.82f), metal);
    }

    private static void CreateElectricBike(Transform parent, Vector3 position)
    {
        CreateCylinder(parent, "Bike_WheelFront", position + new Vector3(0f, 0.42f, 0.78f), new Vector3(0.78f, 0.045f, 0.78f), concreteDark, Quaternion.Euler(90f, 0f, 0f));
        CreateCylinder(parent, "Bike_WheelRear", position + new Vector3(0f, 0.42f, -0.78f), new Vector3(0.78f, 0.045f, 0.78f), concreteDark, Quaternion.Euler(90f, 0f, 0f));
        CreateCylinder(parent, "Bike_FrameBar", position + new Vector3(0f, 0.74f, 0f), new Vector3(0.09f, 0.09f, 1.15f), teal, Quaternion.Euler(90f, 0f, 0f));
        CreateCylinder(parent, "Bike_HandlePost", position + new Vector3(0f, 0.98f, 0.68f), new Vector3(0.07f, 0.4f, 0.07f), metal);
        CreateCube(parent, "Bike_Handle", position + new Vector3(0f, 1.18f, 0.68f), new Vector3(0.72f, 0.06f, 0.08f), metal);
        CreateCube(parent, "Bike_Seat", position + new Vector3(0f, 1.0f, -0.25f), new Vector3(0.42f, 0.09f, 0.25f), wood);
    }

    private static void CreatePedestrian(Transform parent, string name, Vector3 start, Vector3 end, Material coat, float speed, float phase)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, true);
        root.transform.position = start;

        Transform body = CreatePart(root.transform, "Body", PrimitiveType.Capsule, new Vector3(0f, 1.02f, 0f), new Vector3(0.48f, 0.56f, 0.30f), coat);
        CreatePart(root.transform, "Scarf", PrimitiveType.Cube, new Vector3(0f, 1.38f, -0.03f), new Vector3(0.47f, 0.13f, 0.34f), amber);
        CreatePart(root.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.82f, 0f), new Vector3(0.43f, 0.43f, 0.40f), skin);
        CreatePart(root.transform, "Hat", PrimitiveType.Sphere, new Vector3(0f, 2.02f, 0f), new Vector3(0.46f, 0.18f, 0.43f), concreteDark);
        CreatePart(root.transform, "ArmLeft", PrimitiveType.Capsule, new Vector3(-0.34f, 1.07f, 0f), new Vector3(0.18f, 0.48f, 0.18f), coat);
        CreatePart(root.transform, "ArmRight", PrimitiveType.Capsule, new Vector3(0.34f, 1.07f, 0f), new Vector3(0.18f, 0.48f, 0.18f), coat);
        Transform legLeft = CreatePart(root.transform, "LegLeft", PrimitiveType.Capsule, new Vector3(-0.13f, 0.39f, 0f), new Vector3(0.18f, 0.4f, 0.19f), concreteDark);
        Transform legRight = CreatePart(root.transform, "LegRight", PrimitiveType.Capsule, new Vector3(0.13f, 0.39f, 0f), new Vector3(0.18f, 0.4f, 0.19f), concreteDark);

        AmbientPedestrianWalker walker = root.AddComponent<AmbientPedestrianWalker>();
        walker.pointA = start;
        walker.pointB = end;
        walker.speed = speed;
        walker.phaseOffset = phase;
        walker.leftLeg = legLeft;
        walker.rightLeg = legRight;
        walker.body = body;
    }

    private static void AddPedestrian(Transform parent, string name, Vector3 start, Vector3 end, Material coat, float speed, float phase)
    {
        CreatePedestrian(parent, name, start, end, coat, speed, phase);
    }

    private static Transform CreatePart(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        return part.transform;
    }

    private static GameObject CreateInteractableCube(Transform parent, string name, Vector3 position, Vector3 scale, Material material, WorldInteractionKind kind, string displayName)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, true);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        WorldInteractable interactable = obj.AddComponent<WorldInteractable>();
        interactable.kind = kind;
        interactable.displayName = displayName;
        return obj;
    }

    private static GameObject CreateCube(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, true);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        return obj;
    }

    private static GameObject CreateSphere(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = name;
        obj.transform.SetParent(parent, true);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        return obj;
    }

    private static GameObject CreateCylinder(Transform parent, string name, Vector3 position, Vector3 scale, Material material, Quaternion? rotation = null)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.SetParent(parent, true);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        if (rotation.HasValue) obj.transform.rotation = rotation.Value;
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        return obj;
    }

    private static void CreateDiningSet(Transform parent, Vector3 position)
    {
        CreateCylinder(parent, "FastFood_TablePedestal", position + new Vector3(0f, 0.42f, 0f), new Vector3(0.13f, 0.42f, 0.13f), metal);
        CreateCylinder(parent, "FastFood_TableTop", position + new Vector3(0f, 0.88f, 0f), new Vector3(0.78f, 0.08f, 0.78f), woodLight);
        CreateCube(parent, "FastFood_Seat", position + new Vector3(0f, 0.48f, -1.0f), new Vector3(0.82f, 0.12f, 0.82f), teal);
        CreateCylinder(parent, "FastFood_SeatLeg", position + new Vector3(0f, 0.22f, -1.0f), new Vector3(0.09f, 0.22f, 0.09f), metal);
    }

    private static void CreateFoodTray(Transform parent, Vector3 position)
    {
        CreateCube(parent, "FastFood_Tray", position, new Vector3(0.9f, 0.08f, 0.54f), signWhite);
        CreateSphere(parent, "FastFood_Burger", position + new Vector3(-0.18f, 0.13f, 0f), new Vector3(0.34f, 0.16f, 0.32f), amber);
        CreateCube(parent, "FastFood_FriesBox", position + new Vector3(0.22f, 0.2f, 0f), new Vector3(0.22f, 0.3f, 0.18f), coatRust);
        CreateCylinder(parent, "FastFood_Drink", position + new Vector3(0.55f, 0.2f, 0.03f), new Vector3(0.12f, 0.2f, 0.12f), teal);
    }

    private static void CreateText(Transform parent, string name, string text, Vector3 position, Quaternion rotation, float size, Material material)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, true);
        obj.transform.position = position;
        obj.transform.rotation = rotation;
        TextMesh textMesh = obj.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.fontSize = 64;
        textMesh.characterSize = size;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = material != null ? material.color : Color.white;
    }

    private static ParticleSystem CreateSnow(Transform parent)
    {
        GameObject obj = new GameObject("Atmosphere_Snowfall");
        obj.transform.SetParent(parent, true);
        obj.transform.position = new Vector3(0f, 9f, 0f);
        ParticleSystem particles = obj.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 12f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.065f);
        main.startColor = new Color(0.92f, 0.97f, 1f, 0.72f);
        main.maxParticles = 700;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = particles.emission;
        emission.rateOverTime = 26f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(48f, 0.5f, 48f);
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        // Unity requires X, Y and Z velocity curves to use the same MinMaxCurve mode.
        // Use TwoConstants on all axes, including Z (0..0).
        velocity.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
        velocity.y = new ParticleSystem.MinMaxCurve(-0.9f, -0.5f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.16f;
        noise.frequency = 0.18f;
        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return particles;
    }
}

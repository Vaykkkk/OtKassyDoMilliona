using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class OtKassyProjectBuilder
{
    private const string Root = "Assets/_Project";
    private const string ScenesFolder = Root + "/Scenes";
    private const string MaterialsFolder = Root + "/Materials/Prototype";
    private const string MainMenuPath = ScenesFolder + "/MainMenu.unity";
    private const string ApartmentPath = ScenesFolder + "/Apartment.unity";
    private const string StreetPath = ScenesFolder + "/MoscowStreet.unity";
    private const string FastFoodPath = ScenesFolder + "/FastFood.unity";

    [MenuItem("Tools/От кассы до миллиона/Собрать полный игровой прототип")]
    public static void BuildPrototype()
    {
        bool confirmed = EditorUtility.DisplayDialog(
            "Сборка игрового прототипа",
            "Будут созданы четыре сцены: главное меню, квартира, улица Москвы и фастфуд. " +
            "Существующие сцены с такими именами будут скопированы в папку Backups. Продолжить?",
            "Собрать прототип", "Отмена");
        if (!confirmed) return;

        EnsureFolders();
        BackupSceneIfExists(MainMenuPath);
        BackupSceneIfExists(ApartmentPath);
        BackupSceneIfExists(StreetPath);
        BackupSceneIfExists(FastFoodPath);

        BuildMainMenu();
        BuildApartment();
        BuildStreet();
        BuildFastFood();
        ConfigureBuildScenes();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

        EditorUtility.DisplayDialog(
            "Прототип готов",
            "Созданы сцены MainMenu, Apartment, MoscowStreet и FastFood.\n\n" +
            "Запусти MainMenu кнопкой Play. Новая игра → персонаж → сложность → квартира.\n\n" +
            "Управление: WASD, мышь, Shift, E, Esc.",
            "Начать проверку");
    }

    private static void EnsureFolders()
    {
        Directory.CreateDirectory(ScenesFolder);
        Directory.CreateDirectory(MaterialsFolder);
        Directory.CreateDirectory(Root + "/Backups");
        Directory.CreateDirectory(Root + "/Scripts/World");
        Directory.CreateDirectory(Root + "/Scripts/Core");
        Directory.CreateDirectory(Root + "/Scripts/Player");
        Directory.CreateDirectory(Root + "/Scripts/UI");
    }

    private static void BackupSceneIfExists(string assetPath)
    {
        if (!File.Exists(assetPath)) return;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        string backupPath = AssetDatabase.GenerateUniqueAssetPath(Root + "/Backups/" + name + "_before_v2.unity");
        if (AssetDatabase.CopyAsset(assetPath, backupPath))
            Debug.Log("[OtKassy] Резервная копия: " + backupPath);
    }

    private static void BuildMainMenu()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.43f);
        CreateCamera(new Vector3(0f, 1.5f, -8f), Quaternion.identity, 65f);
        CreateDirectionalLight(new Color(1f, 0.88f, 0.72f), 1.15f, Quaternion.Euler(35f, -25f, 0f));
        new GameObject("MainMenuController").AddComponent<MainMenuController>();
        SaveScene(MainMenuPath);
    }

    private static void BuildApartment()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.53f, 0.52f, 0.49f);
        RenderSettings.fog = false;

        Material floor = CreateMaterial("Apartment_Floor", new Color(0.33f, 0.22f, 0.15f));
        Material wall = CreateMaterial("Apartment_Walls", new Color(0.76f, 0.72f, 0.65f));
        Material dark = CreateMaterial("Apartment_DarkWood", new Color(0.18f, 0.13f, 0.10f));
        Material fabric = CreateMaterial("Apartment_Fabric", new Color(0.34f, 0.43f, 0.54f));
        Material white = CreateMaterial("Apartment_White", new Color(0.82f, 0.84f, 0.83f));
        Material accent = CreateMaterial("Apartment_Accent", new Color(0.70f, 0.31f, 0.16f));
        Material glass = CreateMaterial("Apartment_Glass", new Color(0.20f, 0.42f, 0.55f));

        CreateBox("Floor", new Vector3(0f, -0.15f, 0f), new Vector3(10f, 0.3f, 10f), floor);
        CreateBox("Ceiling", new Vector3(0f, 3.2f, 0f), new Vector3(10f, 0.15f, 10f), wall);
        CreateBox("BackWall", new Vector3(0f, 1.5f, 5f), new Vector3(10f, 3f, 0.2f), wall);
        CreateBox("LeftWall", new Vector3(-5f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), wall);
        CreateBox("RightWall", new Vector3(5f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), wall);
        CreateBox("FrontWallLeft", new Vector3(-3.3f, 1.5f, -5f), new Vector3(3.2f, 3f, 0.2f), wall);
        CreateBox("FrontWallRight", new Vector3(3.3f, 1.5f, -5f), new Vector3(3.2f, 3f, 0.2f), wall);
        CreateBox("FrontWallAboveDoor", new Vector3(0f, 2.55f, -5f), new Vector3(3.4f, 0.9f, 0.2f), wall);

        // Window and radiator.
        CreateBox("WindowGlass", new Vector3(-0.2f, 1.95f, 4.86f), new Vector3(2.4f, 1.25f, 0.04f), glass);
        CreateBox("WindowFrameTop", new Vector3(-0.2f, 2.62f, 4.79f), new Vector3(2.55f, 0.08f, 0.12f), white);
        CreateBox("WindowFrameBottom", new Vector3(-0.2f, 1.28f, 4.79f), new Vector3(2.55f, 0.08f, 0.12f), white);
        CreateBox("Radiator", new Vector3(-0.2f, 0.38f, 4.72f), new Vector3(1.7f, 0.48f, 0.22f), white);

        // Bed: the mattress itself is interactable.
        CreateBox("BedFrame", new Vector3(-3.1f, 0.26f, 1.65f), new Vector3(2.5f, 0.35f, 1.5f), dark);
        GameObject bed = CreateBox("BedMattress", new Vector3(-3.1f, 0.51f, 1.65f), new Vector3(2.42f, 0.18f, 1.42f), fabric);
        AddInteractable(bed, WorldInteractionKind.Bed, "Лечь спать");
        CreateBox("BedPillow", new Vector3(-3.1f, 0.65f, 2.15f), new Vector3(0.8f, 0.12f, 0.45f), white);

        // Desk and phone.
        CreateBox("DeskTop", new Vector3(2.65f, 0.9f, 1.75f), new Vector3(1.8f, 0.12f, 0.9f), dark);
        CreateBox("DeskLegA", new Vector3(1.9f, 0.43f, 1.42f), new Vector3(0.12f, 0.86f, 0.12f), dark);
        CreateBox("DeskLegB", new Vector3(3.4f, 0.43f, 1.42f), new Vector3(0.12f, 0.86f, 0.12f), dark);
        CreateBox("DeskLegC", new Vector3(1.9f, 0.43f, 2.08f), new Vector3(0.12f, 0.86f, 0.12f), dark);
        CreateBox("DeskLegD", new Vector3(3.4f, 0.43f, 2.08f), new Vector3(0.12f, 0.86f, 0.12f), dark);
        GameObject phone = CreateBox("Phone", new Vector3(2.55f, 1.02f, 1.72f), new Vector3(0.16f, 0.035f, 0.28f), accent);
        AddInteractable(phone, WorldInteractionKind.Phone, "Открыть телефон");
        CreateBox("ChairSeat", new Vector3(2.65f, 0.48f, 0.45f), new Vector3(0.65f, 0.12f, 0.62f), fabric);
        CreateBox("ChairBack", new Vector3(2.65f, 0.92f, 0.16f), new Vector3(0.65f, 0.82f, 0.12f), fabric);

        // Kitchen and fridge.
        CreateBox("KitchenCabinet", new Vector3(3.8f, 0.48f, -2.55f), new Vector3(1.3f, 0.95f, 0.85f), dark);
        CreateBox("KitchenTop", new Vector3(3.8f, 1.0f, -2.55f), new Vector3(1.38f, 0.1f, 0.9f), white);
        GameObject fridge = CreateBox("Fridge", new Vector3(2.25f, 1.05f, -3.2f), new Vector3(0.9f, 2.1f, 0.85f), white);
        AddInteractable(fridge, WorldInteractionKind.Fridge, "Открыть холодильник");
        CreateBox("FridgeHandle", new Vector3(1.78f, 1.1f, -2.75f), new Vector3(0.04f, 0.65f, 0.05f), dark);

        // Bathroom and shower.
        CreateBox("BathroomDivider", new Vector3(-2.2f, 1.45f, -2.85f), new Vector3(0.15f, 2.9f, 4.1f), wall);
        GameObject shower = CreateBox("Shower", new Vector3(-3.7f, 1.0f, -3.25f), new Vector3(1.1f, 1.9f, 1.1f), glass);
        AddInteractable(shower, WorldInteractionKind.Shower, "Принять душ");
        CreateBox("BathroomSink", new Vector3(-3.7f, 0.85f, -1.65f), new Vector3(0.85f, 0.18f, 0.55f), white);

        // Pet bowl and interaction stand.
        CreateBox("PetCornerMat", new Vector3(0.0f, 0.03f, 2.65f), new Vector3(1.1f, 0.06f, 0.9f), fabric);
        GameObject petPoint = CreateCylinder("PetCarePoint", new Vector3(0f, 0.22f, 2.65f), new Vector3(0.36f, 0.22f, 0.36f), accent);
        AddInteractable(petPoint, WorldInteractionKind.Pet, "Уход за питомцем");
        GameObject petVisual = new GameObject("PetVisual_Blockout");
        petVisual.transform.position = new Vector3(0f, 0f, 2.65f);
        petVisual.AddComponent<PetVisualController>();
        GameObject door = CreateBox("ApartmentExit", new Vector3(0f, 1.05f, -4.85f), new Vector3(1.3f, 2.1f, 0.12f), dark);
        AddInteractable(door, WorldInteractionKind.ApartmentDoor, "Выйти на улицу");
        GameObject delivery = CreateBox("DeliveryPackage", new Vector3(0.95f, 0.25f, -4.45f), new Vector3(0.45f, 0.45f, 0.45f), accent);
        AddInteractable(delivery, WorldInteractionKind.DeliveryBox, "Забрать доставку");

        CreateDirectionalLight(new Color(1f, 0.84f, 0.67f), 1.05f, Quaternion.Euler(50f, -30f, 0f));
        CreatePointLight("RoomLight", new Vector3(0f, 2.7f, 0.2f), new Color(1f, 0.82f, 0.62f), 2.1f, 10f);
        CreatePlayer(new Vector3(0f, 0.1f, -2.25f), Quaternion.identity);
        new GameObject("PrototypeGameManager").AddComponent<PrototypeGameManager>();
        SaveScene(ApartmentPath);
    }

    private static void BuildStreet()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.48f, 0.5f, 0.54f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.57f, 0.61f, 0.66f);
        RenderSettings.fogDensity = 0.006f;

        Material asphalt = CreateMaterial("Street_Asphalt", new Color(0.16f, 0.18f, 0.2f));
        Material sidewalk = CreateMaterial("Street_Sidewalk", new Color(0.46f, 0.46f, 0.44f));
        Material buildingA = CreateMaterial("Street_BuildingA", new Color(0.55f, 0.48f, 0.4f));
        Material buildingB = CreateMaterial("Street_BuildingB", new Color(0.40f, 0.48f, 0.54f));
        Material red = CreateMaterial("Street_FastFood", new Color(0.68f, 0.22f, 0.12f));
        Material green = CreateMaterial("Street_Shop", new Color(0.22f, 0.43f, 0.3f));
        Material white = CreateMaterial("Street_White", new Color(0.86f, 0.84f, 0.76f));

        CreateBox("Ground", new Vector3(0f, -0.2f, 0f), new Vector3(60f, 0.4f, 60f), sidewalk);
        CreateBox("Road", new Vector3(0f, 0.015f, 0f), new Vector3(12f, 0.04f, 60f), asphalt);
        for (int i = -2; i <= 2; i++)
            CreateBox("RoadMark_" + i, new Vector3(0f, 0.045f, i * 10f), new Vector3(0.18f, 0.03f, 3f), white);

        // Distant city blocks are visual blockout only.
        CreateBox("ApartmentBlock", new Vector3(-15f, 7f, 5f), new Vector3(10f, 14f, 18f), buildingA);
        CreateBox("OfficeBlock", new Vector3(16f, 6f, 10f), new Vector3(12f, 12f, 18f), buildingB);
        CreateBox("FarBuildingA", new Vector3(-16f, 5f, -18f), new Vector3(11f, 10f, 14f), buildingB);
        CreateBox("FarBuildingB", new Vector3(17f, 8f, -18f), new Vector3(12f, 16f, 14f), buildingA);

        // Apartment entrance at the left side.
        CreateBox("HomeBuildingFront", new Vector3(-10f, 2.3f, -3f), new Vector3(7f, 4.6f, 1f), buildingA);
        GameObject homeDoor = CreateBox("HomeDoor", new Vector3(-10f, 1.05f, -2.35f), new Vector3(1.35f, 2.1f, 0.16f), red);
        AddInteractable(homeDoor, WorldInteractionKind.StreetHome, "Вернуться домой");
        CreateWorldLabel("ДОМ", new Vector3(-10f, 4.9f, -2.1f), Quaternion.identity, white);

        // Fast food front.
        CreateBox("FastFoodBuilding", new Vector3(10f, 2.4f, 4f), new Vector3(8f, 4.8f, 7f), red);
        GameObject fastDoor = CreateBox("FastFoodDoor", new Vector3(10f, 1.05f, 0.25f), new Vector3(1.5f, 2.1f, 0.18f), white);
        AddInteractable(fastDoor, WorldInteractionKind.StreetFastFood, "Войти в фастфуд — работа кассиром");
        CreateWorldLabel("ФАСТФУД", new Vector3(10f, 4.9f, -0.15f), Quaternion.Euler(0f, 180f, 0f), white);

        // Pet shop.
        CreateBox("PetShopBuilding", new Vector3(-8f, 2.1f, 17f), new Vector3(8f, 4.2f, 6f), green);
        GameObject petDoor = CreateBox("PetShopDoor", new Vector3(-8f, 1.0f, 13.8f), new Vector3(1.4f, 2f, 0.18f), white);
        AddInteractable(petDoor, WorldInteractionKind.StreetPetShop, "Зайти в зоомагазин");
        CreateWorldLabel("ЗООМАГАЗИН", new Vector3(-8f, 4.4f, 13.55f), Quaternion.Euler(0f, 180f, 0f), white);

        // Grocery shop.
        CreateBox("GroceryBuilding", new Vector3(9f, 2.0f, -16f), new Vector3(8f, 4f, 7f), buildingB);
        GameObject groceryDoor = CreateBox("GroceryDoor", new Vector3(9f, 1.0f, -12.3f), new Vector3(1.4f, 2f, 0.18f), white);
        AddInteractable(groceryDoor, WorldInteractionKind.StreetGrocery, "Зайти в продуктовый магазин");
        CreateWorldLabel("ПРОДУКТЫ", new Vector3(9f, 4.4f, -12.05f), Quaternion.identity, white);

        CreateDirectionalLight(new Color(1f, 0.91f, 0.78f), 1.15f, Quaternion.Euler(45f, -25f, 0f));
        CreatePlayer(new Vector3(0f, 0.1f, 0f), Quaternion.Euler(0f, 20f, 0f));
        new GameObject("PrototypeGameManager").AddComponent<PrototypeGameManager>();
        SaveScene(StreetPath);
    }

    private static void BuildFastFood()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.46f, 0.45f, 0.43f);

        Material floor = CreateMaterial("FastFood_Floor", new Color(0.34f, 0.31f, 0.27f));
        Material wall = CreateMaterial("FastFood_Wall", new Color(0.72f, 0.69f, 0.63f));
        Material counter = CreateMaterial("FastFood_Counter", new Color(0.24f, 0.18f, 0.15f));
        Material red = CreateMaterial("FastFood_Red", new Color(0.72f, 0.24f, 0.13f));
        Material metal = CreateMaterial("FastFood_Metal", new Color(0.52f, 0.56f, 0.58f));
        Material white = CreateMaterial("FastFood_White", new Color(0.88f, 0.87f, 0.82f));

        CreateBox("Floor", new Vector3(0f, -0.15f, 0f), new Vector3(15f, 0.3f, 14f), floor);
        CreateBox("BackWall", new Vector3(0f, 2f, 7f), new Vector3(15f, 4f, 0.2f), wall);
        CreateBox("LeftWall", new Vector3(-7.5f, 2f, 0f), new Vector3(0.2f, 4f, 14f), wall);
        CreateBox("RightWall", new Vector3(7.5f, 2f, 0f), new Vector3(0.2f, 4f, 14f), wall);
        CreateBox("FrontWallLeft", new Vector3(-5f, 2f, -7f), new Vector3(5f, 4f, 0.2f), wall);
        CreateBox("FrontWallRight", new Vector3(5f, 2f, -7f), new Vector3(5f, 4f, 0.2f), wall);

        CreateBox("CounterBase", new Vector3(0f, 0.55f, 2.2f), new Vector3(7f, 1.1f, 1.0f), counter);
        CreateBox("CounterTop", new Vector3(0f, 1.15f, 2.2f), new Vector3(7.2f, 0.15f, 1.1f), metal);
        GameObject register = CreateBox("CashRegister", new Vector3(0f, 1.45f, 1.95f), new Vector3(0.75f, 0.45f, 0.55f), red);
        AddInteractable(register, WorldInteractionKind.CashRegister, "Начать смену / обслужить покупателя");
        GameObject registerScreen = CreateBox("RegisterScreen", new Vector3(0f, 1.72f, 2.05f), new Vector3(0.55f, 0.28f, 0.08f), white);
        AddInteractable(registerScreen, WorldInteractionKind.CashRegister, "Начать смену / обслужить покупателя");
        CreateWorldLabel("КАССА", new Vector3(0f, 2.45f, 2.6f), Quaternion.identity, white);

        // A simple customer stand-in behind the counter.
        GameObject customer = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        customer.name = "Customer_Blockout";
        customer.transform.position = new Vector3(0f, 1f, 4.2f);
        customer.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
        customer.GetComponent<Renderer>().sharedMaterial = red;
        CreateBox("MenuBoard", new Vector3(-4.3f, 2.5f, 6.7f), new Vector3(4f, 1.5f, 0.12f), counter);
        CreateBox("DrinkMachine", new Vector3(5.3f, 1.5f, 5.2f), new Vector3(1f, 3f, 1.1f), metal);
        GameObject exit = CreateBox("FastFoodExit", new Vector3(0f, 1.05f, -6.75f), new Vector3(1.4f, 2.1f, 0.14f), red);
        AddInteractable(exit, WorldInteractionKind.FastFoodExit, "Выйти на улицу");

        CreateDirectionalLight(new Color(1f, 0.9f, 0.78f), 1.0f, Quaternion.Euler(45f, -30f, 0f));
        CreatePointLight("CeilingLight", new Vector3(0f, 3.2f, 0f), new Color(1f, 0.91f, 0.78f), 2.0f, 16f);
        CreatePlayer(new Vector3(0f, 0.1f, -4.4f), Quaternion.identity);
        new GameObject("PrototypeGameManager").AddComponent<PrototypeGameManager>();
        SaveScene(FastFoodPath);
    }

    private static void CreatePlayer(Vector3 position, Quaternion rotation)
    {
        GameObject player = new GameObject("Player");
        player.transform.position = position;
        player.transform.rotation = rotation;
        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.32f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.stepOffset = 0.3f;
        controller.slopeLimit = 45f;
        player.AddComponent<FirstPersonPlayerController>();

        GameObject cameraObject = new GameObject("PlayerCamera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform);
        cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        cameraObject.transform.localRotation = Quaternion.identity;
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 75f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 250f;
        cameraObject.AddComponent<AudioListener>();
    }

    private static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.position = position;
        obj.transform.localScale = scale;
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        return obj;
    }

    private static GameObject CreateCylinder(string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.position = position;
        obj.transform.localScale = scale;
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        return obj;
    }

    private static void AddInteractable(GameObject obj, WorldInteractionKind kind, string displayName)
    {
        WorldInteractable interactable = obj.AddComponent<WorldInteractable>();
        interactable.kind = kind;
        interactable.displayName = displayName;
    }

    private static void CreateWorldLabel(string text, Vector3 position, Quaternion rotation, Material unusedMaterial)
    {
        GameObject labelObject = new GameObject("Sign_" + text);
        labelObject.transform.position = position;
        labelObject.transform.rotation = rotation;
        TextMesh textMesh = labelObject.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.fontSize = 64;
        textMesh.characterSize = 0.12f;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = Color.white;
    }

    private static void CreateCamera(Vector3 position, Quaternion rotation, float fieldOfView)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = position;
        cameraObject.transform.rotation = rotation;
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = fieldOfView;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.025f, 0.035f, 0.05f);
        cameraObject.AddComponent<AudioListener>();
    }

    private static void CreateDirectionalLight(Color color, float intensity, Quaternion rotation)
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.shadows = LightShadows.Soft;
        lightObject.transform.rotation = rotation;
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

    private static Material CreateMaterial(string materialName, Color color)
    {
        string path = MaterialsFolder + "/" + materialName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                Debug.LogError("[OtKassy] Не найден Shader для материала " + materialName);
                return null;
            }
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void SaveScene(string path)
    {
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
        Debug.Log("[OtKassy] Создана сцена: " + path);
    }

    private static void ConfigureBuildScenes()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MainMenuPath, true),
            new EditorBuildSettingsScene(ApartmentPath, true),
            new EditorBuildSettingsScene(StreetPath, true),
            new EditorBuildSettingsScene(FastFoodPath, true)
        };

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path != MainMenuPath && existing.path != ApartmentPath &&
                existing.path != StreetPath && existing.path != FastFoodPath)
                scenes.Add(existing);
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

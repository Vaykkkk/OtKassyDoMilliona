using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PrototypeGameManager : MonoBehaviour
{
    private enum Panel
    {
        None, Sleep, Food, Shower, Phone, TikTok, Delivery, PetShop, Grocery, PetCare, Work, DeliveryPickup, External
    }

    private struct Product
    {
        public string name;
        public int price;
        public Product(string productName, int productPrice) { name = productName; price = productPrice; }
    }

    private static readonly Product[] MenuProducts =
    {
        new Product("Бургер", 250),
        new Product("Картошка фри", 120),
        new Product("Кола", 100),
        new Product("Наггетсы", 180),
        new Product("Мороженое", 90),
        new Product("Комбо", 420)
    };

    private GameSaveData data;
    private Panel panel = Panel.None;
    private string statusMessage = "";
    private float minuteTimer;
    private float saveTimer;
    private Vector2 panelScroll;
    private WorldInteractable deliveryObject;
    private FirstPersonPlayerController playerController;
    private CourierSideJobSystem courierJobs;
    private PetVisualController petVisualController;
    private string cashChangeInput = "";
    private bool shiftActive;
    private bool shiftFinished;
    private bool paymentStage;
    private bool paymentByCard;
    private bool aggressiveCustomer;
    private int ordersCompleted;
    private int orderTotal;
    private int cashGiven;
    private int[] orderCounts = new int[6];
    private int[] cartCounts = new int[6];
    private string workMessage = "";
    private string publishedVideoMessage = "";
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle sectionStyle;
    private GUIStyle bodyStyle;
    private GUIStyle mutedStyle;
    private GUIStyle buttonStyle;
    private GUIStyle accentStyle;
    private GUIStyle fieldStyle;
    private GUIStyle hudNameStyle;
    private GUIStyle hudCashStyle;
    private GUIStyle hudMetaStyle;
    private GUIStyle meterStyle;
    private Texture2D panelTexture;
    private Texture2D buttonTexture;
    private Texture2D accentTexture;
    private Texture2D hoverTexture;
    private Texture2D meterBackTexture;
    private Texture2D shadeTexture;
    private bool stylesReady;

    public bool HasOpenPanel { get { return panel != Panel.None; } }

    private void Start()
    {
        data = GameSession.GetData();
        if (data == null)
        {
            data = new GameSaveData();
            GameSession.SetData(data);
        }
        data.currentScene = SceneManager.GetActiveScene().name;
        playerController = FindAnyObjectByType<FirstPersonPlayerController>();
        courierJobs = FindAnyObjectByType<CourierSideJobSystem>();
        petVisualController = FindAnyObjectByType<PetVisualController>();
        string activeScene = SceneManager.GetActiveScene().name;
        if (activeScene == "Apartment") statusMessage = "Квартира: осмотрись, найди дверь и взаимодействуй клавишей E.";
        else if (activeScene == "MoscowStreet") statusMessage = "Москва: найди фастфуд, зоомагазин или продуктовый магазин.";
        else if (activeScene == "FastFood") statusMessage = "Фастфуд: подойди к кассе и нажми E, чтобы начать смену.";
        if (string.IsNullOrEmpty(data.lastSaveUtc)) GameSession.Save();
        WorldInteractable[] interactables = FindObjectsByType<WorldInteractable>(FindObjectsSortMode.None);
        for (int i = 0; i < interactables.Length; i++)
        {
            if (interactables[i].kind == WorldInteractionKind.DeliveryBox)
            {
                deliveryObject = interactables[i];
                deliveryObject.gameObject.SetActive(data.deliveryPending && data.deliveryReady);
                break;
            }
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (data == null) return;

        minuteTimer += Time.deltaTime;
        if (minuteTimer >= 1f)
        {
            int minutes = Mathf.FloorToInt(minuteTimer) * 2;
            minuteTimer -= Mathf.Floor(minuteTimer);
            AdvanceMinutes(minutes);
        }

        saveTimer += Time.deltaTime;
        if (saveTimer >= 20f)
        {
            saveTimer = 0f;
            CapturePlayerState();
            GameSession.Save();
        }
    }

    public void Interact(WorldInteractable target)
    {
        if (target == null || data == null) return;

        if (courierJobs == null)
            courierJobs = FindAnyObjectByType<CourierSideJobSystem>();
        if (courierJobs != null && courierJobs.TryHandle(target)) return;

        switch (target.kind)
        {
            case WorldInteractionKind.ApartmentDoor:
                TravelTo("MoscowStreet");
                break;
            case WorldInteractionKind.StreetHome:
                TravelTo("Apartment");
                break;
            case WorldInteractionKind.StreetFastFood:
                if (shiftActive) { OpenPanel(Panel.Work); workMessage = "Смена ещё не закончена. Вернись к кассе."; }
                else TravelTo("FastFood");
                break;
            case WorldInteractionKind.StreetPetShop:
                OpenPanel(Panel.PetShop);
                break;
            case WorldInteractionKind.StreetGrocery:
                OpenPanel(Panel.Grocery);
                break;
            case WorldInteractionKind.FastFoodExit:
                if (shiftActive)
                {
                    OpenPanel(Panel.Work);
                    workMessage = "Сначала закончи смену. После пяти заказов можно идти домой.";
                }
                else TravelTo("MoscowStreet");
                break;
            case WorldInteractionKind.Bed:
                OpenPanel(Panel.Sleep);
                break;
            case WorldInteractionKind.Fridge:
                OpenPanel(Panel.Food);
                break;
            case WorldInteractionKind.Shower:
                OpenPanel(Panel.Shower);
                break;
            case WorldInteractionKind.Phone:
                OpenPanel(Panel.Phone);
                break;
            case WorldInteractionKind.Pet:
                OpenPanel(Panel.PetCare);
                break;
            case WorldInteractionKind.DeliveryBox:
                OpenPanel(Panel.DeliveryPickup);
                break;
            case WorldInteractionKind.CashRegister:
                OpenPanel(Panel.Work);
                break;
        }
    }

    public void SetExternalPanel(bool opened)
    {
        panel = opened ? Panel.External : Panel.None;
        Cursor.lockState = opened ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = opened;
        if (!opened)
        {
            CapturePlayerState();
            GameSession.Save();
        }
    }

    public void ClosePanel()
    {
        if (panel == Panel.External)
        {
            if (courierJobs == null)
                courierJobs = FindAnyObjectByType<CourierSideJobSystem>();
            if (courierJobs != null) courierJobs.CloseFromGameManager();
        }
        panel = Panel.None;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        CapturePlayerState();
        GameSession.Save();
    }

    private void OnApplicationQuit()
    {
        CapturePlayerState();
        GameSession.Save();
    }

    private void CapturePlayerState()
    {
        if (data == null) return;
        if (playerController == null)
            playerController = FindAnyObjectByType<FirstPersonPlayerController>();
        if (playerController == null) return;
        Vector3 position = playerController.transform.position;
        data.currentScene = SceneManager.GetActiveScene().name;
        data.playerPositionX = position.x;
        data.playerPositionY = position.y;
        data.playerPositionZ = position.z;
        data.playerYaw = playerController.transform.eulerAngles.y;
        data.hasPlayerPosition = true;
    }

    private void OpenPanel(Panel next)
    {
        panel = next;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void TravelTo(string sceneName)
    {
        data.currentScene = sceneName;
        data.hasPlayerPosition = false;
        GameSession.Save();
        SceneManager.LoadScene(sceneName);
    }

    private float DifficultyMultiplier()
    {
        if (data.difficulty == "Хардкор") return 1.35f;
        return 1.15f;
    }

    private void AdvanceMinutes(int minutes)
    {
        if (minutes <= 0) return;

        if (courierJobs == null)
            courierJobs = FindAnyObjectByType<CourierSideJobSystem>();
        if (courierJobs != null) courierJobs.OnGameMinutesAdvanced(minutes);

        data.minuteOfDay += minutes;
        while (data.minuteOfDay >= 1440)
        {
            data.minuteOfDay -= 1440;
            data.day++;
        }

        float amount = minutes * DifficultyMultiplier();
        data.energy = Mathf.Clamp(data.energy - amount * 0.018f, 0f, 100f);
        data.hunger = Mathf.Clamp(data.hunger + amount * 0.045f, 0f, 100f);
        data.thirst = Mathf.Clamp(data.thirst + amount * 0.055f, 0f, 100f);
        data.hygiene = Mathf.Clamp(data.hygiene - amount * 0.016f, 0f, 100f);
        if (data.hunger > 80f || data.thirst > 85f || data.energy < 15f)
        {
            data.mood = Mathf.Clamp(data.mood - amount * 0.015f, 0f, 100f);
            data.stress = Mathf.Clamp(data.stress + amount * 0.01f, 0f, 100f);
        }
        else
        {
            data.stress = Mathf.Clamp(data.stress - amount * 0.003f, 0f, 100f);
        }

        if (data.petOwned)
        {
            data.petHunger = Mathf.Clamp(data.petHunger + amount * 0.035f, 0f, 100f);
            if (data.petHunger > 80f)
                data.petMood = Mathf.Clamp(data.petMood - amount * 0.03f, 0f, 100f);
        }

        if (data.deliveryPending && !data.deliveryReady)
        {
            data.deliveryMinutesRemaining -= minutes;
            if (data.deliveryMinutesRemaining <= 0)
            {
                data.deliveryMinutesRemaining = 0;
                data.deliveryReady = true;
                statusMessage = "Курьер приехал. Заказ ждёт у двери квартиры.";
                if (deliveryObject != null && SceneManager.GetActiveScene().name == "Apartment")
                    deliveryObject.gameObject.SetActive(true);
            }
        }

        if (data.health < 25f && data.energy < 10f)
            data.health = Mathf.Clamp(data.health - amount * 0.002f, 1f, 100f);
    }

    private string ClockText()
    {
        return string.Format("{0:00}:{1:00}", data.minuteOfDay / 60, data.minuteOfDay % 60);
    }

    private void EnsureStyles()
    {
        if (stylesReady) return;

        panelTexture = MakeTexture(new Color(0.035f, 0.075f, 0.12f, 0.96f));
        buttonTexture = MakeTexture(new Color(0.12f, 0.22f, 0.29f, 1f));
        accentTexture = MakeTexture(new Color(0.91f, 0.67f, 0.34f, 1f));
        hoverTexture = MakeTexture(new Color(0.22f, 0.34f, 0.40f, 1f));
        meterBackTexture = MakeTexture(new Color(0.16f, 0.24f, 0.29f, 1f));
        shadeTexture = MakeTexture(new Color(0.01f, 0.025f, 0.04f, 0.48f));

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = panelTexture;
        panelStyle.border = new RectOffset(14, 14, 14, 14);
        panelStyle.padding = new RectOffset(20, 20, 16, 16);

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 25;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = new Color(0.97f, 0.98f, 0.98f);
        titleStyle.alignment = TextAnchor.MiddleLeft;
        titleStyle.wordWrap = true;

        sectionStyle = new GUIStyle(GUI.skin.label);
        sectionStyle.fontSize = 17;
        sectionStyle.fontStyle = FontStyle.Bold;
        sectionStyle.normal.textColor = new Color(0.91f, 0.72f, 0.43f);
        sectionStyle.wordWrap = true;

        bodyStyle = new GUIStyle(GUI.skin.label);
        bodyStyle.fontSize = 14;
        bodyStyle.wordWrap = true;
        bodyStyle.normal.textColor = new Color(0.90f, 0.94f, 0.95f);

        mutedStyle = new GUIStyle(GUI.skin.label);
        mutedStyle.fontSize = 12;
        mutedStyle.wordWrap = true;
        mutedStyle.normal.textColor = new Color(0.64f, 0.76f, 0.80f);

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 14;
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.normal.background = buttonTexture;
        buttonStyle.hover.background = hoverTexture;
        buttonStyle.active.background = hoverTexture;
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.hover.textColor = Color.white;
        buttonStyle.padding = new RectOffset(12, 12, 8, 8);
        buttonStyle.margin = new RectOffset(0, 0, 4, 4);

        accentStyle = new GUIStyle(buttonStyle);
        accentStyle.normal.background = accentTexture;
        accentStyle.hover.background = hoverTexture;
        accentStyle.normal.textColor = new Color(0.10f, 0.13f, 0.15f);
        accentStyle.hover.textColor = Color.white;

        fieldStyle = new GUIStyle(GUI.skin.textField);
        fieldStyle.fontSize = 16;
        fieldStyle.padding = new RectOffset(10, 10, 7, 7);
        fieldStyle.normal.background = buttonTexture;
        fieldStyle.normal.textColor = Color.white;
        fieldStyle.focused.textColor = Color.white;

        hudNameStyle = new GUIStyle(GUI.skin.label);
        hudNameStyle.fontSize = 15;
        hudNameStyle.fontStyle = FontStyle.Bold;
        hudNameStyle.normal.textColor = Color.white;

        hudCashStyle = new GUIStyle(GUI.skin.label);
        hudCashStyle.fontSize = 23;
        hudCashStyle.fontStyle = FontStyle.Bold;
        hudCashStyle.normal.textColor = new Color(0.96f, 0.76f, 0.46f);

        hudMetaStyle = new GUIStyle(GUI.skin.label);
        hudMetaStyle.fontSize = 11;
        hudMetaStyle.normal.textColor = new Color(0.66f, 0.78f, 0.82f);

        meterStyle = new GUIStyle(GUI.skin.label);
        meterStyle.fontSize = 11;
        meterStyle.normal.textColor = new Color(0.85f, 0.91f, 0.93f);

        stylesReady = true;
    }

    private Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private void OnDestroy()
    {
        if (panelTexture != null) Destroy(panelTexture);
        if (buttonTexture != null) Destroy(buttonTexture);
        if (accentTexture != null) Destroy(accentTexture);
        if (hoverTexture != null) Destroy(hoverTexture);
        if (meterBackTexture != null) Destroy(meterBackTexture);
        if (shadeTexture != null) Destroy(shadeTexture);
    }

    private void OnGUI()
    {
        if (data == null) return;
        EnsureStyles();
        DrawHud();

        if (panel == Panel.None)
        {
            if (playerController == null)
                playerController = FindAnyObjectByType<FirstPersonPlayerController>();
            string prompt = playerController != null ? playerController.GetTargetPrompt() : "";
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.DrawTexture(new Rect(cx - 1f, cy - 7f, 2f, 14f), hoverTexture);
            GUI.DrawTexture(new Rect(cx - 7f, cy - 1f, 14f, 2f), hoverTexture);
            if (!string.IsNullOrEmpty(prompt))
            {
                Rect promptRect = new Rect(cx - 190f, Screen.height - 92f, 380f, 42f);
                GUI.Box(promptRect, prompt, panelStyle);
            }
            GUI.Label(new Rect(16f, Screen.height - 34f, 560f, 22f), "WASD — движение   Shift — бег   E — взаимодействие   Esc — меню/курсор", mutedStyle);
            if (!string.IsNullOrEmpty(statusMessage))
            {
                GUI.Label(new Rect(cx - 250f, 22f, 500f, 30f), statusMessage, mutedStyle);
            }
            return;
        }

        if (panel == Panel.External) return;

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), shadeTexture);
        float width = Mathf.Min(820f, Screen.width - 30f);
        float height = Mathf.Min(660f, Screen.height - 30f);
        Rect rect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        GUI.Box(rect, GUIContent.none, panelStyle);
        GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, 4f), accentTexture);
        GUILayout.BeginArea(new Rect(rect.x + 26f, rect.y + 22f, rect.width - 52f, rect.height - 44f));
        panelScroll = GUILayout.BeginScrollView(panelScroll);
        switch (panel)
        {
            case Panel.Sleep: DrawSleepPanel(); break;
            case Panel.Food: DrawFoodPanel(); break;
            case Panel.Shower: DrawShowerPanel(); break;
            case Panel.Phone: DrawPhonePanel(); break;
            case Panel.TikTok: DrawTikTokPanel(); break;
            case Panel.Delivery: DrawDeliveryPanel(); break;
            case Panel.PetShop: DrawPetShopPanel(); break;
            case Panel.Grocery: DrawGroceryPanel(); break;
            case Panel.PetCare: DrawPetCarePanel(); break;
            case Panel.Work: DrawWorkPanel(); break;
            case Panel.DeliveryPickup: DrawDeliveryPickupPanel(); break;
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void DrawHud()
    {
        float x = 18f;
        float y = 18f;
        float width = 286f;
        float height = 190f;
        Rect rect = new Rect(x, y, width, height);
        GUI.Box(rect, GUIContent.none, panelStyle);
        GUI.DrawTexture(new Rect(x + 1f, y + 1f, width - 2f, 3f), accentTexture);

        GUI.Label(new Rect(x + 16f, y + 12f, width - 32f, 22f), data.playerName.ToUpperInvariant(), hudNameStyle);
        GUI.Label(new Rect(x + 16f, y + 34f, width - 32f, 30f), data.money.ToString("N0") + " ₽", hudCashStyle);
        GUI.Label(new Rect(x + 16f, y + 65f, width - 32f, 18f), "ДЕНЬ " + data.day + "   •   " + ClockText() + "   •   " + data.difficulty.ToUpperInvariant(), hudMetaStyle);
        GUI.DrawTexture(new Rect(x + 16f, y + 88f, width - 32f, 1f), meterBackTexture);

        DrawHudMeter(x + 16f, y + 99f, width - 32f, "ЗДОРОВЬЕ", data.health, new Color(0.56f, 0.76f, 0.66f));
        DrawHudMeter(x + 16f, y + 121f, width - 32f, "ЭНЕРГИЯ", data.energy, new Color(0.91f, 0.70f, 0.39f));
        DrawHudMeter(x + 16f, y + 143f, width - 32f, "СЫТОСТЬ", 100f - data.hunger, new Color(0.66f, 0.79f, 0.85f));
        GUI.Label(new Rect(x + 16f, y + 166f, width - 32f, 17f), "ЖАЖДА " + Mathf.RoundToInt(data.thirst) + "   •   СТРЕСС " + Mathf.RoundToInt(data.stress) + "   •   " + data.followers.ToString("N0") + " ПОДП.", hudMetaStyle);
    }

    private void DrawHudMeter(float x, float y, float width, string label, float value, Color fill)
    {
        GUI.Label(new Rect(x, y, 95f, 16f), label, meterStyle);
        GUI.Label(new Rect(x + width - 40f, y, 40f, 16f), Mathf.RoundToInt(value) + "%", meterStyle);
        Rect back = new Rect(x, y + 15f, width, 5f);
        GUI.DrawTexture(back, meterBackTexture);
        Rect front = new Rect(back.x, back.y, back.width * Mathf.Clamp01(value / 100f), back.height);
        Color previous = GUI.color;
        GUI.color = fill;
        GUI.DrawTexture(front, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void DrawHeader(string title, string subtitle)
    {
        GUILayout.Label(title, titleStyle, GUILayout.Height(42f));
        GUILayout.Label(subtitle, mutedStyle, GUILayout.MinHeight(28f));
        GUILayout.Space(8f);
    }

    private bool ActionButton(string text, bool accent = false)
    {
        return GUILayout.Button(text, accent ? accentStyle : buttonStyle, GUILayout.Height(40f));
    }

    private void DrawCloseButton()
    {
        GUILayout.Space(10f);
        if (ActionButton("ЗАКРЫТЬ / ESC")) ClosePanel();
    }

    private void DrawSleepPanel()
    {
        DrawHeader("СОН", "Выбери продолжительность. Результат зависит от недосыпа, возраста и питомца.");
        GUILayout.Label("Накопленный недосып: " + data.sleepDebt.ToString("0.0") + " ч.", bodyStyle);
        for (int row = 0; row < 3; row++)
        {
            GUILayout.BeginHorizontal();
            for (int col = 0; col < 4; col++)
            {
                int hours = row * 4 + col + 1;
                if (GUILayout.Button(hours + " ч", buttonStyle, GUILayout.Height(42f))) Sleep(hours);
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.Label("Ориентир: 8 часов обычно дают полноценное восстановление. 10–12 часов тратят больше игрового времени.", mutedStyle);
        DrawCloseButton();
    }

    private void Sleep(int hours)
    {
        float hoursFactor = Mathf.Clamp01(hours / 8f);
        float quality = Mathf.Clamp(1f - data.sleepDebt * 0.025f - data.stress * 0.0015f, 0.45f, 1.15f);
        float ageFactor = data.age >= 55 ? 0.88f : data.age >= 40 ? 0.95f : 1f;
        float recovery = 82f * hoursFactor * quality * ageFactor;

        if (data.petOwned)
        {
            if (data.petType == "Кот")
            {
                int roll = UnityEngine.Random.Range(0, 100);
                if (roll < 30)
                {
                    recovery *= 0.70f;
                    statusMessage = "Кот шумел ночью. Сон восстановил на 30% меньше энергии.";
                }
                else if (roll < 60)
                {
                    recovery *= 1.30f;
                    statusMessage = "Кот спокойно спал рядом. Сон восстановил на 30% больше энергии.";
                }
                else statusMessage = "Кот не повлиял на сон этой ночью.";
            }
            else if (data.petType == "Собака")
            {
                int roll = UnityEngine.Random.Range(0, 100);
                if (roll < 20) { recovery *= 0.80f; statusMessage = "Собака ночью шумела и разбудила тебя."; }
                else if (roll < 55) { recovery *= 1.15f; statusMessage = "Собака спокойно спала рядом. Ты чувствуешь себя лучше."; }
                else statusMessage = "Собака не повлияла на сон.";
            }
            else if (data.petType == "Попугай")
            {
                int roll = UnityEngine.Random.Range(0, 100);
                if (roll < 15) { recovery *= 0.75f; statusMessage = "Попугай рано начал шуметь."; }
                else if (roll < 30) { recovery *= 1.10f; statusMessage = "Тихое присутствие попугая подняло настроение."; }
                else statusMessage = "Попугай не повлиял на сон.";
            }
            else statusMessage = "Питомец спокойно провёл ночь.";
        }
        else statusMessage = "Ты проснулся после сна.";

        data.energy = Mathf.Clamp(data.energy + recovery, 0f, 100f);
        data.sleepDebt = Mathf.Clamp(data.sleepDebt + Mathf.Max(0, 7 - hours) - Mathf.Max(0, hours - 7) * 0.8f, 0f, 48f);
        data.stress = Mathf.Clamp(data.stress - hours * 3.2f, 0f, 100f);
        data.mood = Mathf.Clamp(data.mood + hours * 1.8f, 0f, 100f);
        data.hunger = Mathf.Clamp(data.hunger + hours * 1.1f, 0f, 100f);
        data.thirst = Mathf.Clamp(data.thirst + hours * 1.3f, 0f, 100f);
        AdvanceMinutes(hours * 60);
        GameSession.Save();
        ClosePanel();
    }

    private void DrawFoodPanel()
    {
        DrawHeader("ХОЛОДИЛЬНИК", "Можно быстро перекусить. Покупки спишут деньги с баланса.");
        GUILayout.Label("Текущий голод: " + Mathf.RoundToInt(data.hunger) + " • Жажда: " + Mathf.RoundToInt(data.thirst), bodyStyle);
        if (ActionButton("Вода — 40 ₽  (жажда −35)")) BuyFood(40, 0, 35, 0);
        if (ActionButton("Перекус — 80 ₽  (голод −25)")) BuyFood(80, 25, 0, 0);
        if (ActionButton("Готовая еда — 180 ₽  (голод −55)")) BuyFood(180, 55, 5, 2);
        DrawCloseButton();
    }

    private void BuyFood(int price, int hunger, int thirst, int health)
    {
        if (!Spend(price)) return;
        data.hunger = Mathf.Clamp(data.hunger - hunger, 0f, 100f);
        data.thirst = Mathf.Clamp(data.thirst - thirst, 0f, 100f);
        data.health = Mathf.Clamp(data.health + health, 0f, 100f);
        data.mood = Mathf.Clamp(data.mood + 3f, 0f, 100f);
        AdvanceMinutes(10);
        statusMessage = "Ты поел. Потрачено " + price + " ₽.";
        GameSession.Save();
    }

    private void DrawShowerPanel()
    {
        DrawHeader("ВАННАЯ", "Душ занимает время, но восстанавливает гигиену и немного снижает стресс.");
        GUILayout.Label("Гигиена: " + Mathf.RoundToInt(data.hygiene) + "/100", bodyStyle);
        if (ActionButton("Принять душ (20 минут)"))
        {
            data.hygiene = Mathf.Clamp(data.hygiene + 75f, 0f, 100f);
            data.stress = Mathf.Clamp(data.stress - 8f, 0f, 100f);
            AdvanceMinutes(20);
            statusMessage = "Ты принял душ. Стало свежее.";
            GameSession.Save();
            ClosePanel();
        }
        DrawCloseButton();
    }

    private void DrawPhonePanel()
    {
        DrawHeader("ТЕЛЕФОН", "Приложения твоего смартфона.");
        if (ActionButton("TikTok — снять и опубликовать видео")) OpenPanel(Panel.TikTok);
        if (ActionButton("Доставка еды")) OpenPanel(Panel.Delivery);
        if (ActionButton("Курьерская подработка — заказы по району"))
        {
            if (courierJobs == null)
                courierJobs = FindAnyObjectByType<CourierSideJobSystem>();
            if (courierJobs != null) courierJobs.OpenPhoneApp();
            else statusMessage = "Курьерское приложение пока недоступно в этой сцене.";
        }
        if (ActionButton("Банк и статистика"))
        {
            statusMessage = "Баланс: " + data.money.ToString("N0") + " ₽ • Подписчики: " + data.followers.ToString("N0") + " • Всего просмотров: " + data.totalViews.ToString("N0");
        }
        DrawCloseButton();
    }

    private void DrawTikTokPanel()
    {
        DrawHeader("TIKTOK — НОВАЯ ПУБЛИКАЦИЯ", "Выбери тему ролика. Навык съёмки, монтажа и питомцы влияют на просмотры.");
        GUILayout.Label("Канал: " + data.channelName + " • Подписчики: " + data.followers.ToString("N0"), bodyStyle);
        GUILayout.Label("Съёмка: " + data.filmingSkill + " • Монтаж: " + data.editingSkill + " • Популярность: " + data.popularity, bodyStyle);
        if (ActionButton("Видео: мой день в Москве")) PublishVideo("Мой день в Москве", 0);
        if (ActionButton("Видео: работа в фастфуде")) PublishVideo("Работа в фастфуде", 1);
        if (ActionButton("Видео: смешной момент с питомцем")) PublishVideo("Питомец", 2);
        if (ActionButton("Видео: еда и доставка")) PublishVideo("Еда и доставка", 3);
        if (!string.IsNullOrEmpty(publishedVideoMessage)) GUILayout.Label(publishedVideoMessage, sectionStyle);
        GUILayout.Space(8f);
        GUILayout.Label("Монетизация прототипа: каждые 100 просмотров = 1 ₽. Доход начисляется сразу после публикации.", mutedStyle);
        if (data.videoHistory != null && data.videoHistory.Count > 0)
        {
            GUILayout.Label("Последние публикации", sectionStyle);
            for (int i = data.videoHistory.Count - 1; i >= Mathf.Max(0, data.videoHistory.Count - 4); i--)
                GUILayout.Label(data.videoHistory[i], mutedStyle);
        }
        if (ActionButton("НАЗАД К ТЕЛЕФОНУ")) OpenPanel(Panel.Phone);
        DrawCloseButton();
    }

    private void PublishVideo(string topic, int type)
    {
        int views = UnityEngine.Random.Range(70, 360) + data.filmingSkill * 18 + data.editingSkill * 22 + data.popularity * 3;
        if (type == 1) views += UnityEngine.Random.Range(30, 120);
        if (type == 2 && data.petOwned)
        {
            if (data.petType == "Хомяк") views += UnityEngine.Random.Range(250, 650);
            else if (data.petType == "Черепаха") views += UnityEngine.Random.Range(120, 350);
            else if (data.petType == "Попугай") views += UnityEngine.Random.Range(200, 550);
        }
        int viralRoll = UnityEngine.Random.Range(0, 10000);
        if (viralRoll < 5)
            views = UnityEngine.Random.Range(1000000, 10000000);
        else if (viralRoll < 45)
            views = UnityEngine.Random.Range(100000, 1000000);
        else if (viralRoll < 295)
            views = UnityEngine.Random.Range(10000, 100000);

        int likes = Mathf.Max(1, views / UnityEngine.Random.Range(8, 15));
        int income = views / 100;
        int gainedFollowers = Mathf.Max(1, views / UnityEngine.Random.Range(25, 60));
        data.totalViews += views;
        data.totalLikes += likes;
        data.followers += gainedFollowers;
        data.money += income;
        data.totalEarned += income;
        data.popularity = Mathf.Clamp(data.popularity + Mathf.Max(1, views / 1500), 0, 1000);
        data.filmingSkill = Mathf.Min(100, data.filmingSkill + 1);
        data.editingSkill = Mathf.Min(100, data.editingSkill + 1);
        string record = "День " + data.day + " — " + topic + ": " + views.ToString("N0") + " просмотров, " + likes.ToString("N0") + " лайков, +" + income + " ₽.";
        data.videoHistory.Add(record);
        publishedVideoMessage = record + " Подписчики: +" + gainedFollowers.ToString("N0") + ".";
        statusMessage = "Видео опубликовано. Доход: " + income + " ₽.";
        GameSession.Save();
    }

    private void DrawDeliveryPanel()
    {
        DrawHeader("ДОСТАВКА", "Курьер приедет через 20 игровых минут. Забери пакет у двери квартиры.");
        if (data.deliveryPending)
        {
            GUILayout.Label(data.deliveryReady ? "Заказ уже у двери." : "Курьер в пути: примерно " + data.deliveryMinutesRemaining + " игровых минут.", bodyStyle);
        }
        else
        {
            if (ActionButton("Бургер и напиток — 390 ₽")) OrderDelivery("Бургер и напиток", 390, 35, 35);
            if (ActionButton("Пицца — 650 ₽")) OrderDelivery("Пицца", 650, 55, 5);
            if (ActionButton("Домашний обед — 280 ₽")) OrderDelivery("Домашний обед", 280, 45, 10);
        }
        DrawCloseButton();
    }

    private void OrderDelivery(string name, int price, int hunger, int thirst)
    {
        if (data.deliveryPending)
        {
            statusMessage = "Сначала забери предыдущий заказ.";
            return;
        }
        if (!Spend(price)) return;
        data.deliveryPending = true;
        data.deliveryReady = false;
        data.deliveryMinutesRemaining = 20;
        data.pendingFoodHunger = hunger;
        data.pendingFoodThirst = thirst;
        data.pendingFoodName = name;
        if (deliveryObject != null) deliveryObject.gameObject.SetActive(false);
        statusMessage = "Заказ оформлен. Курьер уже едет.";
        GameSession.Save();
    }

    private void DrawDeliveryPickupPanel()
    {
        DrawHeader("ДОСТАВКА У ДВЕРИ", "Забери заказ у курьера.");
        if (!data.deliveryPending)
        {
            GUILayout.Label("Сейчас нет активного заказа.", bodyStyle);
        }
        else if (!data.deliveryReady)
        {
            GUILayout.Label("Курьер ещё в пути: " + data.deliveryMinutesRemaining + " игровых минут.", bodyStyle);
        }
        else
        {
            GUILayout.Label("Твой заказ: " + data.pendingFoodName, sectionStyle);
            if (ActionButton("ЗАБРАТЬ ЗАКАЗ", true))
            {
                data.hunger = Mathf.Clamp(data.hunger - data.pendingFoodHunger, 0f, 100f);
                data.thirst = Mathf.Clamp(data.thirst - data.pendingFoodThirst, 0f, 100f);
                data.deliveryPending = false;
                data.deliveryReady = false;
                data.pendingFoodName = "";
                if (deliveryObject != null) deliveryObject.gameObject.SetActive(false);
                statusMessage = "Заказ получен. Приятного аппетита!";
                GameSession.Save();
                ClosePanel();
            }
        }
        DrawCloseButton();
    }

    private void DrawPetShopPanel()
    {
        DrawHeader("ЗООМАГАЗИН", "Питомец требует кормления и ухода. Для некоторых животных сначала купи оборудование.");
        if (data.petOwned)
        {
            GUILayout.Label("У тебя уже есть питомец: " + data.petType + " — " + data.petName + ".", sectionStyle);
            GUILayout.Label("В этой версии можно содержать одного питомца.", mutedStyle);
        }
        else
        {
            if (ActionButton("Переноска для кота — 350 ₽")) BuyEquipment("carrier", 350);
            if (ActionButton("Клетка для хомяка — 450 ₽")) BuyEquipment("cage", 450);
            if (ActionButton("Террариум для черепахи — 900 ₽")) BuyEquipment("habitat", 900);
            GUILayout.Space(8f);
            if (ActionButton("Кот — 1 800 ₽ (нужна переноска)")) BuyPet("Кот", 1800, data.catCarrier);
            if (ActionButton("Собака — 2 500 ₽")) BuyPet("Собака", 2500, true);
            if (ActionButton("Попугай — 1 400 ₽")) BuyPet("Попугай", 1400, true);
            if (ActionButton("Хомяк — 350 ₽ (нужна клетка)")) BuyPet("Хомяк", 350, data.hamsterCage);
            if (ActionButton("Черепаха — 800 ₽ (нужен террариум)")) BuyPet("Черепаха", 800, data.turtleHabitat);
            if (ActionButton("Таракан — 80 ₽")) BuyPet("Таракан", 80, true);
        }
        if (ActionButton("ЗАКРЫТЬ")) ClosePanel();
    }

    private void BuyEquipment(string type, int price)
    {
        bool alreadyOwned = (type == "carrier" && data.catCarrier) ||
                            (type == "cage" && data.hamsterCage) ||
                            (type == "habitat" && data.turtleHabitat);
        if (alreadyOwned)
        {
            statusMessage = "Это оборудование уже куплено.";
            return;
        }
        if (!Spend(price)) return;
        if (type == "carrier") data.catCarrier = true;
        else if (type == "cage") data.hamsterCage = true;
        else if (type == "habitat") data.turtleHabitat = true;
        statusMessage = "Оборудование куплено.";
        GameSession.Save();
    }

    private void BuyPet(string type, int price, bool equipmentAvailable)
    {
        if (data.petOwned)
        {
            statusMessage = "У тебя уже есть питомец.";
            return;
        }
        if (!equipmentAvailable)
        {
            statusMessage = "Сначала купи необходимое оборудование.";
            return;
        }
        if (!Spend(price)) return;
        data.petOwned = true;
        data.petType = type;
        data.petName = type == "Хомяк" ? "Пончик" : type == "Кот" ? "Барсик" : type;
        data.petHunger = 25f;
        data.petMood = 85f;
        statusMessage = "Ты приобрёл питомца: " + type + ". Вернись домой и ухаживай за ним.";
        if (petVisualController == null)
            petVisualController = FindAnyObjectByType<PetVisualController>();
        if (petVisualController != null) petVisualController.Refresh();
        GameSession.Save();
    }

    private void DrawGroceryPanel()
    {
        DrawHeader("ПРОДУКТОВЫЙ МАГАЗИН", "Здесь продукты дешевле, чем готовая еда в доставке.");
        if (ActionButton("Бутерброд — 55 ₽ (голод −20)")) BuyFood(55, 20, 0, 0);
        if (ActionButton("Продукты на ужин — 120 ₽ (голод −42)")) BuyFood(120, 42, 0, 2);
        if (ActionButton("Бутылка воды — 25 ₽ (жажда −35)")) BuyFood(25, 0, 35, 0);
        if (ActionButton("Энергетик — 95 ₽ (энергия +12, жажда −15)"))
        {
            if (Spend(95))
            {
                data.energy = Mathf.Clamp(data.energy + 12f, 0f, 100f);
                data.thirst = Mathf.Clamp(data.thirst - 15f, 0f, 100f);
                AdvanceMinutes(5);
                GameSession.Save();
            }
        }
        DrawCloseButton();
    }

    private void DrawPetCarePanel()
    {
        if (!data.petOwned)
        {
            DrawHeader("ПИТОМЕЦ", "Пока у тебя нет домашнего животного. Его можно купить в зоомагазине.");
        }
        else
        {
            DrawHeader(data.petType.ToUpper() + " — " + data.petName, "Уход за питомцем влияет на его настроение.");
            GUILayout.Label("Голод питомца: " + Mathf.RoundToInt(data.petHunger) + " • Настроение: " + Mathf.RoundToInt(data.petMood), bodyStyle);
            if (ActionButton("Покормить — 60 ₽"))
            {
                if (Spend(60))
                {
                    data.petHunger = Mathf.Clamp(data.petHunger - 65f, 0f, 100f);
                    data.petMood = Mathf.Clamp(data.petMood + 8f, 0f, 100f);
                    AdvanceMinutes(5);
                    GameSession.Save();
                }
            }
            if (ActionButton("Поиграть с питомцем (15 минут)"))
            {
                data.petMood = Mathf.Clamp(data.petMood + 24f, 0f, 100f);
                data.energy = Mathf.Clamp(data.energy - 3f, 0f, 100f);
                AdvanceMinutes(15);
                GameSession.Save();
            }
            if (ActionButton("Убраться / сменить воду"))
            {
                data.petMood = Mathf.Clamp(data.petMood + 10f, 0f, 100f);
                AdvanceMinutes(8);
                GameSession.Save();
            }
        }
        DrawCloseButton();
    }

    private void DrawWorkPanel()
    {
        DrawHeader("ФАСТФУД — КАССА", "Полная смена: 5 покупателей. За завершённую смену выплачивается ровно 2 000 ₽.");

        if (shiftFinished)
        {
            GUILayout.Label("СМЕНА ЗАВЕРШЕНА", sectionStyle);
            GUILayout.Label("Обслужено покупателей: " + ordersCompleted + "/5. Ошибок: " + data.cashierMistakes + ". Зарплата: 2 000 ₽.", bodyStyle);
            GUILayout.Label("Ты устал: энергия снижена, стресс вырос. Можно возвращаться домой.", mutedStyle);
            if (ActionButton("ЗАКРЫТЬ") )
            {
                shiftFinished = false;
                ClosePanel();
            }
            return;
        }

        if (!shiftActive)
        {
            GUILayout.Label("Твоя задача — самостоятельно собрать заказ, проверить сумму и правильно выдать сдачу.", bodyStyle);
            GUILayout.Label("Заказов в смене: 5. Ошибки влияют на рейтинг и навык, но полная смена оплачивается по фиксированной ставке.", mutedStyle);
            if (ActionButton("НАЧАТЬ СМЕНУ", true)) BeginShift();
            DrawCloseButton();
            return;
        }

        GUILayout.Label("Покупатель " + Mathf.Min(ordersCompleted + 1, 5) + " из 5", sectionStyle);
        if (aggressiveCustomer)
        {
            GUILayout.Label("Конфликтный покупатель повышает голос. Не вступай в драку — позови менеджера.", bodyStyle);
            if (ActionButton("ПОЗВАТЬ МЕНЕДЖЕРА", true))
            {
                aggressiveCustomer = false;
                data.stress = Mathf.Clamp(data.stress + 3f, 0f, 100f);
                workMessage = "Менеджер урегулировал конфликт. Продолжай обслуживание.";
            }
            GUILayout.Label(workMessage, mutedStyle);
            return;
        }

        GUILayout.Label("Заказ покупателя:", sectionStyle);
        for (int i = 0; i < MenuProducts.Length; i++)
        {
            if (orderCounts[i] > 0)
                GUILayout.Label("• " + MenuProducts[i].name + " × " + orderCounts[i], bodyStyle);
        }
        GUILayout.Label("Сумма заказа: " + orderTotal + " ₽", sectionStyle);
        GUILayout.Space(6f);
        GUILayout.Label("Кнопки кассы — добавь в корзину товары в точном количестве:", mutedStyle);

        for (int i = 0; i < MenuProducts.Length; i++)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(MenuProducts[i].name + "  " + MenuProducts[i].price + " ₽   В корзине: " + cartCounts[i], bodyStyle, GUILayout.MinWidth(285f));
            if (GUILayout.Button("−", buttonStyle, GUILayout.Width(34f), GUILayout.Height(30f))) cartCounts[i] = Mathf.Max(0, cartCounts[i] - 1);
            if (GUILayout.Button("+", buttonStyle, GUILayout.Width(34f), GUILayout.Height(30f))) cartCounts[i] = Mathf.Min(9, cartCounts[i] + 1);
            GUILayout.EndHorizontal();
        }

        GUILayout.Label("Итого в корзине: " + CalculateCartTotal() + " ₽", sectionStyle);
        if (!paymentStage)
        {
            if (ActionButton("ПРОВЕРИТЬ ЗАКАЗ", true)) CheckOrder();
        }
        else
        {
            GUILayout.Space(6f);
            if (paymentByCard)
            {
                GUILayout.Label("Покупатель оплачивает картой. Сумма: " + orderTotal + " ₽.", bodyStyle);
                if (ActionButton("ПОДТВЕРДИТЬ ОПЛАТУ КАРТОЙ", true)) CompleteCustomer();
            }
            else
            {
                GUILayout.Label("Наличные от покупателя: " + cashGiven + " ₽. Рассчитай сдачу.", bodyStyle);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Сдача:", bodyStyle, GUILayout.Width(80f));
                cashChangeInput = GUILayout.TextField(cashChangeInput, fieldStyle, GUILayout.Width(150f), GUILayout.Height(32f));
                GUILayout.Label("₽", bodyStyle, GUILayout.Width(20f));
                GUILayout.EndHorizontal();
                if (ActionButton("ВЫДАТЬ СДАЧУ И ЗАВЕРШИТЬ ЗАКАЗ", true)) CheckChange();
            }
        }

        if (!string.IsNullOrEmpty(workMessage)) GUILayout.Label(workMessage, mutedStyle);
    }

    private void BeginShift()
    {
        shiftActive = true;
        shiftFinished = false;
        ordersCompleted = 0;
        workMessage = "Смена началась. Приветствуй покупателя и собери заказ.";
        GenerateOrder();
    }

    private void GenerateOrder()
    {
        Array.Clear(orderCounts, 0, orderCounts.Length);
        Array.Clear(cartCounts, 0, cartCounts.Length);
        int lines = UnityEngine.Random.Range(2, 4);
        for (int i = 0; i < lines; i++)
        {
            int index = UnityEngine.Random.Range(0, MenuProducts.Length);
            if (orderCounts[index] == 0) orderCounts[index] = UnityEngine.Random.Range(1, 3);
            else orderCounts[index]++;
        }
        orderTotal = 0;
        for (int i = 0; i < orderCounts.Length; i++) orderTotal += orderCounts[i] * MenuProducts[i].price;
        paymentStage = false;
        paymentByCard = UnityEngine.Random.value < 0.5f;
        int multiplier = data.difficulty == "Хардкор" ? 22 : 12;
        aggressiveCustomer = UnityEngine.Random.Range(0, 100) < multiplier;
        cashGiven = Mathf.CeilToInt(orderTotal / 100f) * 100 + UnityEngine.Random.Range(1, 4) * 100;
        cashChangeInput = "";
    }

    private int CalculateCartTotal()
    {
        int total = 0;
        for (int i = 0; i < cartCounts.Length; i++) total += cartCounts[i] * MenuProducts[i].price;
        return total;
    }

    private void CheckOrder()
    {
        bool correct = true;
        for (int i = 0; i < orderCounts.Length; i++)
            if (orderCounts[i] != cartCounts[i]) correct = false;

        if (!correct || CalculateCartTotal() != orderTotal)
        {
            data.cashierMistakes++;
            data.cashierRating = Mathf.Clamp(data.cashierRating - 3, 0, 100);
            workMessage = "Ошибка в заказе. Покупатель просит исправить. Сверь позиции и количество.";
            return;
        }

        paymentStage = true;
        workMessage = "Заказ верный. Теперь правильно прими оплату.";
    }

    private void CheckChange()
    {
        int typedChange;
        int correctChange = cashGiven - orderTotal;
        if (!int.TryParse(cashChangeInput, out typedChange) || typedChange != correctChange)
        {
            data.cashierMistakes++;
            data.cashierRating = Mathf.Clamp(data.cashierRating - 3, 0, 100);
            workMessage = "Неверная сдача. Пересчитай: получено " + cashGiven + " ₽, покупка " + orderTotal + " ₽.";
            return;
        }
        CompleteCustomer();
    }

    private void CompleteCustomer()
    {
        ordersCompleted++;
        data.cashierSkill = Mathf.Min(100, data.cashierSkill + 1);
        if (ordersCompleted >= 5)
            FinishShift();
        else
        {
            workMessage = "Покупатель обслужен. Следующий заказ!";
            GenerateOrder();
        }
    }

    private void FinishShift()
    {
        shiftActive = false;
        shiftFinished = true;
        data.money += 2000;
        data.totalEarned += 2000;
        data.completedShifts++;
        if (data.completedShifts >= 3 && PlayerPrefs.GetInt("HardcoreUnlocked", 0) == 0)
        {
            PlayerPrefs.SetInt("HardcoreUnlocked", 1);
            PlayerPrefs.Save();
            statusMessage = "Испытание пройдено: режим Хардкор разблокирован в следующей новой игре.";
        }
        data.energy = Mathf.Clamp(data.energy - 42f, 0f, 100f);
        data.stress = Mathf.Clamp(data.stress + 18f, 0f, 100f);
        data.hunger = Mathf.Clamp(data.hunger + 12f, 0f, 100f);
        AdvanceMinutes(8 * 60);
        workMessage = "Полная смена завершена. Зарплата начислена: 2 000 ₽.";
        GameSession.Save();
    }

    private bool Spend(int amount)
    {
        if (data.money < amount)
        {
            statusMessage = "Не хватает денег. Нужно " + amount + " ₽.";
            return false;
        }
        data.money -= amount;
        return true;
    }
}

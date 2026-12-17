using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// A small, original courier side-job loop inspired by everyday delivery work:
/// accept an order, collect a parcel, navigate the district, and deliver it on time.
/// It intentionally uses original names, rewards, UI, and level layout.
/// </summary>
public class CourierSideJobSystem : MonoBehaviour
{
    private enum CourierPanel { None, Board, Bike }

    private CourierPanel currentPanel;
    private PrototypeGameManager gameManager;
    private GameSaveData data;
    private WorldInteractable pickupMarker;
    private WorldInteractable[] dropoffMarkers;
    private string toast = "";
    private float toastTime;

    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle mutedStyle;
    private GUIStyle buttonStyle;
    private GUIStyle accentStyle;
    private Texture2D panelTexture;
    private Texture2D buttonTexture;
    private Texture2D accentTexture;
    private Texture2D shadeTexture;
    private bool stylesReady;

    private const int BikeRentalPrice = 150;

    private void Start()
    {
        data = GameSession.GetData();
        gameManager = FindAnyObjectByType<PrototypeGameManager>();
        RefreshMarkers();
    }

    private void Update()
    {
        if (toastTime > 0f)
            toastTime -= Time.deltaTime;
        else
            toast = "";
    }

    public bool TryHandle(WorldInteractable target)
    {
        if (target == null) return false;
        if (data == null) data = GameSession.GetData();

        switch (target.kind)
        {
            case WorldInteractionKind.CourierBoard:
                OpenPanel(CourierPanel.Board);
                return true;
            case WorldInteractionKind.CourierPickup:
                TryPickupParcel();
                return true;
            case WorldInteractionKind.CourierDropoff:
                if (target.variantIndex == data.courierDestinationIndex)
                    TryDeliverParcel();
                return true;
            case WorldInteractionKind.BikeRental:
                OpenPanel(CourierPanel.Bike);
                return true;
            default:
                return false;
        }
    }

    public void OpenPhoneApp()
    {
        if (data == null) data = GameSession.GetData();
        OpenPanel(CourierPanel.Board);
    }

    public void OnGameMinutesAdvanced(int minutes)
    {
        if (data == null || !data.courierOrderActive || data.courierLate) return;
        data.courierMinutesLeft = Mathf.Max(0, data.courierMinutesLeft - minutes);
        if (data.courierMinutesLeft <= 0)
        {
            data.courierLate = true;
            SetToast("Время доставки вышло. Заказ ещё можно довезти, но награда будет меньше.");
            GameSession.Save();
        }
    }

    private void OpenPanel(CourierPanel panel)
    {
        currentPanel = panel;
        if (gameManager == null) gameManager = FindAnyObjectByType<PrototypeGameManager>();
        if (gameManager != null) gameManager.SetExternalPanel(true);
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    /// <summary>Called when the shared player controller closes the currently active external UI with Esc.</summary>
    public void CloseFromGameManager()
    {
        currentPanel = CourierPanel.None;
    }

    private void ClosePanel()
    {
        currentPanel = CourierPanel.None;
        if (gameManager == null) gameManager = FindAnyObjectByType<PrototypeGameManager>();
        if (gameManager != null) gameManager.SetExternalPanel(false);
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void AcceptOrder()
    {
        if (data.courierOrderActive)
        {
            SetToast("Сначала заверши текущую доставку.");
            return;
        }

        data.courierOrderActive = true;
        data.courierPickedUp = false;
        data.courierLate = false;
        data.courierMinutesLeft = 180;
        data.courierReward = Random.Range(480, 651);
        data.courierDestinationIndex = Random.Range(0, 3);
        data.courierBikeRented = false;
        GameSession.Save();
        RefreshMarkers();
        SetToast("Заказ принят. Забери посылку в пункте выдачи в районе.");
        ClosePanel();
    }

    private void TryPickupParcel()
    {
        if (!data.courierOrderActive)
        {
            SetToast("Сначала открой курьерское приложение и прими заказ.");
            return;
        }
        if (data.courierPickedUp)
        {
            SetToast("Посылка уже у тебя. Отправляйся к клиенту.");
            return;
        }

        data.courierPickedUp = true;
        GameSession.Save();
        RefreshMarkers();
        SetToast("Посылка получена. Теперь доставь её клиенту.");
    }

    private void TryDeliverParcel()
    {
        if (!data.courierOrderActive)
        {
            SetToast("Сейчас у тебя нет активного заказа.");
            return;
        }
        if (!data.courierPickedUp)
        {
            SetToast("Сначала забери посылку в пункте выдачи.");
            return;
        }

        int payout = data.courierLate ? Mathf.RoundToInt(data.courierReward * 0.65f) : data.courierReward + 150;
        data.money += payout;
        data.totalEarned += payout;
        data.courierJobsCompleted++;
        if (data.courierLate) data.courierLateDeliveries++;
        data.communication = Mathf.Min(100, data.communication + 1);
        data.energy = Mathf.Clamp(data.energy - (data.courierBikeRented ? 4f : 9f), 0f, 100f);
        data.stress = Mathf.Clamp(data.stress + (data.courierLate ? 5f : 1f), 0f, 100f);

        string result = data.courierLate
            ? "Заказ доставлен с опозданием. Получено " + payout.ToString("N0") + " ₽."
            : "Заказ доставлен вовремя! Получено " + payout.ToString("N0") + " ₽ с бонусом.";

        data.courierOrderActive = false;
        data.courierPickedUp = false;
        data.courierLate = false;
        data.courierMinutesLeft = 0;
        data.courierReward = 0;
        data.courierBikeRented = false;
        GameSession.Save();
        RefreshMarkers();
        SetToast(result);
    }

    private void RentBike()
    {
        if (!data.courierOrderActive)
        {
            SetToast("Электровелосипед доступен для активного заказа.");
            return;
        }
        if (data.courierBikeRented)
        {
            SetToast("Электровелосипед уже арендован для этой доставки.");
            return;
        }
        if (data.money < BikeRentalPrice)
        {
            SetToast("Для аренды нужно " + BikeRentalPrice + " ₽.");
            return;
        }

        data.money -= BikeRentalPrice;
        data.courierBikeRented = true;
        GameSession.Save();
        SetToast("Электровелосипед арендован. Передвижение по району ускорено.");
        ClosePanel();
    }

    private void RefreshMarkers()
    {
        if (data == null) data = GameSession.GetData();
        WorldInteractable[] all = FindObjectsByType<WorldInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        pickupMarker = null;
        dropoffMarkers = new WorldInteractable[3];

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].kind == WorldInteractionKind.CourierPickup)
                pickupMarker = all[i];
            else if (all[i].kind == WorldInteractionKind.CourierDropoff && all[i].variantIndex >= 0 && all[i].variantIndex < 3)
                dropoffMarkers[all[i].variantIndex] = all[i];
        }

        if (pickupMarker != null)
            pickupMarker.gameObject.SetActive(data.courierOrderActive && !data.courierPickedUp);

        for (int i = 0; i < dropoffMarkers.Length; i++)
        {
            if (dropoffMarkers[i] != null)
                dropoffMarkers[i].gameObject.SetActive(data.courierOrderActive && data.courierPickedUp && i == data.courierDestinationIndex);
        }
    }

    private void SetToast(string message)
    {
        toast = message;
        toastTime = 5f;
    }

    private void EnsureStyles()
    {
        if (stylesReady) return;
        panelTexture = MakeTexture(new Color(0.035f, 0.075f, 0.12f, 0.98f));
        buttonTexture = MakeTexture(new Color(0.12f, 0.22f, 0.29f, 1f));
        accentTexture = MakeTexture(new Color(0.91f, 0.67f, 0.34f, 1f));
        shadeTexture = MakeTexture(new Color(0.01f, 0.025f, 0.04f, 0.54f));

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = panelTexture;
        panelStyle.padding = new RectOffset(26, 26, 22, 22);
        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 25;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = Color.white;
        titleStyle.wordWrap = true;
        bodyStyle = new GUIStyle(GUI.skin.label);
        bodyStyle.fontSize = 15;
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
        buttonStyle.hover.background = accentTexture;
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.hover.textColor = new Color(0.08f, 0.12f, 0.14f);
        buttonStyle.padding = new RectOffset(14, 14, 9, 9);
        accentStyle = new GUIStyle(buttonStyle);
        accentStyle.normal.background = accentTexture;
        accentStyle.normal.textColor = new Color(0.08f, 0.12f, 0.14f);
        stylesReady = true;
    }

    private Texture2D MakeTexture(Color color)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    private void OnDestroy()
    {
        if (panelTexture != null) Destroy(panelTexture);
        if (buttonTexture != null) Destroy(buttonTexture);
        if (accentTexture != null) Destroy(accentTexture);
        if (shadeTexture != null) Destroy(shadeTexture);
    }

    private void OnGUI()
    {
        if (toastTime > 0f && !string.IsNullOrEmpty(toast))
        {
            EnsureStyles();
            float toastWidth = Mathf.Min(600f, Screen.width - 40f);
            GUI.Box(new Rect((Screen.width - toastWidth) * 0.5f, Screen.height - 92f, toastWidth, 54f), toast, panelStyle);
        }

        if (currentPanel == CourierPanel.None) return;
        EnsureStyles();
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), shadeTexture);

        float width = Mathf.Min(620f, Screen.width - 36f);
        float height = Mathf.Min(500f, Screen.height - 36f);
        Rect rect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        GUI.Box(rect, GUIContent.none, panelStyle);
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 4f), accentTexture);
        GUILayout.BeginArea(new Rect(rect.x + 30f, rect.y + 24f, rect.width - 60f, rect.height - 48f));

        if (currentPanel == CourierPanel.Board) DrawBoardPanel();
        else DrawBikePanel();

        GUILayout.EndArea();
    }

    private void DrawBoardPanel()
    {
        GUILayout.Label("РАБОТА / КУРЬЕРСКИЙ СЕРВИС", mutedStyle, GUILayout.Height(22f));
        GUILayout.Label("Заказы района", titleStyle, GUILayout.Height(42f));
        GUILayout.Label("Небольшая подработка: забери пакет в пункте выдачи и отнеси клиенту через дворы.", bodyStyle, GUILayout.Height(58f));
        GUILayout.Space(10f);

        if (!data.courierOrderActive)
        {
            GUILayout.Label("НОВЫЙ ЗАКАЗ", mutedStyle);
            GUILayout.Label("Оплата: 480–650 ₽  +  150 ₽ за доставку вовремя", bodyStyle);
            GUILayout.Label("Время на выполнение: 180 игровых минут", bodyStyle);
            GUILayout.Label("Маршрут выбирается случайно. Можно идти пешком или арендовать электровелосипед.", mutedStyle, GUILayout.Height(48f));
            if (GUILayout.Button("ПРИНЯТЬ ЗАКАЗ", accentStyle, GUILayout.Height(48f))) AcceptOrder();
        }
        else
        {
            GUILayout.Label("АКТИВНЫЙ ЗАКАЗ", mutedStyle);
            GUILayout.Label(data.courierPickedUp ? "Посылка у тебя. Найди адрес клиента." : "Сначала забери посылку в пункте выдачи.", bodyStyle, GUILayout.Height(44f));
            GUILayout.Label("Базовая оплата: " + data.courierReward + " ₽", bodyStyle);
            GUILayout.Label("Осталось времени: " + data.courierMinutesLeft + " игровых минут", bodyStyle);
            GUILayout.Label(data.courierLate ? "Срок вышел: оплата будет уменьшена." : "Доставь вовремя — получишь бонус.", mutedStyle);
        }

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("ЗАКРЫТЬ", buttonStyle, GUILayout.Height(44f))) ClosePanel();
    }

    private void DrawBikePanel()
    {
        GUILayout.Label("ТРАНСПОРТ / ПРОКАТ", mutedStyle, GUILayout.Height(22f));
        GUILayout.Label("Электровелосипед", titleStyle, GUILayout.Height(42f));
        GUILayout.Label("Аренда на одну активную доставку. В режиме прототипа это ускоряет передвижение по улице.", bodyStyle, GUILayout.Height(58f));
        GUILayout.Label("Стоимость: " + BikeRentalPrice + " ₽", bodyStyle);
        GUILayout.Label("Твой баланс: " + data.money.ToString("N0") + " ₽", mutedStyle);
        GUILayout.Space(12f);
        if (data.courierBikeRented)
            GUILayout.Label("Электровелосипед уже арендован.", bodyStyle);
        else if (GUILayout.Button("АРЕНДОВАТЬ ЗА 150 ₽", accentStyle, GUILayout.Height(48f))) RentBike();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("ЗАКРЫТЬ", buttonStyle, GUILayout.Height(44f))) ClosePanel();
    }
}

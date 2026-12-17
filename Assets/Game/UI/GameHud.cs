using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace OtKassy.Game
{
    public sealed class GameHud : MonoBehaviour
    {
        public static GameHud Instance { get; private set; }
        public bool IsPanelOpen => panelRoot != null && panelRoot.activeSelf;

        private Canvas canvas;
        private GameObject panelRoot;
        private RectTransform panelContent;
        private Text moneyText;
        private Text clockText;
        private Text needsText;
        private Text promptText;
        private InputField cashGivenInput;
        private InputField changeInput;

        private readonly Color navy = new Color(0.035f, 0.075f, 0.10f, 0.96f);
        private readonly Color card = new Color(0.07f, 0.13f, 0.16f, 0.98f);
        private readonly Color amber = new Color(0.92f, 0.64f, 0.30f, 1f);
        private readonly Color cream = new Color(0.94f, 0.92f, 0.85f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildHud();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            GameRuntime runtime = GameRuntime.Instance;
            if (runtime == null || runtime.Data == null) return;

            // The phone is a persistent quick-access tool, not a world-only object.
            // P opens it from any gameplay scene whenever another modal is not active.
            if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
            {
                if (panelRoot != null && panelRoot.activeSelf)
                {
                    // Do not close unrelated dialogs with the phone shortcut.
                }
                else
                {
                    OpenPhone();
                }
            }
            GameData data = runtime.Data;
            if (moneyText != null) moneyText.text = data.money.ToString("N0") + " ₽";
            if (clockText != null) clockText.text = "ДЕНЬ " + data.day + "   " + FormatTime(data.minuteOfDay);
            if (needsText != null)
            {
                needsText.text = "Здоровье " + Mathf.RoundToInt(data.health) + "   Энергия " + Mathf.RoundToInt(data.energy) +
                    "   Сытость " + Mathf.RoundToInt(100f - data.hunger) + "   Вода " + Mathf.RoundToInt(100f - data.thirst) +
                    "   Стресс " + Mathf.RoundToInt(data.stress);
            }
        }

        private void BuildHud()
        {
            canvas = UiFactory.CreateCanvas("GameplayHUD", 30);
            Image top = UiFactory.Panel(canvas.transform, "TopBar", new Vector2(1920f, 76f), new Vector2(0f, -38f), new Color(0.025f, 0.055f, 0.075f, 0.88f));
            top.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            top.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            moneyText = UiFactory.Label(top.transform, "Money", "300 ₽", new Vector2(260f, 54f), new Vector2(-720f, 0f), 25, amber, TextAnchor.MiddleLeft, FontStyle.Bold);
            clockText = UiFactory.Label(top.transform, "Clock", "ДЕНЬ 1   08:00", new Vector2(350f, 54f), new Vector2(0f, 0f), 22, cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            needsText = UiFactory.Label(top.transform, "Needs", "Здоровье 100  Энергия 82", new Vector2(650f, 54f), new Vector2(580f, 0f), 17, cream, TextAnchor.MiddleRight);

            UiFactory.Label(canvas.transform, "Crosshair", "+", new Vector2(40f, 40f), Vector2.zero, 24, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter);
            promptText = UiFactory.Label(canvas.transform, "InteractionPrompt", "", new Vector2(850f, 52f), new Vector2(0f, -430f), 22, cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            Button phoneButton = UiFactory.Button(canvas.transform, "QuickPhoneButton", "ТЕЛЕФОН  [P]", new Vector2(190f, 62f), new Vector2(835f, -475f), OpenPhone, amber);
            phoneButton.GetComponentInChildren<Text>().color = new Color(0.06f, 0.09f, 0.11f, 1f);
            BuildPanelRoot();
        }

        private void BuildPanelRoot()
        {
            panelRoot = new GameObject("ModalPanel", typeof(RectTransform));
            panelRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRect = panelRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            Image shade = panelRoot.AddComponent<Image>();
            shade.color = new Color(0f, 0f, 0f, 0.55f);
            panelRoot.SetActive(false);
        }

        public void SetPrompt(string prompt)
        {
            if (promptText != null) promptText.text = prompt;
        }

        public void OpenMessage(string title, string body, string buttonText = "ПОНЯТНО", Action onClose = null)
        {
            OpenPanel(title);
            UiFactory.Label(panelContent, "Body", body, new Vector2(680f, 200f), new Vector2(0f, 55f), 23, cream, TextAnchor.MiddleCenter);
            UiFactory.Button(panelContent, "Close", buttonText, new Vector2(260f, 58f), new Vector2(0f, -115f), () =>
            {
                ClosePanel();
                if (onClose != null) onClose();
            }, amber);
        }

        public void OpenSleep()
        {
            OpenPanel("СОН И ОТДЫХ");
            UiFactory.Label(panelContent, "SleepDesc", "Выбери продолжительность сна. Восстановление зависит от недосыпа и стресса.", new Vector2(690f, 68f), new Vector2(0f, 245f), 18, cream, TextAnchor.MiddleCenter);
            for (int i = 1; i <= 12; i++)
            {
                int hours = i;
                int col = (i - 1) % 4;
                int row = (i - 1) / 4;
                UiFactory.Button(panelContent, "Sleep_" + i, i + " Ч", new Vector2(130f, 58f), new Vector2(-225f + col * 150f, 135f - row * 78f), () =>
                {
                    string petEvent = GameRuntime.Instance.Sleep(hours);
                    ClosePanel();
                    OpenMessage("ОТДЫХ ЗАВЕРШЁН", "Ты спал " + hours + " ч.\nЭнергия: " + Mathf.RoundToInt(GameRuntime.Instance.Data.energy) + "/100.\n\n" + petEvent);
                }, new Color(0.16f, 0.28f, 0.33f));
            }
            UiFactory.Button(panelContent, "Close", "ЗАКРЫТЬ", new Vector2(240f, 52f), new Vector2(0f, -190f), ClosePanel);
        }

        public void OpenFood()
        {
            OpenPanel("ХОЛОДИЛЬНИК");
            GameData data = GameRuntime.Instance.Data;
            UiFactory.Label(panelContent, "FoodDesc", "Приготовь еду из продуктов, которые уже куплены в магазине.", new Vector2(680f, 50f), new Vector2(0f, 255f), 18, cream, TextAnchor.MiddleCenter);
            string stock = "Хлеб: " + data.breadCount + "   Яйца: " + data.eggsCount + "   Макароны: " + data.pastaCount + "   Вода: " + data.waterCount + "   Молоко: " + data.milkCount;
            UiFactory.Label(panelContent, "Stock", stock, new Vector2(760f, 38f), new Vector2(0f, 205f), 16, amber, TextAnchor.MiddleCenter);
            UiFactory.Button(panelContent, "Sandwich", "Сделать бутерброд (1 хлеб)", new Vector2(520f, 54f), new Vector2(0f, 135f), () =>
            {
                if (data.breadCount < 1) { SetStatus("Купи хлеб в магазине «У дома»."); return; }
                data.breadCount--; GameRuntime.Instance.Eat(22, 0, 4); GameRuntime.Instance.Save(); OpenMessage("ГОТОВО", "Ты приготовил бутерброд.");
            });
            UiFactory.Button(panelContent, "Pasta", "Приготовить макароны (1 пачка)", new Vector2(520f, 54f), new Vector2(0f, 65f), () =>
            {
                if (data.pastaCount < 1) { SetStatus("Купи макароны в магазине «У дома»."); return; }
                data.pastaCount--; GameRuntime.Instance.Eat(34, 0, 5); GameRuntime.Instance.AdvanceMinutes(25); GameRuntime.Instance.Save(); OpenMessage("ГОТОВО", "Ты приготовил макароны.");
            });
            UiFactory.Button(panelContent, "Eggs", "Приготовить яичницу (2 яйца)", new Vector2(520f, 54f), new Vector2(0f, -5f), () =>
            {
                if (data.eggsCount < 2) { SetStatus("Для яичницы нужны 2 яйца. Купи их в магазине."); return; }
                data.eggsCount -= 2; GameRuntime.Instance.Eat(28, 0, 5); GameRuntime.Instance.AdvanceMinutes(15); GameRuntime.Instance.Save(); OpenMessage("ГОТОВО", "Ты приготовил яичницу.");
            });
            UiFactory.Button(panelContent, "Water", "Выпить воду (1 бутылка)", new Vector2(520f, 54f), new Vector2(0f, -75f), () =>
            {
                if (data.waterCount < 1) { SetStatus("Купи воду в магазине «У дома»."); return; }
                data.waterCount--; GameRuntime.Instance.Eat(0, 30, 2); GameRuntime.Instance.Save(); OpenMessage("ГОТОВО", "Ты выпил воду.");
            });
            UiFactory.Button(panelContent, "Milk", "Выпить молоко (1 упаковка)", new Vector2(520f, 54f), new Vector2(0f, -145f), () =>
            {
                if (data.milkCount < 1) { SetStatus("Купи молоко в магазине «У дома»."); return; }
                data.milkCount--; GameRuntime.Instance.Eat(4, 18, 3); GameRuntime.Instance.Save(); OpenMessage("ГОТОВО", "Ты выпил молоко.");
            });
            UiFactory.Button(panelContent, "Close", "ЗАКРЫТЬ", new Vector2(240f, 48f), new Vector2(0f, -230f), ClosePanel);
        }

        public void OpenPhone()
        {
            OpenPanel("МОЙ ТЕЛЕФОН");
            GameData data = GameRuntime.Instance.Data;
            Image device = UiFactory.Panel(panelContent, "PhoneDevice", new Vector2(540f, 590f), new Vector2(0f, -15f), new Color(0.025f, 0.045f, 0.06f, 1f));
            device.rectTransform.SetAsFirstSibling();
            UiFactory.Panel(panelContent, "PhoneScreen", new Vector2(500f, 550f), new Vector2(0f, -15f), new Color(0.10f, 0.16f, 0.19f, 1f));
            UiFactory.Label(panelContent, "PhoneStatus", "13:08   •   WI-FI   •   100%", new Vector2(440f, 30f), new Vector2(0f, 235f), 15, cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Label(panelContent, "PhoneProfile", data.channelName + "\n" + data.followers.ToString("N0") + " подписчиков   •   " + data.totalViews.ToString("N0") + " просмотров", new Vector2(440f, 86f), new Vector2(0f, 165f), 17, cream, TextAnchor.MiddleCenter);

            // App launcher: consistent 2-column grid, each app opens a real existing game flow.
            UiFactory.Button(panelContent, "CreatorApp", "КРЕАТОР\nСнять ролик", new Vector2(205f, 92f), new Vector2(-112f, 55f), PublishVideo, new Color(0.40f, 0.20f, 0.32f));
            UiFactory.Button(panelContent, "DeliveryApp", "ДОСТАВКА\nЗаказать еду", new Vector2(205f, 92f), new Vector2(112f, 55f), OrderDelivery, new Color(0.18f, 0.35f, 0.30f));
            UiFactory.Button(panelContent, "PetApp", "ПИТОМЦЫ\nУход и корм", new Vector2(205f, 92f), new Vector2(-112f, -55f), OpenPetCare, new Color(0.34f, 0.29f, 0.17f));
            UiFactory.Button(panelContent, "WalletApp", "КОШЕЛЁК\n" + data.money.ToString("N0") + " ₽", new Vector2(205f, 92f), new Vector2(112f, -55f), () => OpenMessage("КОШЕЛЁК", "Баланс: " + GameRuntime.Instance.Data.money.ToString("N0") + " ₽\nДоходы и расходы сохраняются в игровом прогрессе."), new Color(0.16f, 0.28f, 0.40f));
            UiFactory.Button(panelContent, "Close", "УБРАТЬ ТЕЛЕФОН", new Vector2(250f, 48f), new Vector2(0f, -155f), ClosePanel, amber);
        }

        private void PublishVideo()
        {
            GameData data = GameRuntime.Instance.Data;
            int views = UnityEngine.Random.Range(35, 1400) + Mathf.RoundToInt(data.followers * 0.04f);
            int likes = Mathf.Max(1, views / UnityEngine.Random.Range(8, 15));
            int income = CreatorMonetizationService.CalculatePayoutForNewViews(data.totalViews, views);
            int newFollowers = CreatorMonetizationService.CalculateNewFollowers(views);
            data.totalViews += views;
            data.totalLikes += likes;
            data.followers += newFollowers;
            if (income > 0) GameRuntime.Instance.AddMoney(income, "Доход от ролика");
            data.mood = Mathf.Clamp(data.mood + 3f, 0f, 100f);
            GameRuntime.Instance.Save();
            OpenMessage("РОЛИК ОПУБЛИКОВАН", "Просмотры: " + views.ToString("N0") + "\nЛайки: " + likes.ToString("N0") + "\nНовые подписчики: " + newFollowers + "\nДоход: " + income + " ₽\nКурс: 100 просмотров = 1 ₽.");
        }

        private void OrderDelivery()
        {
            const int price = 390;
            if (!GameRuntime.Instance.SpendMoney(price, "Доставка еды"))
            {
                OpenMessage("НЕ ХВАТАЕТ ДЕНЕГ", "Для заказа нужно 390 ₽.");
                return;
            }
            GameRuntime.Instance.Eat(38, 18, 5);
            GameRuntime.Instance.AdvanceMinutes(35);
            OpenMessage("ЗАКАЗ ПОЛУЧЕН", "Курьер оставил пакет у двери. В этой версии заказ доставляется упрощённо.");
        }

        public void OpenCashier()
        {
            CashierService.StartOrResume(GameRuntime.Instance.Data);
            BuildCashierPanel("");
        }

        private void BuildCashierPanel(string status)
        {
            GameData data = GameRuntime.Instance.Data;
            OpenPanel("КАССА • СМЕНА " + (data.cashierOrdersCompleted + 1) + "/5");
            UiFactory.Label(panelContent, "ShiftInfo", "Заказ покупателя", new Vector2(360f, 35f), new Vector2(-205f, 245f), 19, amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Label(panelContent, "Order", CashierService.BuildOrderText(data, false), new Vector2(360f, 160f), new Vector2(-205f, 135f), 19, cream, TextAnchor.UpperLeft);
            UiFactory.Label(panelContent, "CartTitle", "ТВОЯ КОРЗИНА", new Vector2(360f, 35f), new Vector2(205f, 245f), 19, amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Label(panelContent, "Cart", CashierService.BuildOrderText(data, true) + "\nИтого: " + CashierService.GetCartTotal(data) + " ₽", new Vector2(360f, 160f), new Vector2(205f, 135f), 18, cream, TextAnchor.UpperLeft);

            for (int i = 0; i < CashierService.Products.Length; i++)
            {
                int index = i;
                int col = i % 3;
                int row = i / 3;
                CashierService.Product product = CashierService.Products[i];
                float rowY = 25f - row * 68f;
                UiFactory.Button(panelContent, "Product_" + i, product.title + "\n" + product.price + " ₽  [+]", new Vector2(170f, 58f), new Vector2(-280f + col * 270f, rowY), () =>
                {
                    CashierService.AddProductToCart(GameRuntime.Instance.Data, index);
                    GameRuntime.Instance.Save();
                    BuildCashierPanel(status);
                }, new Color(0.13f, 0.23f, 0.28f));
                UiFactory.Button(panelContent, "Remove_" + i, "−", new Vector2(40f, 58f), new Vector2(-165f + col * 270f, rowY), () =>
                {
                    CashierService.RemoveProductFromCart(GameRuntime.Instance.Data, index);
                    GameRuntime.Instance.Save();
                    BuildCashierPanel(status);
                }, new Color(0.36f, 0.19f, 0.16f));
            }

            if (data.cashierPhase == 1)
            {
                UiFactory.Button(panelContent, "ConfirmOrder", "ПРОВЕРИТЬ ЗАКАЗ", new Vector2(290f, 54f), new Vector2(-170f, -155f), () =>
                {
                    if (CashierService.ConfirmCart(GameRuntime.Instance.Data, out string message)) BuildCashierPanel(message);
                    else BuildCashierPanel(message);
                    GameRuntime.Instance.Save();
                }, amber);
            }
            else if (data.cashierPhase == 2)
            {
                UiFactory.Label(panelContent, "PayTitle", "К ОПЛАТЕ: " + CashierService.GetOrderTotal(data) + " ₽", new Vector2(320f, 42f), new Vector2(-170f, -125f), 22, amber, TextAnchor.MiddleCenter, FontStyle.Bold);
                UiFactory.Button(panelContent, "PayCard", "ОПЛАТА КАРТОЙ", new Vector2(280f, 50f), new Vector2(-170f, -175f), () =>
                {
                    bool success = CashierService.PayByCard(GameRuntime.Instance.Data, out string message);
                    if (success) GameRuntime.Instance.AdvanceMinutes(45);
                    GameRuntime.Instance.Save();
                    if (!GameRuntime.Instance.Data.cashierShiftActive) OpenMessage("СМЕНА ЗАВЕРШЕНА", message, "ВЕРНУТЬСЯ В ГОРОД", () => GameRuntime.Instance.Travel("MoscowDistrict", "Spawn_OutsideFastFood"));
                    else BuildCashierPanel(message);
                }, amber);
                cashGivenInput = UiFactory.Input(panelContent, "CashGiven", "Сколько дал покупатель?", new Vector2(245f, 46f), new Vector2(190f, -145f));
                changeInput = UiFactory.Input(panelContent, "ChangeGiven", "Твоя сдача", new Vector2(245f, 46f), new Vector2(190f, -198f));
                UiFactory.Button(panelContent, "PayCash", "ПРИНЯТЬ НАЛИЧНЫЕ", new Vector2(245f, 48f), new Vector2(190f, -250f), () =>
                {
                    int given = ParseInput(cashGivenInput);
                    int change = ParseInput(changeInput);
                    bool success = CashierService.PayByCash(GameRuntime.Instance.Data, given, change, out string message);
                    if (success) GameRuntime.Instance.AdvanceMinutes(45);
                    GameRuntime.Instance.Save();
                    if (!success) BuildCashierPanel(message);
                    else if (!GameRuntime.Instance.Data.cashierShiftActive) OpenMessage("СМЕНА ЗАВЕРШЕНА", message, "ВЕРНУТЬСЯ В ГОРОД", () => GameRuntime.Instance.Travel("MoscowDistrict", "Spawn_OutsideFastFood"));
                    else BuildCashierPanel(message);
                });
            }

            UiFactory.Label(panelContent, "Status", status, new Vector2(710f, 35f), new Vector2(0f, -275f), 15, new Color(0.98f, 0.77f, 0.44f), TextAnchor.MiddleCenter);
            UiFactory.Button(panelContent, "Close", "ЗАКРЫТЬ (СМЕНА СОХРАНИТСЯ)", new Vector2(360f, 45f), new Vector2(0f, -325f), () =>
            {
                CashierService.AbandonShift(GameRuntime.Instance.Data);
                GameRuntime.Instance.Save();
                ClosePanel();
            });
        }

        private static int ParseInput(InputField field)
        {
            if (field == null) return 0;
            int value;
            return int.TryParse(field.text, out value) ? Mathf.Max(0, value) : 0;
        }

        public void OpenPetShop()
        {
            OpenPanel("ЗООМАГАЗИН «" + ShopRegistry.PetStore.displayName + "»");
            UiFactory.Label(panelContent, "PetDescription", "Сначала приобрети обязательное оборудование, затем самого питомца.", new Vector2(700f, 55f), new Vector2(0f, 265f), 17, cream, TextAnchor.MiddleCenter);

            AddPetPurchaseRow(0, "Переноска — 350 ₽", "Кот — 2 200 ₽", GameRuntime.Instance.Data.ownsCatCarrier, "catCarrier", "Кот", 2200);
            AddPetPurchaseRow(1, "Поводок — 250 ₽", "Собака — 1 800 ₽", GameRuntime.Instance.Data.ownsDogLeash, "dogLeash", "Собака", 1800);
            AddPetPurchaseRow(2, "Клетка — 450 ₽", "Хомяк — 900 ₽", GameRuntime.Instance.Data.ownsHamsterCage, "hamsterCage", "Хомяк", 900);
            AddPetPurchaseRow(3, "Клетка — 450 ₽", "Попугай — 1 500 ₽", GameRuntime.Instance.Data.ownsParrotCage, "parrotCage", "Попугай", 1500);
            AddPetPurchaseRow(4, "Террариум — 700 ₽", "Черепаха — 2 100 ₽", GameRuntime.Instance.Data.ownsTurtleHabitat, "turtleHabitat", "Черепаха", 2100);
            AddPetPurchaseRow(5, "Контейнер — 100 ₽", "Таракан — 100 ₽", GameRuntime.Instance.Data.ownsRoachContainer, "roachContainer", "Таракан", 100);
            UiFactory.Button(panelContent, "Close", "ЗАКРЫТЬ", new Vector2(220f, 45f), new Vector2(0f, -275f), ClosePanel);
        }

        private void AddPetPurchaseRow(int row, string equipmentCaption, string petCaption, bool equipmentOwned, string equipmentId, string petType, int petPrice)
        {
            float y = 205f - row * 74f;
            string equipText = equipmentOwned ? "ЕСТЬ: " + equipmentCaption : equipmentCaption;
            Button equipmentButton = UiFactory.Button(panelContent, "Equipment_" + row, equipText, new Vector2(330f, 52f), new Vector2(-185f, y), () => BuyPetEquipment(equipmentId), new Color(0.13f, 0.23f, 0.28f));
            equipmentButton.interactable = !equipmentOwned;
            Button petButton = UiFactory.Button(panelContent, "Pet_" + row, petCaption, new Vector2(330f, 52f), new Vector2(185f, y), () => BuyPetAfterEquipment(petType, petPrice, equipmentId), amber);
            petButton.GetComponentInChildren<Text>().color = new Color(0.12f, 0.12f, 0.12f);
        }

        private void BuyPetEquipment(string equipmentId)
        {
            GameData data = GameRuntime.Instance.Data;
            int price = equipmentId == "catCarrier" ? 350 :
                        equipmentId == "dogLeash" ? 250 :
                        equipmentId == "hamsterCage" || equipmentId == "parrotCage" ? 450 :
                        equipmentId == "turtleHabitat" ? 700 : 100;
            if (GetEquipment(data, equipmentId)) { OpenMessage("УЖЕ КУПЛЕНО", "Это оборудование уже есть."); return; }
            if (!GameRuntime.Instance.SpendMoney(price, "Оборудование для питомца")) { OpenMessage("НЕ ХВАТАЕТ ДЕНЕГ", "Оборудование стоит " + price + " ₽."); return; }
            SetEquipment(data, equipmentId, true);
            GameRuntime.Instance.Save();
            OpenPetShop();
        }

        private void BuyPetAfterEquipment(string type, int price, string equipmentId)
        {
            GameData data = GameRuntime.Instance.Data;
            if (data.hasPet) { OpenMessage("ДОМА УЖЕ ЕСТЬ ПИТОМЕЦ", "Сначала обеспечь уход за нынешним питомцем."); return; }
            if (!GetEquipment(data, equipmentId)) { OpenMessage("НУЖНО ОБОРУДОВАНИЕ", "Сначала приобрети необходимое оборудование для животного."); return; }
            if (!GameRuntime.Instance.SpendMoney(price, "Покупка питомца")) { OpenMessage("НЕ ХВАТАЕТ ДЕНЕГ", "Покупка стоит " + price + " ₽."); return; }
            data.hasPet = true;
            data.petType = type;
            data.petName = type;
            data.petHunger = 20f;
            data.petMood = 85f;
            GameRuntime.Instance.Save();
            OpenMessage("ПИТОМЕЦ ПРИОБРЕТЁН", "Ты приобрёл: " + type + ".\nТеперь ему нужен ежедневный уход.");
        }

        private static bool GetEquipment(GameData data, string id)
        {
            switch (id)
            {
                case "catCarrier": return data.ownsCatCarrier;
                case "dogLeash": return data.ownsDogLeash;
                case "hamsterCage": return data.ownsHamsterCage;
                case "parrotCage": return data.ownsParrotCage;
                case "turtleHabitat": return data.ownsTurtleHabitat;
                case "roachContainer": return data.ownsRoachContainer;
                default: return false;
            }
        }

        private static void SetEquipment(GameData data, string id, bool value)
        {
            switch (id)
            {
                case "catCarrier": data.ownsCatCarrier = value; break;
                case "dogLeash": data.ownsDogLeash = value; break;
                case "hamsterCage": data.ownsHamsterCage = value; break;
                case "parrotCage": data.ownsParrotCage = value; break;
                case "turtleHabitat": data.ownsTurtleHabitat = value; break;
                case "roachContainer": data.ownsRoachContainer = value; break;
            }
        }

        public void OpenPetCare()
        {
            GameData data = GameRuntime.Instance.Data;
            if (!data.hasPet) { OpenMessage("ДОМА ПОКА НЕТ ПИТОМЦА", "Загляни в зоомагазин «Хвост и усы»."); return; }
            OpenPanel("УХОД ЗА ПИТОМЦЕМ");
            UiFactory.Label(panelContent, "PetInfo", data.petType + " «" + data.petName + "»\nСытость: " + Mathf.RoundToInt(100f - data.petHunger) + "/100\nНастроение: " + Mathf.RoundToInt(data.petMood) + "/100", new Vector2(650f, 110f), new Vector2(0f, 190f), 22, cream, TextAnchor.MiddleCenter);
            UiFactory.Button(panelContent, "FeedPet", "ПОКОРМИТЬ — 80 ₽", new Vector2(350f, 58f), new Vector2(0f, 75f), () =>
            {
                if (!GameRuntime.Instance.SpendMoney(80, "Корм для питомца")) { OpenMessage("НЕ ХВАТАЕТ ДЕНЕГ", "Корм стоит 80 ₽."); return; }
                data.petHunger = Mathf.Max(0f, data.petHunger - 45f); data.petMood = Mathf.Min(100f, data.petMood + 8f); GameRuntime.Instance.Save(); OpenPetCare();
            }, amber);
            UiFactory.Button(panelContent, "PlayPet", "ПОИГРАТЬ", new Vector2(350f, 58f), new Vector2(0f, 0f), () =>
            {
                data.petMood = Mathf.Min(100f, data.petMood + 18f); data.energy = Mathf.Max(0f, data.energy - 2f); GameRuntime.Instance.AdvanceMinutes(15); GameRuntime.Instance.Save(); OpenPetCare();
            });
            UiFactory.Button(panelContent, "Close", "ЗАКРЫТЬ", new Vector2(220f, 50f), new Vector2(0f, -100f), ClosePanel);
        }

        public void OpenGrocery()
        {
            OpenPanel("ПРОДУКТОВЫЙ МАГАЗИН «" + ShopRegistry.Grocery.displayName + "»");
            UiFactory.Label(panelContent, "GroceryDesc", "Выбери продукты. Они появятся в запасах холодильника.", new Vector2(680f, 50f), new Vector2(0f, 245f), 18, cream, TextAnchor.MiddleCenter);
            string[] names = { "Хлеб", "Яйца (упаковка)", "Макароны", "Вода", "Молоко" };
            int[] costs = { 55, 110, 75, 45, 95 };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                UiFactory.Button(panelContent, "Grocery_" + i, names[i] + " — " + costs[i] + " ₽", new Vector2(470f, 55f), new Vector2(0f, 160f - i * 68f), () =>
                {
                    if (!GameRuntime.Instance.SpendMoney(costs[index], names[index])) { OpenMessage("НЕ ХВАТАЕТ ДЕНЕГ", "Недостаточно средств."); return; }
                    switch (index)
                    {
                        case 0: dataAddBread(); break;
                        case 1: GameRuntime.Instance.Data.eggsCount += 6; break;
                        case 2: GameRuntime.Instance.Data.pastaCount += 1; break;
                        case 3: GameRuntime.Instance.Data.waterCount += 1; break;
                        case 4: GameRuntime.Instance.Data.milkCount += 1; break;
                    }
                    GameRuntime.Instance.Save();
                    OpenMessage("ПОКУПКА СОХРАНЕНА", "В холодильнике появились продукты: " + names[index] + ".");
                });
            }
            UiFactory.Button(panelContent, "Close", "ЗАКРЫТЬ", new Vector2(220f, 48f), new Vector2(0f, -220f), ClosePanel);
        }

        private void dataAddBread()
        {
            GameRuntime.Instance.Data.breadCount += 1;
        }

        private void OpenPanel(string title)
        {
            UiFactory.DestroyChildren(panelRoot.transform);
            panelRoot.SetActive(true);
            UiFactory.Panel(panelRoot.transform, "DialogCard", new Vector2(900f, 760f), Vector2.zero, card);
            panelContent = (RectTransform)panelRoot.transform.GetChild(0);
            UiFactory.Label(panelContent, "Title", title, new Vector2(820f, 60f), new Vector2(0f, 320f), 29, amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.InputBlocked = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            panelContent = null;
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.InputBlocked = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (GameRuntime.Instance != null) GameRuntime.Instance.Save();
        }

        private void SetStatus(string message)
        {
            OpenMessage("ИНФОРМАЦИЯ", message);
        }

        private static string FormatTime(int minuteOfDay)
        {
            return (minuteOfDay / 60).ToString("00") + ":" + (minuteOfDay % 60).ToString("00");
        }
    }
}

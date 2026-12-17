using UnityEngine;
using UnityEngine.UI;

namespace OtKassy.Game
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private Canvas canvas;
        private GameObject menuPanel;
        private GameObject creatorPanel;
        private InputField nameInput;
        private InputField ageInput;
        private string selectedGender = "Мужчина";
        private Text feedbackText;

        private readonly Color navy = new Color(0.035f, 0.075f, 0.105f, 0.98f);
        private readonly Color amber = new Color(0.91f, 0.62f, 0.28f, 1f);
        private readonly Color cream = new Color(0.94f, 0.91f, 0.82f, 1f);

        private void Start()
        {
            GameRuntime.EnsureRuntime();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            BuildMenu();
        }

        private void BuildMenu()
        {
            canvas = UiFactory.CreateCanvas("MainMenuCanvas", 50);
            UiFactory.Panel(canvas.transform, "Background", Vector2.zero, Vector2.zero, navy, true);

            // Decorative, original graphic treatment: warm window grid and restrained accent stripe.
            Image accent = UiFactory.Panel(canvas.transform, "AccentStripe", new Vector2(8f, 1080f), new Vector2(-590f, 0f), amber);
            accent.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            accent.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            for (int i = 0; i < 7; i++)
            {
                UiFactory.Panel(canvas.transform, "WindowGlow_" + i, new Vector2(145f, 82f), new Vector2(600f + (i % 3) * 170f, -205f + (i / 3) * 130f), new Color(0.95f, 0.62f, 0.29f, 0.10f));
            }

            UiFactory.Label(canvas.transform, "Eyebrow", "СИМУЛЯТОР ЖИЗНИ И КАРЬЕРЫ", new Vector2(700f, 36f), new Vector2(-365f, 245f), 18, amber, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Label(canvas.transform, "Title", "ОТ КАССЫ\nДО МИЛЛИОНА", new Vector2(720f, 190f), new Vector2(-330f, 105f), 58, cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Label(canvas.transform, "Subtitle", "Начни с обычной смены. Построй жизнь,\nо которой захочешь рассказывать.", new Vector2(690f, 92f), new Vector2(-330f, -45f), 24, new Color(0.73f, 0.79f, 0.78f), TextAnchor.MiddleLeft);

            menuPanel = new GameObject("MenuButtons");
            menuPanel.transform.SetParent(canvas.transform, false);
            UiFactory.Button(menuPanel.transform, "NewGame", "НОВАЯ ИГРА", new Vector2(350f, 66f), new Vector2(-390f, -185f), ShowCreator, amber).GetComponentInChildren<Text>().color = new Color(0.12f, 0.12f, 0.12f);
            Button continueButton = UiFactory.Button(menuPanel.transform, "Continue", "ПРОДОЛЖИТЬ", new Vector2(350f, 60f), new Vector2(-390f, -265f), ContinueGame);
            continueButton.interactable = GameSaveService.HasSave;
            UiFactory.Button(menuPanel.transform, "Settings", "НАСТРОЙКИ ЗВУКА", new Vector2(350f, 56f), new Vector2(-390f, -337f), ToggleSettings, new Color(0.12f, 0.20f, 0.25f));
            UiFactory.Button(menuPanel.transform, "Quit", "ВЫХОД", new Vector2(350f, 50f), new Vector2(-390f, -405f), Application.Quit, new Color(0.10f, 0.16f, 0.20f));

            feedbackText = UiFactory.Label(canvas.transform, "Feedback", "МОСКВА • СЛОЖНОСТЬ: СЛОЖНАЯ", new Vector2(900f, 40f), new Vector2(-330f, -485f), 16, new Color(0.60f, 0.68f, 0.68f), TextAnchor.MiddleLeft);
        }

        private void ShowCreator()
        {
            if (creatorPanel != null) Destroy(creatorPanel);
            creatorPanel = new GameObject("CharacterCreatorPanel");
            creatorPanel.transform.SetParent(canvas.transform, false);
            Image panel = UiFactory.Panel(creatorPanel.transform, "Card", new Vector2(760f, 760f), Vector2.zero, new Color(0.055f, 0.105f, 0.14f, 0.99f));
            panel.raycastTarget = true;
            UiFactory.Label(creatorPanel.transform, "Title", "СОЗДАНИЕ ПЕРСОНАЖА", new Vector2(680f, 70f), new Vector2(0f, 315f), 32, cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Label(creatorPanel.transform, "NameLabel", "Имя персонажа", new Vector2(590f, 36f), new Vector2(0f, 235f), 20, cream);
            nameInput = UiFactory.Input(creatorPanel.transform, "NameInput", "Например, Алексей", new Vector2(590f, 58f), new Vector2(0f, 190f), "Алексей");

            UiFactory.Label(creatorPanel.transform, "AgeLabel", "Возраст", new Vector2(590f, 36f), new Vector2(0f, 125f), 20, cream);
            ageInput = UiFactory.Input(creatorPanel.transform, "AgeInput", "Возраст от 18 до 65", new Vector2(590f, 58f), new Vector2(0f, 76f), "21");
            ageInput.contentType = InputField.ContentType.IntegerNumber;

            UiFactory.Label(creatorPanel.transform, "GenderLabel", "Пол", new Vector2(590f, 36f), new Vector2(0f, 25f), 20, cream);
            UiFactory.Button(creatorPanel.transform, "Male", "МУЖЧИНА", new Vector2(250f, 52f), new Vector2(-145f, -25f), () => selectedGender = "Мужчина", new Color(0.17f, 0.31f, 0.37f));
            UiFactory.Button(creatorPanel.transform, "Female", "ЖЕНЩИНА", new Vector2(250f, 52f), new Vector2(145f, -25f), () => selectedGender = "Женщина", new Color(0.17f, 0.31f, 0.37f));

            UiFactory.Label(creatorPanel.transform, "DifficultyLabel", "СЛОЖНОСТЬ", new Vector2(590f, 34f), new Vector2(0f, -105f), 20, amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Button(creatorPanel.transform, "Easy", "ЛЁГКАЯ", new Vector2(170f, 48f), new Vector2(-240f, -155f), () => ShowDifficultyMessage("ТЫ ЧЁ, СЛАБАК?! 😭"), new Color(0.22f, 0.25f, 0.26f));
            UiFactory.Button(creatorPanel.transform, "Normal", "НОРМАЛЬНАЯ", new Vector2(190f, 48f), new Vector2(0f, -155f), () => ShowDifficultyMessage("ТЫ ЧЁ, ЛОХ ЧТО ЛИ?! 💀"), new Color(0.22f, 0.25f, 0.26f));
            Button hard = UiFactory.Button(creatorPanel.transform, "Hard", "СЛОЖНАЯ ✓", new Vector2(170f, 48f), new Vector2(240f, -155f), () => ShowDifficultyMessage("Сложная сложность выбрана."), amber);
            hard.GetComponentInChildren<Text>().color = new Color(0.12f, 0.12f, 0.12f);
            Button hardcore = UiFactory.Button(creatorPanel.transform, "Hardcore", "ХАРДКОР — ЗАКРЫТ", new Vector2(350f, 44f), new Vector2(0f, -220f), null, new Color(0.11f, 0.17f, 0.20f));
            hardcore.interactable = false;
            UiFactory.Button(creatorPanel.transform, "Begin", "НАЧАТЬ ЖИЗНЬ", new Vector2(350f, 60f), new Vector2(0f, -292f), BeginGame, amber).GetComponentInChildren<Text>().color = new Color(0.12f, 0.12f, 0.12f);
            UiFactory.Button(creatorPanel.transform, "Back", "НАЗАД", new Vector2(180f, 42f), new Vector2(0f, -350f), () => Destroy(creatorPanel));
            feedbackText = UiFactory.Label(creatorPanel.transform, "CreatorFeedback", "Начать можно только на сложной сложности.", new Vector2(680f, 32f), new Vector2(0f, -390f), 16, amber, TextAnchor.MiddleCenter);
        }

        private void ShowDifficultyMessage(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }

        private void BeginGame()
        {
            string playerName = nameInput != null ? nameInput.text.Trim() : "Алексей";
            if (string.IsNullOrWhiteSpace(playerName)) playerName = "Игрок";
            GameRuntime.EnsureRuntime();
            int age = 21;
            if (ageInput != null && int.TryParse(ageInput.text, out int parsedAge)) age = Mathf.Clamp(parsedAge, 18, 65);
            GameRuntime.Instance.StartNewGame(playerName, age, selectedGender);
        }

        private void ContinueGame()
        {
            GameRuntime.EnsureRuntime();
            GameRuntime.Instance.ContinueGame();
        }

        private void ToggleSettings()
        {
            AudioListener.volume = AudioListener.volume > 0.5f ? 0.35f : 1f;
            if (feedbackText != null) feedbackText.text = "Громкость: " + Mathf.RoundToInt(AudioListener.volume * 100f) + "%";
        }
    }
}

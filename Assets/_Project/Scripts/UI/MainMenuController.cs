using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Original atmospheric main menu UI for Ot Kassy Do Million.
/// Built with Unity IMGUI so the prototype does not need external UI packages or assets.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    private enum Page { Main, Character, Difficulty, Settings }
    private Page page = Page.Main;

    private string playerName = "Игрок";
    private int playerAge = 18;
    private string gender = "Мужчина";
    private string notice = "Москва ждёт. Твоя история начинается с нуля.";
    private GameSaveData cachedSave;
    private float masterVolume;
    private bool fullscreen;

    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;
    private GUIStyle accentStyle;
    private GUIStyle boxStyle;
    private GUIStyle tileStyle;
    private GUIStyle smallStyle;
    private GUIStyle fieldStyle;
    private GUIStyle sideTitleStyle;
    private GUIStyle sideBodyStyle;
    private GUIStyle metricStyle;
    private GUIStyle topStyle;

    private Texture2D panelTexture;
    private Texture2D buttonTexture;
    private Texture2D accentTexture;
    private Texture2D hoverTexture;
    private Texture2D backgroundTexture;
    private Texture2D buildingTexture;
    private Texture2D windowTexture;
    private Texture2D snowTexture;
    private bool stylesReady;

    private static readonly Color Ink = new Color(0.025f, 0.055f, 0.085f, 0.97f);
    private static readonly Color Ice = new Color(0.72f, 0.84f, 0.88f, 1f);
    private static readonly Color Amber = new Color(0.91f, 0.66f, 0.34f, 1f);

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        masterVolume = PlayerPrefs.GetFloat("MasterVolume", 0.8f);
        fullscreen = PlayerPrefs.GetInt("Fullscreen", 0) == 1;
        Screen.fullScreen = fullscreen;
        AudioListener.volume = masterVolume;
        cachedSave = GameSaveSystem.Load();
    }

    private Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private Texture2D MakeSkyTexture()
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        for (int y = 0; y < size; y++)
        {
            float t = 1f - y / (float)(size - 1);
            Color top = new Color(0.025f, 0.055f, 0.095f);
            Color horizon = new Color(0.19f, 0.29f, 0.37f);
            Color rowColor = Color.Lerp(top, horizon, Mathf.SmoothStep(0f, 1f, t));
            for (int x = 0; x < size; x++)
            {
                float glow = Mathf.Clamp01(1f - Mathf.Abs(x / (float)(size - 1) - 0.74f) * 2.2f);
                Color pixel = Color.Lerp(rowColor, new Color(0.34f, 0.28f, 0.23f), glow * Mathf.Pow(t, 2f) * 0.22f);
                float grain = Mathf.Sin((x * 17 + y * 31) * 0.13f) * 0.006f;
                texture.SetPixel(x, y, new Color(Mathf.Clamp01(pixel.r + grain), Mathf.Clamp01(pixel.g + grain), Mathf.Clamp01(pixel.b + grain), 1f));
            }
        }
        texture.Apply();
        return texture;
    }

    private void EnsureStyles()
    {
        if (stylesReady) return;

        panelTexture = MakeTexture(new Color(0.025f, 0.055f, 0.085f, 0.96f));
        buttonTexture = MakeTexture(new Color(0.10f, 0.17f, 0.22f, 0.98f));
        accentTexture = MakeTexture(Amber);
        hoverTexture = MakeTexture(new Color(0.18f, 0.29f, 0.34f, 1f));
        buildingTexture = MakeTexture(new Color(0.025f, 0.065f, 0.095f, 0.94f));
        windowTexture = MakeTexture(new Color(0.96f, 0.65f, 0.32f, 0.88f));
        snowTexture = MakeTexture(new Color(0.88f, 0.94f, 0.98f, 0.62f));
        backgroundTexture = MakeSkyTexture();

        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = panelTexture;
        boxStyle.border = new RectOffset(2, 2, 2, 2);
        boxStyle.padding = new RectOffset(26, 26, 22, 22);

        tileStyle = new GUIStyle(GUI.skin.box);
        tileStyle.normal.background = buttonTexture;
        tileStyle.border = new RectOffset(2, 2, 2, 2);
        tileStyle.padding = new RectOffset(10, 10, 8, 8);

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 31;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleLeft;
        titleStyle.wordWrap = true;
        titleStyle.normal.textColor = Color.white;

        subtitleStyle = new GUIStyle(GUI.skin.label);
        subtitleStyle.fontSize = 13;
        subtitleStyle.alignment = TextAnchor.MiddleLeft;
        subtitleStyle.wordWrap = true;
        subtitleStyle.normal.textColor = Ice;

        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 16;
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.normal.textColor = new Color(0.92f, 0.95f, 0.96f);

        smallStyle = new GUIStyle(GUI.skin.label);
        smallStyle.fontSize = 12;
        smallStyle.alignment = TextAnchor.MiddleLeft;
        smallStyle.wordWrap = true;
        smallStyle.normal.textColor = new Color(0.65f, 0.77f, 0.82f);

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 14;
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.alignment = TextAnchor.MiddleLeft;
        buttonStyle.normal.background = buttonTexture;
        buttonStyle.hover.background = hoverTexture;
        buttonStyle.active.background = accentTexture;
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.hover.textColor = Color.white;
        buttonStyle.padding = new RectOffset(18, 14, 8, 8);
        buttonStyle.fixedHeight = 48f;

        accentStyle = new GUIStyle(buttonStyle);
        accentStyle.normal.background = accentTexture;
        accentStyle.hover.background = hoverTexture;
        accentStyle.normal.textColor = new Color(0.07f, 0.10f, 0.12f);
        accentStyle.hover.textColor = Color.white;
        accentStyle.fixedHeight = 54f;

        fieldStyle = new GUIStyle(GUI.skin.textField);
        fieldStyle.fontSize = 17;
        fieldStyle.padding = new RectOffset(10, 10, 8, 8);
        fieldStyle.normal.background = buttonTexture;
        fieldStyle.normal.textColor = Color.white;
        fieldStyle.focused.textColor = Color.white;

        sideTitleStyle = new GUIStyle(GUI.skin.label);
        sideTitleStyle.fontSize = 23;
        sideTitleStyle.fontStyle = FontStyle.Bold;
        sideTitleStyle.wordWrap = true;
        sideTitleStyle.normal.textColor = Color.white;

        sideBodyStyle = new GUIStyle(GUI.skin.label);
        sideBodyStyle.fontSize = 14;
        sideBodyStyle.wordWrap = true;
        sideBodyStyle.normal.textColor = new Color(0.78f, 0.86f, 0.89f);

        metricStyle = new GUIStyle(GUI.skin.label);
        metricStyle.fontSize = 19;
        metricStyle.fontStyle = FontStyle.Bold;
        metricStyle.normal.textColor = Amber;

        topStyle = new GUIStyle(GUI.skin.label);
        topStyle.fontSize = 12;
        topStyle.fontStyle = FontStyle.Bold;
        topStyle.normal.textColor = new Color(0.84f, 0.90f, 0.93f);

        stylesReady = true;
    }

    private void OnDestroy()
    {
        DestroyTexture(panelTexture);
        DestroyTexture(buttonTexture);
        DestroyTexture(accentTexture);
        DestroyTexture(hoverTexture);
        DestroyTexture(backgroundTexture);
        DestroyTexture(buildingTexture);
        DestroyTexture(windowTexture);
        DestroyTexture(snowTexture);
        DestroyTexture(bandTexture);
    }

    private void DestroyTexture(Texture2D texture)
    {
        if (texture != null) Destroy(texture);
    }

    private void OnGUI()
    {
        EnsureStyles();
        float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 810f);
        scale = Mathf.Clamp(scale, 0.62f, 1.12f);
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        float w = Screen.width / scale;
        float h = Screen.height / scale;
        DrawAtmosphericBackground(w, h);
        DrawTopBar(w);

        float margin = 68f;
        float gap = 28f;
        float leftWidth = Mathf.Clamp(w * 0.43f, 540f, 625f);
        float rightWidth = w - margin * 2f - gap - leftWidth;
        float panelY = 104f;
        float panelH = h - 164f;
        if (rightWidth < 420f)
        {
            leftWidth = w - margin * 2f;
            rightWidth = 0f;
        }

        Rect leftRect = new Rect(margin, panelY, leftWidth, panelH);
        GUI.Box(leftRect, GUIContent.none, boxStyle);
        GUILayout.BeginArea(new Rect(leftRect.x + 34f, leftRect.y + 26f, leftRect.width - 68f, leftRect.height - 52f));
        if (page == Page.Main) DrawMainPage();
        else if (page == Page.Character) DrawCharacterPage();
        else if (page == Page.Difficulty) DrawDifficultyPage();
        else DrawSettingsPage();
        GUILayout.EndArea();

        if (rightWidth > 0f)
        {
            Rect rightRect = new Rect(margin + leftWidth + gap, panelY, rightWidth, panelH);
            GUI.Box(rightRect, GUIContent.none, boxStyle);
            DrawSideCard(rightRect, h);
        }

        DrawBottomBar(w, h);
        GUI.matrix = oldMatrix;
    }

    private void DrawAtmosphericBackground(float width, float height)
    {
        GUI.DrawTexture(new Rect(0f, 0f, width, height), backgroundTexture, ScaleMode.StretchToFill);
        float horizon = height * 0.68f;
        float[] x = { 0.00f, 0.06f, 0.16f, 0.28f, 0.39f, 0.52f, 0.65f, 0.77f, 0.89f };
        float[] widths = { 0.10f, 0.12f, 0.09f, 0.14f, 0.10f, 0.12f, 0.10f, 0.13f, 0.11f };
        float[] heights = { 0.22f, 0.34f, 0.27f, 0.39f, 0.24f, 0.32f, 0.43f, 0.29f, 0.36f };
        for (int i = 0; i < x.Length; i++)
        {
            float bx = x[i] * width;
            float bw = widths[i] * width;
            float bh = heights[i] * height;
            GUI.DrawTexture(new Rect(bx, horizon - bh, bw, bh + height * 0.34f), buildingTexture);
            int rows = Mathf.Max(2, Mathf.FloorToInt(bh / 35f));
            int cols = Mathf.Max(2, Mathf.FloorToInt(bw / 28f));
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    if (((row * 7 + col * 3 + i) % 5) != 0) continue;
                    float wx = bx + 10f + col * 23f;
                    float wy = horizon - bh + 12f + row * 28f;
                    GUI.DrawTexture(new Rect(wx, wy, 7f, 10f), windowTexture);
                }
            }
        }

        GUI.DrawTexture(new Rect(0f, horizon + height * 0.24f, width, height * 0.10f), MakeCachedBandTexture());
        for (int i = 0; i < 80; i++)
        {
            float px = Mathf.Repeat(i * 83.17f + 19f, width);
            float py = Mathf.Repeat(i * 47.31f + 11f, height * 0.88f);
            float size = 1.2f + (i % 3) * 0.65f;
            GUI.DrawTexture(new Rect(px, py, size, size), snowTexture);
        }
    }

    private Texture2D bandTexture;
    private Texture2D MakeCachedBandTexture()
    {
        if (bandTexture == null) bandTexture = MakeTexture(new Color(0.40f, 0.48f, 0.51f, 0.22f));
        return bandTexture;
    }

    private void DrawTopBar(float width)
    {
        GUI.Label(new Rect(68f, 30f, 420f, 24f), "ОТ КАССЫ ДО МИЛЛИОНА  /  МОСКВА", topStyle);
        GUI.Label(new Rect(width - 390f, 30f, 322f, 24f), "СИМУЛЯТОР ЖИЗНИ  •  ОДИНОЧНАЯ ИГРА", smallStyle);
        GUI.DrawTexture(new Rect(68f, 66f, width - 136f, 1f), buttonTexture);
    }

    private void DrawBottomBar(float width, float height)
    {
        GUI.Label(new Rect(68f, height - 38f, width - 136f, 20f), "ЗИМНИЙ РАЙОН  •  ПЕРВАЯ СМЕНА  •  ПЕРВАЯ ИСТОРИЯ", smallStyle);
    }

    private void DrawSideCard(Rect rect, float height)
    {
        float x = rect.x + 34f;
        float y = rect.y + 32f;
        float contentWidth = rect.width - 68f;
        GUI.Label(new Rect(x, y, contentWidth, 20f), page == Page.Main ? "СЕГОДНЯ В ГОРОДЕ" : "ТВОЯ ИСТОРИЯ", smallStyle);
        y += 34f;

        if (page == Page.Main)
        {
            GUI.Label(new Rect(x, y, contentWidth, 72f), "Москва.\nЗима. Начало пути.", sideTitleStyle);
            y += 92f;
            GUI.Label(new Rect(x, y, contentWidth, 62f), "Сначала — маленькая квартира и простая работа. Потом — собственный канал, любимые места и жизнь, которую ты построишь сам.", sideBodyStyle);
            y += 93f;
            DrawMetricCard(new Rect(x, y, contentWidth, 86f), "СТАРТ", "0 ₽", "Начальный капитал", "Всё начинается с первой смены.");
            y += 104f;
            DrawMetricCard(new Rect(x, y, contentWidth, 86f), "ПЕРВАЯ ЦЕЛЬ", "2 000 ₽", "Оплата полной смены", "Стабильный заработок — первый шаг к свободе.");
            y += 105f;
            GUI.Label(new Rect(x, y, contentWidth, 60f), "НАСТРОЕНИЕ МИРА", sideBodyStyle);
            GUI.Label(new Rect(x, y + 23f, contentWidth, 45f), "Снег на тротуарах. Тёплые окна. Люди спешат по своим делам.", smallStyle);
        }
        else if (page == Page.Character)
        {
            GUI.Label(new Rect(x, y, contentWidth, 62f), "Не нужно быть известным, чтобы начать.", sideTitleStyle);
            y += 82f;
            GUI.Label(new Rect(x, y, contentWidth, 100f), "Твоя история начинается с обычного человека. Выбери имя, возраст и основные данные. Подробный внешний вид добавим в отдельном 3D-редакторе.", sideBodyStyle);
            y += 128f;
            DrawMetricCard(new Rect(x, y, contentWidth, 86f), "ВОЗРАСТ", playerAge + " ЛЕТ", "Доступный диапазон", "От 18 до 65 лет.");
            y += 108f;
            DrawMetricCard(new Rect(x, y, contentWidth, 86f), "ПОЛ", gender.ToUpperInvariant(), "Настраивается", "Изменить можно на предыдущем экране.");
        }
        else if (page == Page.Difficulty)
        {
            GUI.Label(new Rect(x, y, contentWidth, 72f), "Лёгких историй не будет.", sideTitleStyle);
            y += 90f;
            GUI.Label(new Rect(x, y, contentWidth, 120f), "Только сложный старт. Деньги придётся зарабатывать, за состоянием — следить, а решения будут иметь последствия.", sideBodyStyle);
            y += 145f;
            DrawMetricCard(new Rect(x, y, contentWidth, 86f), "ВЫБРАННЫЙ ПУТЬ", "СЛОЖНЫЙ", "Доступен сейчас", "Хардкор откроется после испытаний.");
        }
        else
        {
            GUI.Label(new Rect(x, y, contentWidth, 62f), "Настрой игру под себя.", sideTitleStyle);
            y += 82f;
            GUI.Label(new Rect(x, y, contentWidth, 110f), "Громкость и режим экрана сохраняются между запусками. Остальные настройки добавим по мере развития прототипа.", sideBodyStyle);
        }
    }

    private void DrawMetricCard(Rect rect, string eyebrow, string value, string title, string description)
    {
        GUI.Box(rect, GUIContent.none, tileStyle);
        GUI.Label(new Rect(rect.x + 14f, rect.y + 8f, rect.width - 28f, 16f), eyebrow, smallStyle);
        GUI.Label(new Rect(rect.x + 14f, rect.y + 27f, rect.width - 28f, 26f), value, metricStyle);
        GUI.Label(new Rect(rect.x + 14f, rect.y + 55f, rect.width - 28f, 16f), title, topStyle);
        GUI.Label(new Rect(rect.x + 14f, rect.y + 70f, rect.width - 28f, 14f), description, smallStyle);
    }

    private void DrawMainPage()
    {
        GUILayout.Space(10f);
        GUILayout.Label("ТВОЯ ЖИЗНЬ.\nТВОИ ПРАВИЛА.", titleStyle, GUILayout.Height(92f));
        GUILayout.Label("ЖИЗНЬ  /  РАБОТА  /  БЛОГИНГ", subtitleStyle, GUILayout.Height(25f));
        GUILayout.Space(18f);

        if (GameSaveSystem.HasSave)
        {
            notice = cachedSave != null
                ? "Сохранение: " + cachedSave.playerName + " • " + cachedSave.money.ToString("N0") + " ₽"
                : "Сохранение найдено, но его не удалось прочитать.";
        }
        else notice = "Ты начинаешь с нуля. Первая работа уже ждёт.";

        GUILayout.Label(notice, smallStyle, GUILayout.Height(38f));
        GUILayout.Space(16f);
        if (GUILayout.Button("  НОВАЯ ИГРА       →", accentStyle))
        {
            playerName = "Игрок";
            playerAge = 18;
            gender = "Мужчина";
            notice = "";
            page = Page.Character;
        }

        GUI.enabled = GameSaveSystem.HasSave;
        if (GUILayout.Button("  ПРОДОЛЖИТЬ ИСТОРИЮ       ↗", buttonStyle))
        {
            GameSaveData saved = GameSaveSystem.Load();
            if (saved != null)
            {
                GameSession.SetData(saved);
                string targetScene = string.IsNullOrEmpty(saved.currentScene) ? "Apartment" : saved.currentScene;
                if (targetScene != "Apartment" && targetScene != "MoscowStreet" && targetScene != "FastFood")
                    targetScene = "Apartment";
                SceneManager.LoadScene(targetScene);
            }
        }
        GUI.enabled = true;

        if (GUILayout.Button("  НАСТРОЙКИ", buttonStyle)) page = Page.Settings;
        if (GUILayout.Button("  ВЫХОД", buttonStyle)) QuitGame();
        GUILayout.FlexibleSpace();
        GUILayout.Label("ПЕРВЫЙ ШАГ — САМОЕ СЛОЖНОЕ", smallStyle, GUILayout.Height(24f));
    }

    private void DrawCharacterPage()
    {
        GUILayout.Space(10f);
        GUILayout.Label("СОЗДАНИЕ\nПЕРСОНАЖА", titleStyle, GUILayout.Height(90f));
        GUILayout.Label("ТВОЯ ИСТОРИЯ НАЧИНАЕТСЯ ЗДЕСЬ", subtitleStyle, GUILayout.Height(26f));
        GUILayout.Space(20f);
        GUILayout.Label("ИМЯ И ФАМИЛИЯ", labelStyle);
        playerName = GUILayout.TextField(playerName, fieldStyle, GUILayout.Height(42f));
        GUILayout.Space(12f);
        GUILayout.Label("ВОЗРАСТ: " + playerAge + " ЛЕТ", labelStyle);
        playerAge = Mathf.RoundToInt(GUILayout.HorizontalSlider(playerAge, 18f, 65f));
        GUILayout.Space(12f);
        GUILayout.Label("ПОЛ", labelStyle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(gender == "Мужчина" ? "✓ МУЖЧИНА" : "МУЖЧИНА", gender == "Мужчина" ? accentStyle : buttonStyle, GUILayout.Height(42f))) gender = "Мужчина";
        if (GUILayout.Button(gender == "Женщина" ? "✓ ЖЕНЩИНА" : "ЖЕНЩИНА", gender == "Женщина" ? accentStyle : buttonStyle, GUILayout.Height(42f))) gender = "Женщина";
        GUILayout.EndHorizontal();
        GUILayout.Space(15f);
        GUILayout.Label("Внешность и одежду добавим в расширенном 3D-редакторе. Сейчас задаём основу персонажа.", smallStyle, GUILayout.Height(45f));
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("НАЗАД", buttonStyle)) page = Page.Main;
        if (GUILayout.Button("ДАЛЕЕ  →", accentStyle))
        {
            playerName = string.IsNullOrWhiteSpace(playerName) ? "Игрок" : playerName.Trim();
            page = Page.Difficulty;
        }
        GUILayout.EndHorizontal();
    }

    private void DrawDifficultyPage()
    {
        GUILayout.Space(10f);
        GUILayout.Label("ВЫБОР\nСЛОЖНОСТИ", titleStyle, GUILayout.Height(90f));
        GUILayout.Label("НАЧИНАЕМ С НУЛЯ. БЕЗ ПОБЛАЖЕК.", subtitleStyle, GUILayout.Height(26f));
        GUILayout.Space(23f);
        if (GUILayout.Button("  ЛЁГКАЯ", buttonStyle)) notice = "ТЫ ЧЁ, СЛАБАК?! 😭";
        if (GUILayout.Button("  НОРМАЛЬНАЯ", buttonStyle)) notice = "ТЫ ЧЁ, ЛОХ ЧТО ЛИ?! 💀";
        GUILayout.Space(8f);
        if (GUILayout.Button("  СЛОЖНАЯ — НАЧАТЬ ИГРУ       →", accentStyle)) StartNewGame("Сложная");

        bool hardcoreUnlocked = PlayerPrefs.GetInt("HardcoreUnlocked", 0) == 1;
        GUI.enabled = hardcoreUnlocked;
        if (GUILayout.Button(hardcoreUnlocked ? "  ХАРДКОР" : "  ХАРДКОР — ЗАКРЫТО", buttonStyle))
        {
            if (hardcoreUnlocked) StartNewGame("Хардкор");
        }
        GUI.enabled = true;

        GUILayout.Space(18f);
        GUILayout.Label(string.IsNullOrEmpty(notice) ? "Хардкор откроется после игровых испытаний." : notice, labelStyle, GUILayout.Height(54f));
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("НАЗАД", buttonStyle)) page = Page.Character;
    }

    private void DrawSettingsPage()
    {
        GUILayout.Space(18f);
        GUILayout.Label("НАСТРОЙКИ", titleStyle, GUILayout.Height(60f));
        GUILayout.Label("НЕСКОЛЬКО ПАРАМЕТРОВ ДЛЯ КОМФОРТНОЙ ИГРЫ", subtitleStyle, GUILayout.Height(26f));
        GUILayout.Space(30f);
        GUILayout.Label("ГРОМКОСТЬ: " + Mathf.RoundToInt(masterVolume * 100f) + "%", labelStyle);
        float nextVolume = GUILayout.HorizontalSlider(masterVolume, 0f, 1f);
        if (!Mathf.Approximately(nextVolume, masterVolume))
        {
            masterVolume = nextVolume;
            AudioListener.volume = masterVolume;
            PlayerPrefs.SetFloat("MasterVolume", masterVolume);
        }
        GUILayout.Space(22f);
        bool nextFullscreen = GUILayout.Toggle(fullscreen, "Полноэкранный режим");
        if (nextFullscreen != fullscreen)
        {
            fullscreen = nextFullscreen;
            Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt("Fullscreen", fullscreen ? 1 : 0);
        }
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("СОХРАНИТЬ И НАЗАД", accentStyle))
        {
            PlayerPrefs.Save();
            page = Page.Main;
        }
    }

    private void StartNewGame(string selectedDifficulty)
    {
        GameSaveData data = new GameSaveData();
        data.playerName = playerName;
        data.age = playerAge;
        data.gender = gender;
        data.difficulty = selectedDifficulty;
        data.money = 0;
        data.day = 1;
        data.minuteOfDay = 8 * 60;
        GameSession.SetData(data);
        cachedSave = data;
        SceneManager.LoadScene("Apartment");
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

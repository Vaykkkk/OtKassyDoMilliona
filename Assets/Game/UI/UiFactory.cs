using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace OtKassy.Game
{
    internal static class UiFactory
    {
        private static Font cachedFont;

        public static Font Font
        {
            get
            {
                if (cachedFont != null) return cachedFont;

                // Unity 6: use the supported built-in runtime font.
                try
                {
                    cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                catch (System.Exception exception)
                {
                    Debug.LogError("[От кассы до миллиона] Не удалось загрузить LegacyRuntime.ttf: " + exception.Message);
                    cachedFont = null;
                }

                if (cachedFont == null)
                    Debug.LogError("[От кассы до миллиона] Встроенный шрифт LegacyRuntime.ttf недоступен. Проверь установку Unity Editor.");

                return cachedFont;
            }
        }

        public static Canvas CreateCanvas(string name, int sortingOrder = 20)
        {
            GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            EnsureInputSystemEventSystem();
            return canvas;
        }

        private static void EnsureInputSystemEventSystem()
        {
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventObject = new GameObject("EventSystem", typeof(EventSystem));
                eventSystem = eventObject.GetComponent<EventSystem>();
                eventObject.AddComponent<InputSystemUIInputModule>();
                Object.DontDestroyOnLoad(eventObject);
            }
            else
            {
                StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
                if (legacyModule != null)
                {
                    legacyModule.enabled = false;
                    Object.Destroy(legacyModule);
                }

                InputSystemUIInputModule modernModule = eventSystem.GetComponent<InputSystemUIInputModule>();
                if (modernModule == null)
                    modernModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();

                modernModule.enabled = true;
            }

            eventSystem.sendNavigationEvents = true;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 anchoredPosition, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            return rect;
        }

        public static Image Panel(Transform parent, string name, Vector2 size, Vector2 anchoredPosition, Color color, bool stretch = false)
        {
            RectTransform rect = Rect(parent, name, size, anchoredPosition,
                stretch ? Vector2.zero : new Vector2(0.5f, 0.5f),
                stretch ? Vector2.one : new Vector2(0.5f, 0.5f));
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Label(Transform parent, string name, string value, Vector2 size, Vector2 position, int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            RectTransform rect = Rect(parent, name, size, position, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Font;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button Button(Transform parent, string name, string caption, Vector2 size, Vector2 position, UnityEngine.Events.UnityAction onClick, Color? color = null)
        {
            RectTransform rect = Rect(parent, name, size, position, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color ?? new Color(0.16f, 0.27f, 0.34f, 0.98f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = image.color;
            colors.highlightedColor = Color.Lerp(image.color, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(image.color, Color.black, 0.2f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            Text label = Label(rect, "Caption", caption, size - new Vector2(18f, 8f), Vector2.zero, 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(9f, 4f);
            label.rectTransform.offsetMax = new Vector2(-9f, -4f);
            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        public static InputField Input(Transform parent, string name, string placeholder, Vector2 size, Vector2 position, string initialValue = "")
        {
            RectTransform rect = Rect(parent, name, size, position, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            Image background = rect.gameObject.AddComponent<Image>();
            background.color = new Color(0.94f, 0.95f, 0.94f, 1f);
            InputField field = rect.gameObject.AddComponent<InputField>();
            field.targetGraphic = background;

            Text valueText = Label(rect, "Value", initialValue, size - new Vector2(24f, 10f), Vector2.zero, 21, new Color(0.10f, 0.15f, 0.18f), TextAnchor.MiddleLeft);
            valueText.rectTransform.anchorMin = Vector2.zero;
            valueText.rectTransform.anchorMax = Vector2.one;
            valueText.rectTransform.offsetMin = new Vector2(12f, 3f);
            valueText.rectTransform.offsetMax = new Vector2(-12f, -3f);

            Text placeholderText = Label(rect, "Placeholder", placeholder, size - new Vector2(24f, 10f), Vector2.zero, 19, new Color(0.42f, 0.48f, 0.5f), TextAnchor.MiddleLeft);
            placeholderText.rectTransform.anchorMin = Vector2.zero;
            placeholderText.rectTransform.anchorMax = Vector2.one;
            placeholderText.rectTransform.offsetMin = new Vector2(12f, 3f);
            placeholderText.rectTransform.offsetMax = new Vector2(-12f, -3f);
            field.textComponent = valueText;
            field.placeholder = placeholderText;
            field.text = initialValue;
            return field;
        }

        public static void DestroyChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}

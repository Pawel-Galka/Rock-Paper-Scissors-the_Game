using System.Text;
using TheRPS.Networking;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class ChatBox : MonoBehaviour
    {
        private const string AccentHex = "#EA580C";
        private const string OtherHex = "#F2E6D0";
        private const string GreyHex = "#A1A1A1";

        private RectTransform root;
        private CanvasGroup group;
        private RectTransform viewport;
        private TextMeshProUGUI messagesText;
        private TMP_InputField input;
        private CanvasGroup inputGroup;

        private RectTransform topLimit;
        private RectTransform bottomLimit;
        private RectTransform leftLimit;
        private float width;
        private float fallbackHeight;
        private float gap;
        private string localName;

        private bool open;
        private float visibleUntil;
        private int shownCount = -1;
        private bool closeRequestedThisFrame;

        public float ShowSeconds { get; set; } = 7f;

        public static ChatBox Create(Canvas canvas, TMP_FontAsset font, string localName,
            RectTransform topLimit, RectTransform bottomLimit, RectTransform leftLimit,
            float width = 460f, float fallbackHeight = 320f, float gap = 14f, Color? background = null)
        {
            var go = new GameObject("Chat", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            ChatBox chat = go.AddComponent<ChatBox>();
            chat.topLimit = topLimit;
            chat.bottomLimit = bottomLimit;
            chat.leftLimit = leftLimit != null ? leftLimit : bottomLimit != null ? bottomLimit : topLimit;
            chat.width = width;
            chat.fallbackHeight = fallbackHeight;
            chat.gap = gap;
            chat.localName = localName;
            chat.Build(font);
            if (background.HasValue) chat.GetComponent<Image>().color = background.Value;
            return chat;
        }

        public static TMP_FontAsset FindFont(Transform root, string part)
        {
            TMP_FontAsset any = null;
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.font == null) continue;
                if (text.font.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0) return text.font;
                if (any == null) any = text.font;
            }
            return any;
        }

        public string LocalName
        {
            get => localName;
            set => localName = value;
        }

        private void Build(TMP_FontAsset font)
        {
            root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            Image background = gameObject.AddComponent<Image>();
            background.color = new Color(0.02f, 0.02f, 0.03f, 0.45f);
            background.raycastTarget = true;

            Image line = NewImage("Accent", root, new Color(0.918f, 0.345f, 0.047f, 0.9f));
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(0f, 1f);
            line.rectTransform.pivot = new Vector2(0f, 0.5f);
            line.rectTransform.sizeDelta = new Vector2(3f, 0f);

            viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(root, false);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(16f, 52f);
            viewport.offsetMax = new Vector2(-12f, -10f);

            messagesText = NewText("Messages", viewport, font, 17f, TextAlignmentOptions.BottomLeft);
            RectTransform messagesRect = messagesText.rectTransform;
            messagesRect.anchorMin = new Vector2(0f, 0f);
            messagesRect.anchorMax = new Vector2(1f, 0f);
            messagesRect.pivot = new Vector2(0.5f, 0f);
            messagesRect.anchoredPosition = Vector2.zero;
            messagesText.textWrappingMode = TextWrappingModes.Normal;
            messagesText.lineSpacing = 6f;

            var inputObject = new GameObject("Input", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            RectTransform inputRect = inputObject.GetComponent<RectTransform>();
            inputRect.SetParent(root, false);
            inputRect.anchorMin = new Vector2(0f, 0f);
            inputRect.anchorMax = new Vector2(1f, 0f);
            inputRect.pivot = new Vector2(0.5f, 0f);
            inputRect.offsetMin = new Vector2(10f, 8f);
            inputRect.offsetMax = new Vector2(-8f, 44f);
            inputObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            inputGroup = inputObject.GetComponent<CanvasGroup>();

            var area = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            area.SetParent(inputRect, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(12f, 4f);
            area.offsetMax = new Vector2(-12f, -4f);

            TextMeshProUGUI placeholder = NewText("Placeholder", area, font, 16f, TextAlignmentOptions.MidlineLeft);
            Stretch(placeholder.rectTransform);
            placeholder.text = "ENTER  SEND   ·   ESC  CLOSE";
            placeholder.color = new Color(1f, 1f, 1f, 0.35f);
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;
            placeholder.overflowMode = TextOverflowModes.Ellipsis;
            placeholder.fontStyle = FontStyles.Normal;

            TextMeshProUGUI typed = NewText("Text", area, font, 16f, TextAlignmentOptions.MidlineLeft);
            Stretch(typed.rectTransform);
            typed.textWrappingMode = TextWrappingModes.NoWrap;
            typed.richText = false;

            input = inputObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = typed;
            input.placeholder = placeholder;
            input.fontAsset = font;
            input.pointSize = 16f;
            input.characterLimit = ChatService.MaxMessageLength;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.richText = false;
            input.caretColor = new Color(0.918f, 0.345f, 0.047f, 1f);
            input.customCaretColor = true;
            input.selectionColor = new Color(0.918f, 0.345f, 0.047f, 0.35f);
            input.onSubmit.AddListener(OnSubmit);
            input.restoreOriginalTextOnEscape = false;
            SetInputVisible(false);

            ApplyCasinoLook(background, line, inputObject.GetComponent<Image>());
        }

        private void ApplyCasinoLook(Image background, Image accent, Image inputBackground)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            Image style = null;
            foreach (Image image in canvas.rootCanvas.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "Casino Fill" && image.sprite != null && !image.transform.IsChildOf(transform))
                {
                    style = image;
                    break;
                }
            }

            if (style == null) return;
            foreach (Image image in new[] { background, inputBackground })
            {
                image.sprite = style.sprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 2.6f;
            }

            accent.sprite = style.sprite;
            accent.type = Image.Type.Sliced;
            accent.pixelsPerUnitMultiplier = 10f;
            accent.color = new Color(1f, 0.86f, 0.52f, 0.9f);
            accent.rectTransform.anchoredPosition = new Vector2(5f, 0f);
            accent.rectTransform.sizeDelta = new Vector2(3f, -20f);
        }

        private void OnEnable()
        {
            ChatService.MessageReceived += OnMessage;
        }

        private void OnDisable()
        {
            ChatService.MessageReceived -= OnMessage;
            if (open) ChatService.IsTyping = false;
            ChatService.SetLocalTyping(false, localName);
        }

        private void Update()
        {
            ChatService.EnsureRegistered();
            closeRequestedThisFrame = false;

            if (!ChatService.IsConnected && open) Close();

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                bool enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
                if (open && keyboard.escapeKey.wasPressedThisFrame)
                {
                    Close();
                }
                else if (!open && enter && ChatService.IsConnected && !OtherInputFocused())
                {
                    Open();
                }
            }

            if (ChatService.History.Count != shownCount) RefreshMessages();

            float target = open || Time.unscaledTime < visibleUntil ? 1f : 0f;
            float speed = target > group.alpha ? 8f : 1.5f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * speed);
            group.blocksRaycasts = open;
            group.interactable = open;

            ChatService.SetLocalTyping(open && !string.IsNullOrEmpty(input.text), localName);
        }

        private void LateUpdate()
        {
            Layout();

            if (open && focusFrames > 0)
            {
                focusFrames--;
                if (!input.isFocused)
                {
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(input.gameObject);
                    input.ActivateInputField();
                }
            }

            EventSystem system = EventSystem.current;
            GameObject selected = system != null ? system.currentSelectedGameObject : null;
            if (selected != null && !selected.TryGetComponent(out TMP_InputField _) && !selected.TryGetComponent(out InputField _) &&
                selected.TryGetComponent(out Selectable _))
            {
                system.SetSelectedGameObject(null);
            }
        }

        public void Open()
        {
            open = true;
            openedFrame = Time.frameCount;
            ChatService.IsTyping = true;

            group.interactable = true;
            group.blocksRaycasts = true;
            SetInputVisible(true);
            input.text = string.Empty;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(input.gameObject);
            input.ActivateInputField();
            focusFrames = 5;
        }

        private int focusFrames;
        private int openedFrame = -1;

        private void Close()
        {
            if (!open) return;
            open = false;
            closeRequestedThisFrame = true;
            ChatService.IsTyping = false;
            input.text = string.Empty;
            input.DeactivateInputField();
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == input.gameObject)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            SetInputVisible(false);
            visibleUntil = Time.unscaledTime + 2f;
        }

        private void OnSubmit(string text)
        {
            if (!open || closeRequestedThisFrame) return;

            if (Time.frameCount - openedFrame <= 1 && string.IsNullOrWhiteSpace(text))
            {
                input.ActivateInputField();
                return;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                Close();
                return;
            }

            if (!ChatService.Send(localName, text))
            {
                AddLocalNote("NOT CONNECTED  ·  THE MESSAGE WAS NOT SENT");
            }

            input.text = string.Empty;
            input.ActivateInputField();
            focusFrames = 3;
        }

        private void OnMessage(ChatMessage message)
        {
            visibleUntil = Time.unscaledTime + ShowSeconds;
        }

        private string localNote;

        private void AddLocalNote(string note)
        {
            localNote = note;
            shownCount = -1;
        }

        private static bool OtherInputFocused()
        {
            EventSystem system = EventSystem.current;
            GameObject selected = system != null ? system.currentSelectedGameObject : null;
            if (selected == null) return false;
            return selected.TryGetComponent(out TMP_InputField field) && field.isFocused ||
                   selected.TryGetComponent(out InputField legacy) && legacy.isFocused;
        }

        private void RefreshMessages()
        {
            shownCount = ChatService.History.Count;
            NetworkManager manager = NetworkManager.Singleton;
            ulong me = manager != null ? manager.LocalClientId : ulong.MaxValue;

            var builder = new StringBuilder();
            foreach (ChatMessage message in ChatService.History)
            {
                if (builder.Length > 0) builder.Append('\n');
                string color = message.SenderId == me ? AccentHex : OtherHex;
                builder.Append("<color=").Append(color).Append('>').Append(Escape(message.Sender.ToUpperInvariant()))
                    .Append(":</color> ").Append(Escape(message.Text));
            }

            if (!string.IsNullOrEmpty(localNote))
            {
                if (builder.Length > 0) builder.Append('\n');
                builder.Append("<color=").Append(GreyHex).Append('>').Append(localNote).Append("</color>");
                localNote = null;
            }

            if (builder.Length == 0)
            {
                builder.Append("<color=").Append(GreyHex).Append(">NO MESSAGES YET. SAY HI!</color>");
            }

            messagesText.text = builder.ToString();
        }

        private static string Escape(string value) => "<noparse>" + value.Replace("</noparse>", "") + "</noparse>";

        private void Layout()
        {
            RectTransform parent = root.parent as RectTransform;
            if (parent == null) return;

            float left = 40f;
            float bottom = 40f;
            float chatWidth = width > 0f ? width : 400f;
            if (leftLimit != null)
            {
                Rect leftRect = CanvasRect(parent, leftLimit);
                left = leftRect.xMin;
                if (width <= 0f && leftRect.width > 1f) chatWidth = leftRect.width;
            }
            if (bottomLimit != null && bottomLimit.gameObject.activeInHierarchy) bottom = CanvasRect(parent, bottomLimit).yMax + gap;

            float top = topLimit != null && topLimit.gameObject.activeInHierarchy
                ? CanvasRect(parent, topLimit).yMin - gap
                : bottom + fallbackHeight;
            float height = Mathf.Max(120f, top - bottom);

            root.anchoredPosition = new Vector2(left, bottom);
            root.sizeDelta = new Vector2(chatWidth, height);

            RectTransform messagesRect = messagesText.rectTransform;
            float wanted = messagesText.preferredHeight;
            if (!Mathf.Approximately(messagesRect.sizeDelta.y, wanted))
            {
                messagesRect.sizeDelta = new Vector2(0f, wanted);
            }
        }

        private static Rect CanvasRect(RectTransform space, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = space.InverseTransformPoint(corners[0]);
            Vector2 max = space.InverseTransformPoint(corners[2]);
            Vector2 origin = space.rect.min;
            return Rect.MinMaxRect(min.x - origin.x, min.y - origin.y, max.x - origin.x, max.y - origin.y);
        }

        private void SetInputVisible(bool visible)
        {
            inputGroup.alpha = visible ? 1f : 0f;
            inputGroup.blocksRaycasts = visible;
            inputGroup.interactable = visible;
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, TMP_FontAsset font, float size, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.characterSpacing = 2f;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}

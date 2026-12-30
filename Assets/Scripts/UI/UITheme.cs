using UnityEngine;
using UnityEngine.UI;

namespace Mumbai.UI
{
    public static class UITheme
    {
        public static readonly Color CharcoalBg = new Color(0.063f, 0.071f, 0.086f, 0.94f);
        public static readonly Color GlassPanel = new Color(0.075f, 0.088f, 0.112f, 0.68f);
        public static readonly Color GlassButton = new Color(0.11f, 0.13f, 0.165f, 0.72f);
        public static readonly Color OrangeAccent = new Color(1.0f, 0.42f, 0.10f, 1.0f);
        public static readonly Color AmberGlow = new Color(1.0f, 0.70f, 0.28f, 1.0f);
        public static readonly Color TextPrimary = new Color(0.96f, 0.97f, 0.99f, 1.0f);
        public static readonly Color TextMuted = new Color(0.70f, 0.74f, 0.80f, 0.92f);

        private static Sprite _roundRect;
        private static Sprite _circle;
        private static Sprite _wheelSprite;
        private static Font _defaultFont;

        public static Font DefaultFont
        {
            get
            {
                if (_defaultFont == null)
                    _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 24);
                return _defaultFont;
            }
        }

        public static Sprite RoundedSprite
        {
            get
            {
                if (_roundRect != null) return _roundRect;
                int s = 64, r = 14;
                var tex = new Texture2D(s, s, TextureFormat.ARGB32, false);
                var cols = new Color32[s * s];
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Abs(x - (s - 1) * 0.5f) - (s * 0.5f - r));
                        float dy = Mathf.Max(0, Mathf.Abs(y - (s - 1) * 0.5f) - (s * 0.5f - r));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255);
                        cols[y * s + x] = new Color32(255, 255, 255, a);
                    }
                tex.SetPixels32(cols);
                tex.Apply();
                _roundRect = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return _roundRect;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (_circle != null) return _circle;
                int s = 128;
                float c = (s - 1) * 0.5f;
                var tex = new Texture2D(s, s, TextureFormat.ARGB32, false);
                var cols = new Color32[s * s];
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                        byte a = (byte)(Mathf.Clamp01(c - d + 0.5f) * 255);
                        cols[y * s + x] = new Color32(255, 255, 255, a);
                    }
                tex.SetPixels32(cols);
                tex.Apply();
                _circle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
                return _circle;
            }
        }

        public static Sprite SteeringWheelSprite
        {
            get
            {
                if (_wheelSprite != null) return _wheelSprite;
                int s = 256;
                float c = (s - 1) * 0.5f;
                var tex = new Texture2D(s, s, TextureFormat.ARGB32, false);
                var cols = new Color32[s * s];
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float dx = x - c, dy = y - c;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        bool rim = d >= 96f && d <= 122f;
                        bool hub = d <= 28f;
                        bool spokeL = dx < 0 && Mathf.Abs(dy) < 11f && d < 102f;
                        bool spokeR = dx > 0 && Mathf.Abs(dy) < 11f && d < 102f;
                        bool spokeB = dy < 0 && Mathf.Abs(dx) < 11f && d < 102f;
                        bool topMark = d >= 96f && d <= 122f && dy > 0 && Mathf.Abs(dx) < 8f;
                        if (topMark) cols[y * s + x] = new Color32(255, 107, 26, 240);
                        else if (rim || hub || spokeL || spokeR || spokeB) cols[y * s + x] = new Color32(232, 236, 242, 205);
                        else cols[y * s + x] = new Color32(0, 0, 0, 0);
                    }
                tex.SetPixels32(cols);
                tex.Apply();
                _wheelSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
                return _wheelSprite;
            }
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool rounded = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>();
            img.color = color;
            if (rounded) { img.sprite = RoundedSprite; img.type = Image.Type.Sliced; }
            return rt;
        }

        public static Text CreateText(Transform parent, string name, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            return t;
        }

        public static Button CreateStyledButton(Transform parent, string name, string label, Color bg, Color borderCol, Vector2 size, Vector2 anchor, Vector2 pivot, Vector2 pos, UnityEngine.Events.UnityAction onClick, int fontSize = 22)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var img = go.GetComponent<Image>();
            img.sprite = RoundedSprite;
            img.type = Image.Type.Sliced;
            img.color = bg;

            var ol = go.GetComponent<Outline>();
            ol.effectColor = borderCol;
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = go.GetComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = OrangeAccent;
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(onClick);

            CreateText(go.transform, "Label", label, fontSize, TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            return btn;
        }

        public static Canvas CreateOverlayCanvas(string name, int sortOrder = 10)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortOrder;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.matchWidthOrHeight = 0.5f;
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
    }
}

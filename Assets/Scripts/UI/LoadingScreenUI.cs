using Mumbai.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Mumbai.UI
{
    public class LoadingScreenUI : MonoBehaviour
    {
        public static LoadingScreenUI Instance { get; private set; }

        private GameObject _root;
        private Image _barFill;
        private Text _tipText;
        private readonly string[] _tips = {
            "Tip: Drive over the Bandra–Worli Sea Link during golden hour for wet-road reflections.",
            "Tip: Walk near any Kaali-Peeli, Auto-Rickshaw, BEST Bus, or EMU Local Train and tap Enter!",
            "Tip: Monsoon rain reduces tire grip — use the Handbrake carefully on coastal bends.",
            "Tip: Switch between Virtual Steering Wheel, Smooth Joystick, and Tilt in Settings."
        };

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
            GameEvents.OnGameStateChanged += OnState;
        }

        private void OnDestroy()
        {
            GameEvents.OnGameStateChanged -= OnState;
        }

        private void BuildUI()
        {
            var canvas = UITheme.CreateOverlayCanvas("LoadingCanvas", 200);
            _root = canvas.gameObject;
            DontDestroyOnLoad(_root);

            var bg = new GameObject("LoadingArt", typeof(RectTransform), typeof(RawImage));
            bg.transform.SetParent(_root.transform, false);
            var rt = bg.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var raw = bg.GetComponent<RawImage>();
            var tex = MumbaiMaterialLibrary.LoadUiTexture("Mumbai_Loading_Art");
            if (tex != null) raw.texture = tex;
            else raw.color = UITheme.CharcoalBg;

            var bottom = UITheme.CreatePanel(_root.transform, "LoadBarDock", UITheme.CharcoalBg,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 175), false);
            UITheme.CreateText(bottom, "LoadTitle", "LOADING MUMBAI — CITY OF DREAMS", 28, UITheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold)
                .rectTransform.offsetMin = new Vector2(64, 16);
            _tipText = UITheme.CreateText(bottom, "TipText", _tips[0], 20, UITheme.TextMuted, TextAnchor.LowerLeft);
            _tipText.rectTransform.offsetMin = new Vector2(64, 24);

            var track = UITheme.CreatePanel(bottom, "Track", new Color(0.2f, 0.22f, 0.26f, 0.9f),
                new Vector2(0.03f, 0.44f), new Vector2(0.97f, 0.56f), Vector2.zero, Vector2.zero);
            var fillRT = UITheme.CreatePanel(track, "Fill", UITheme.OrangeAccent,
                new Vector2(0, 0), new Vector2(0.05f, 1), Vector2.zero, Vector2.zero);
            _barFill = fillRT.GetComponent<Image>();

            _root.SetActive(false);
        }

        private void OnState(GameState s)
        {
            bool show = (s == GameState.Loading);
            _root.SetActive(show);
            if (show && _tipText != null)
                _tipText.text = _tips[Random.Range(0, _tips.Length)];
        }

        private void Update()
        {
            if (_root.activeSelf && _barFill != null && GameManager.Instance != null)
            {
                var rt = _barFill.rectTransform;
                rt.anchorMax = new Vector2(Mathf.Lerp(rt.anchorMax.x, Mathf.Max(0.05f, GameManager.Instance.LoadProgress), Time.unscaledDeltaTime * 8f), 1f);
            }
        }
    }
}

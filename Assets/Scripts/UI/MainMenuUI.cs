using Mumbai.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Mumbai.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        private GameObject _settingsPanel;

        private void Start()
        {
            if (GameManager.Instance == null)
                new GameObject("GameManager").AddComponent<GameManager>();
            if (LoadingScreenUI.Instance == null)
                new GameObject("LoadingScreenUI").AddComponent<LoadingScreenUI>();

            UITheme.EnsureEventSystem();
            BuildMenu();
            GameManager.Instance.SetState(GameState.MainMenu);
        }

        private void BuildMenu()
        {
            var canvas = UITheme.CreateOverlayCanvas("MainMenuCanvas", 20);
            var root = canvas.transform;

            // Cinematic generated Mumbai Marine Drive key art background
            var bgGO = new GameObject("MenuBackground", typeof(RectTransform), typeof(RawImage));
            bgGO.transform.SetParent(root, false);
            var bgRt = bgGO.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            var raw = bgGO.GetComponent<RawImage>();
            var art = MumbaiMaterialLibrary.LoadUiTexture("Mumbai_Menu_BG");
            if (art != null) raw.texture = art;
            else raw.color = new Color(0.08f, 0.09f, 0.13f);

            // Subtle dark gradient scrim left side for high readability
            UITheme.CreatePanel(root, "LeftScrim", new Color(0.04f, 0.045f, 0.06f, 0.72f),
                new Vector2(0, 0), new Vector2(0.42f, 1), Vector2.zero, Vector2.zero, false);

            // Title block
            var titleBox = UITheme.CreatePanel(root, "TitleCard", new Color(0, 0, 0, 0),
                new Vector2(0.05f, 0.72f), new Vector2(0.42f, 0.94f), Vector2.zero, Vector2.zero, false);
            var sub = UITheme.CreateText(titleBox, "Subtitle", "OPEN WORLD 3D  •  ANDROID ARM64", 20, UITheme.OrangeAccent, TextAnchor.UpperLeft, FontStyle.Bold);
            sub.rectTransform.offsetMin = new Vector2(6, 0);
            var title = UITheme.CreateText(titleBox, "Title", "MUMBAI", 82, UITheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.rectTransform.offsetMin = new Vector2(2, 12);
            var tag = UITheme.CreateText(titleBox, "Tagline", "CITY OF DREAMS", 34, UITheme.AmberGlow, TextAnchor.LowerLeft, FontStyle.Bold);
            tag.rectTransform.offsetMin = new Vector2(6, 0);

            // 6 Required Main Menu buttons
            var btnContainer = UITheme.CreatePanel(root, "MenuButtons", new Color(0, 0, 0, 0),
                new Vector2(0.05f, 0.08f), new Vector2(0.36f, 0.68f), Vector2.zero, Vector2.zero, false);

            string[] labels = { "PLAY", "FREE ROAM", "GARAGE", "CHARACTER", "SETTINGS", "EXIT" };
            UnityEngine.Events.UnityAction[] actions = {
                () => GameManager.Instance.StartPlayMissionMode(),
                () => GameManager.Instance.StartFreeRoam(),
                () => GameManager.Instance.OpenGarageFromMenu(),
                () => GameManager.Instance.OpenCharacterFromMenu(),
                () => ToggleSettings(true),
                () => GameManager.Instance.ExitGame()
            };

            for (int i = 0; i < labels.Length; i++)
            {
                bool primary = (i == 0);
                var bg = primary ? UITheme.OrangeAccent : UITheme.GlassButton;
                var border = primary ? UITheme.AmberGlow : new Color(1f, 0.42f, 0.10f, 0.48f);
                UITheme.CreateStyledButton(btnContainer, $"Btn_{labels[i]}", labels[i], bg, border,
                    new Vector2(460f, 76f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(0f, -i * 92f), actions[i], primary ? 28 : 24);
            }

            // Bottom-right version & credits badge
            var badge = UITheme.CreatePanel(root, "VersionBadge", UITheme.GlassPanel,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-340, 28), new Vector2(-32, 92));
            UITheme.CreateText(badge, "CreditsTxt", $"₹ {SaveSystem.Current.credits:N0}   •   v1.0 URP", 22, UITheme.AmberGlow, TextAnchor.MiddleCenter, FontStyle.Bold);

            _settingsPanel = CityPanelsUI.BuildSettingsPanel(root, () => ToggleSettings(false));
            _settingsPanel.SetActive(false);
        }

        private void ToggleSettings(bool show)
        {
            if (_settingsPanel != null) _settingsPanel.SetActive(show);
        }
    }
}

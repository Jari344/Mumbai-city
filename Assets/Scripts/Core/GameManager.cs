using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mumbai.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Boot;
        public bool LaunchIntoGarage { get; set; }
        public bool LaunchIntoCharacter { get; set; }
        public bool LaunchIntoMission { get; set; }
        public bool IsLoading { get; private set; }
        public float LoadProgress { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            SaveSystem.Load();
            EnsureCoreServices();
        }

        private void EnsureCoreServices()
        {
            if (QualitySettingsManager.Instance == null)
                new GameObject("QualitySettingsManager").AddComponent<QualitySettingsManager>();
        }

        public void SetState(GameState state)
        {
            if (CurrentState == state) return;
            CurrentState = state;
            Time.timeScale = (state == GameState.Paused) ? 0f : 1f;
            GameEvents.RaiseGameStateChanged(state);
        }

        public void AddCredits(int amount, string reason = null)
        {
            if (amount == 0) return;
            SaveSystem.Current.credits = Mathf.Max(0, SaveSystem.Current.credits + amount);
            SaveSystem.Current.xp += Mathf.Max(0, amount / 5);
            SaveSystem.Save();
            GameEvents.RaiseCreditsChanged(SaveSystem.Current.credits);
            if (!string.IsNullOrEmpty(reason))
                GameEvents.RaiseToast($"+₹{amount:N0}", reason, 3.0f);
        }

        public bool SpendCredits(int amount)
        {
            if (SaveSystem.Current.credits < amount) return false;
            SaveSystem.Current.credits -= amount;
            SaveSystem.Save();
            GameEvents.RaiseCreditsChanged(SaveSystem.Current.credits);
            return true;
        }

        public void LoadSceneAsync(string sceneName, GameState targetState)
        {
            if (IsLoading) return;
            StartCoroutine(LoadSceneRoutine(sceneName, targetState));
        }

        private IEnumerator LoadSceneRoutine(string sceneName, GameState targetState)
        {
            IsLoading = true;
            LoadProgress = 0f;
            Time.timeScale = 1f;
            SetState(GameState.Loading);

            yield return null;
            var op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError($"[GameManager] Scene '{sceneName}' not found in Build Settings!");
                IsLoading = false;
                yield break;
            }
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                LoadProgress = Mathf.Clamp01(op.progress / 0.9f) * 0.85f;
                yield return null;
            }
            LoadProgress = 0.95f;
            yield return new WaitForSecondsRealtime(0.25f);
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;

            LoadProgress = 1f;
            yield return null;
            IsLoading = false;
            SetState(targetState);
        }

        public void StartFreeRoam()
        {
            LaunchIntoGarage = false;
            LaunchIntoCharacter = false;
            LaunchIntoMission = false;
            LoadSceneAsync(GameConstants.SceneCity, GameState.FreeRoam);
        }

        public void StartPlayMissionMode()
        {
            LaunchIntoGarage = false;
            LaunchIntoCharacter = false;
            LaunchIntoMission = true;
            LoadSceneAsync(GameConstants.SceneCity, GameState.FreeRoam);
        }

        public void OpenGarageFromMenu()
        {
            LaunchIntoGarage = true;
            LaunchIntoCharacter = false;
            LaunchIntoMission = false;
            LoadSceneAsync(GameConstants.SceneCity, GameState.Garage);
        }

        public void OpenCharacterFromMenu()
        {
            LaunchIntoGarage = false;
            LaunchIntoCharacter = true;
            LaunchIntoMission = false;
            LoadSceneAsync(GameConstants.SceneCity, GameState.CharacterCustomize);
        }

        public void ReturnToMainMenu()
        {
            SaveSystem.Save();
            Time.timeScale = 1f;
            LoadSceneAsync(GameConstants.SceneMainMenu, GameState.MainMenu);
        }

        public void ExitGame()
        {
            SaveSystem.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveSystem.Save();
        }

        private void OnApplicationQuit()
        {
            SaveSystem.Save();
        }
    }
}

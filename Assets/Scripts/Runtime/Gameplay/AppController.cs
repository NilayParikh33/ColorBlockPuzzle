using PrismBlocks.Audio;
using PrismBlocks.Configuration;
using PrismBlocks.Feedback;
using PrismBlocks.SaveSystem;
using PrismBlocks.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.Gameplay
{
    /// <summary>
    /// App flow: Splash → Main Menu → Game, plus Pause/Settings and the Android back button.
    /// Owns the app-wide services (settings, audio, haptics) and hands them to the game.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AppController : MonoBehaviour
    {
        [Header("Modes")]
        [SerializeField] private GameConfig prismMode;
        [SerializeField] private GameConfig classicMode;

        [Header("Screens")]
        [SerializeField] private GameController game;
        [SerializeField] private SplashView splash;
        [SerializeField] private MainMenuView menu;
        [SerializeField] private PauseMenuView pauseMenu;
        [SerializeField] private Button pauseButton;

        [Header("Services")]
        [SerializeField] private AudioService audioService;
        [SerializeField] private int targetFrameRate = 60;

        private SettingsStore _settings;
        private HapticsService _haptics;
        private bool _inGame;

        private void Awake()
        {
            EnsureModes();
            if (!HasValidReferences())
            {
                enabled = false;
                return;
            }

            // Android defaults to 30 FPS; drag-and-drop feels noticeably worse there.
            Application.targetFrameRate = targetFrameRate;

            _settings = new SettingsStore();
            _haptics = new HapticsService(_settings);
            audioService.Init(_settings);
            pauseMenu.Bind(_settings);
        }

        private void Start()
        {
            game.Init(_haptics);

            menu.PrismRequested += () => EnterGame(prismMode);
            menu.ClassicRequested += () => EnterGame(classicMode);
            menu.SettingsRequested += OpenSettings;
            pauseMenu.ResumeRequested += ClosePause;
            pauseMenu.RestartRequested += RestartFromPause;
            pauseMenu.HomeRequested += GoHome;
            pauseMenu.ButtonPressed += Click;
            pauseButton.onClick.AddListener(OpenPause);
            game.HomeRequested += GoHome;
            splash.Finished += ShowMenu;

            pauseMenu.Hide(true);
            menu.Hide(true);
            splash.Play();
        }

        private void Update()
        {
            if (!BackPressed()) return;
            if (pauseMenu.IsVisible) ClosePause();
            else if (_inGame) OpenPause();
            else if (menu.IsVisible && Application.platform == RuntimePlatform.Android) Application.Quit(); // back on Android home = exit; Esc on PC does nothing
        }

        private void EnterGame(GameConfig mode)
        {
            Click();
            game.StartMode(mode);
            _inGame = true;
            menu.Hide();
        }

        private void ShowMenu()
        {
            menu.Refresh(
                new PlayerPrefsHighScoreStore(prismMode.ModeId).Load(), new SessionSaveStore(prismMode.ModeId).HasSave,
                new PlayerPrefsHighScoreStore(classicMode.ModeId).Load(), new SessionSaveStore(classicMode.ModeId).HasSave);
            menu.Show();
        }

        private void GoHome()
        {
            game.PersistProgress();
            game.SetPaused(true);
            pauseMenu.Hide();
            _inGame = false;
            ShowMenu();
        }

        private void OpenPause()
        {
            if (!_inGame || pauseMenu.IsVisible) return;
            Click();
            game.SetPaused(true);
            game.PersistProgress();
            pauseMenu.ShowAsPause();
        }

        private void OpenSettings()
        {
            Click();
            pauseMenu.ShowAsSettings();
        }

        private void ClosePause()
        {
            pauseMenu.Hide();
            if (_inGame) game.SetPaused(false);
        }

        private void RestartFromPause()
        {
            pauseMenu.Hide();
            game.StartNewGame();
        }

        private void Click() => audioService.Play(Sfx.Click);

        private static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        /// <summary>
        /// Safety net: if a mode asset link is missing (scene saved before the builder could link it),
        /// create the mode from code defaults so the game still runs, and say so in the log.
        /// Same ids as the assets, so best scores and saves are shared.
        /// </summary>
        private void EnsureModes()
        {
            if (prismMode == null)
            {
                prismMode = ScriptableObject.CreateInstance<GameConfig>();
                prismMode.Configure("prism", "Prism Mode", PrismBlocks.Core.GameRules.CreatePrismMode());
                Debug.LogWarning("[PrismBlocks] Prism Mode asset not linked on App; using built-in defaults. Re-run Prism Blocks ▸ Build Game Scene and save.", this);
            }
            if (classicMode == null)
            {
                classicMode = ScriptableObject.CreateInstance<GameConfig>();
                classicMode.Configure("classic", "Classic", PrismBlocks.Core.GameRules.CreateDefault());
                Debug.LogWarning("[PrismBlocks] Classic mode asset not linked on App; using built-in defaults. Re-run Prism Blocks ▸ Build Game Scene and save.", this);
            }
        }

        private bool HasValidReferences()
        {
            string missing = prismMode == null ? nameof(prismMode)
                : classicMode == null ? nameof(classicMode)
                : game == null ? nameof(game)
                : splash == null ? nameof(splash)
                : menu == null ? nameof(menu)
                : pauseMenu == null ? nameof(pauseMenu)
                : pauseButton == null ? nameof(pauseButton)
                : audioService == null ? nameof(audioService)
                : null;
            if (missing == null) return true;
            Debug.LogError($"[PrismBlocks] AppController is missing '{missing}'. Re-run Prism Blocks ▸ Build Game Scene.", this);
            return false;
        }
    }
}

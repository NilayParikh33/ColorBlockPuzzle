using System;
using System.Collections;
using PrismBlocks.Audio;
using PrismBlocks.Configuration;
using PrismBlocks.Core;
using PrismBlocks.Feedback;
using PrismBlocks.SaveSystem;
using PrismBlocks.UI;
using UnityEngine;

namespace PrismBlocks.Gameplay
{
    /// <summary>
    /// Runs one game in any mode (Classic or Prism): creates the session, connects views, persistence,
    /// audio and haptics, and adapts the session to <see cref="IPlacementHandler"/> for input.
    /// Navigation (menu, pause) lives in <see cref="AppController"/>; rules live in GameSession.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameController : MonoBehaviour, IPlacementHandler
    {
        [Header("Data")]
        [SerializeField] private BoardTheme theme;

        [Header("Scene")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private TraySlot[] traySlots = new TraySlot[PieceGenerator.TraySize];
        [SerializeField] private PieceDragController dragController;
        [SerializeField] private HudView hud;
        [SerializeField] private GameOverView gameOverView;
        [SerializeField] private PrismMeterView prismMeter;
        [SerializeField] private BoardFxView boardFx;
        [SerializeField] private LayoutController layout;
        [SerializeField] private UIParticleBurst particles;
        [SerializeField] private AudioService audioService;

        [Header("Flow")]
        [Tooltip("Pause after the final move so the clear animation finishes before the card appears.")]
        [SerializeField] private float gameOverDelay = 0.75f;

        private ShapeLibrary _library;
        private GameConfig _config;
        private GameRules _rules;
        private GameSession _session;
        private IHighScoreStore _highScores;
        private SessionSaveStore _saves;
        private HapticsService _haptics;
        private int _best;
        private int _bestAtGameStart;
        private bool _paused;
        private bool _initialized;
        private Coroutine _gameOverRoutine;

        /// <summary>Exposed for analytics listeners in Phase 6.</summary>
        public GameSession Session => _session;
        public GameConfig CurrentMode => _config;
        public bool IsPlaying => _session != null && !_session.IsGameOver;

        /// <summary>Raised when the player chooses Home on the game-over card.</summary>
        public event Action HomeRequested;

        public void Init(HapticsService haptics)
        {
            if (_initialized) return;
            _initialized = true;
            _haptics = haptics;
            _library = ShapeLibrary.CreateDefault();

            layout.Apply();
            boardView.Build(theme);
            if (particles != null)
            {
                particles.Init(theme.ParticleSprite);
                boardView.SetParticles(particles);
            }
            foreach (TraySlot slot in traySlots) slot.Init(dragController, theme.BlockSprite);
            dragController.Bind(this, theme);
            dragController.PiecePickedUp += OnPiecePickedUp;
            dragController.DropRejected += OnDropRejected;
            gameOverView.PlayAgainRequested += StartNewGame;
            gameOverView.HomeRequested += OnGameOverHome;
            if (prismMeter != null) prismMeter.Tapped += ToggleRefraction;
            layout.LayoutChanged += OnLayoutChanged;
        }

        private void OnDestroy()
        {
            if (!_initialized) return;
            dragController.PiecePickedUp -= OnPiecePickedUp;
            dragController.DropRejected -= OnDropRejected;
            gameOverView.PlayAgainRequested -= StartNewGame;
            gameOverView.HomeRequested -= OnGameOverHome;
            if (prismMeter != null) prismMeter.Tapped -= ToggleRefraction;
            layout.LayoutChanged -= OnLayoutChanged;
            Detach();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused || _session == null) return;
            dragController.CancelDrag();
            PersistProgress();
        }

        private void OnApplicationQuit() => PersistProgress();

        /// <summary>Enters a mode. Resumes the saved game for that mode if one exists.</summary>
        public void StartMode(GameConfig config)
        {
            PersistProgress();
            _config = config;
            _rules = config.CreateRulesCopy();
            _rules.Generator.ColorCount = Mathf.Min(_rules.Generator.ColorCount, Mathf.Max(3, theme.BlockColorCount));
            _rules.Validate();
            _highScores = new PlayerPrefsHighScoreStore(config.ModeId);
            _saves = new SessionSaveStore(config.ModeId);
            _best = _highScores.Load();
            hud.SetBest(_best);
            gameOverView.SetModeName(config.IsPrismMode ? config.DisplayName : null);

            bool prism = _rules.Prism.RefractionEnabled;
            layout.SetMeterVisible(prism);

            GameSession resumed = GameSession.FromSnapshot(_saves.Load(), _rules, _library);
            if (resumed != null && !resumed.IsGameOver) Attach(resumed);
            else StartNewGame();
            SetPaused(false);
        }

        public void StartNewGame()
        {
            if (_rules == null) return;
            ulong seed = (ulong)DateTime.UtcNow.Ticks ^ ((ulong)Environment.TickCount << 32);
            Attach(GameSession.NewGame(_rules, _library, seed));
            _saves.Save(_session.CreateSnapshot());
            SetPaused(false);
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (paused) dragController.CancelDrag();
            dragController.InputEnabled = !paused && _session != null && !_session.IsGameOver;
        }

        /// <summary>Saves the current game (used when leaving to the menu).</summary>
        public void PersistProgress()
        {
            if (_highScores != null) _highScores.Save(_best);
            if (_session != null && !_session.IsGameOver) _saves.Save(_session.CreateSnapshot());
        }

        private void Attach(GameSession session)
        {
            Detach();
            if (_gameOverRoutine != null)
            {
                StopCoroutine(_gameOverRoutine);
                _gameOverRoutine = null;
            }

            _session = session;
            _session.MoveCompleted += OnMoveCompleted;
            _bestAtGameStart = _best;

            dragController.CancelDrag();
            gameOverView.HideImmediate();
            hud.HideFeedback();
            particles?.ClearAll();
            boardFx?.ResetFx();
            boardView.Render(_session.Board);
            hud.SetScore(_session.Score, false);
            RefreshTray(animate: true);
            RefreshPrismUi(instant: true);
            dragController.InputEnabled = !_paused && !_session.IsGameOver;
        }

        private void Detach()
        {
            if (_session != null) _session.MoveCompleted -= OnMoveCompleted;
            _session = null;
        }

        private void OnMoveCompleted(MoveResult move)
        {
            boardView.AnimateMove(move, _session.Board);
            RefreshTray(animate: move.TrayRefilled);
            hud.SetScore(move.ScoreAfter, true);
            hud.ShowMoveFeedback(move);
            RefreshPrismUi(instant: false);
            if (move.Refracted) boardFx?.PlayBeam();
            PlayMoveFeedback(move);

            if (move.ScoreAfter > _best)
            {
                _best = move.ScoreAfter;
                hud.SetBest(_best);
            }

            if (move.CausedGameOver)
            {
                dragController.InputEnabled = false;
                _gameOverRoutine = StartCoroutine(GameOverRoutine());
            }
            else
            {
                _saves.Save(_session.CreateSnapshot());
            }
        }

        private void PlayMoveFeedback(MoveResult move)
        {
            if (move.Refracted) audioService?.Play(Sfx.Refraction);
            if (move.LinesCleared > 0)
            {
                float pitch = 1f + 0.06f * Mathf.Min(move.ComboStreak - 1, 8);
                audioService?.Play(move.SpectrumLines > 0 ? Sfx.Spectrum : Sfx.Clear, pitch);
                _haptics?.Play(move.LinesCleared >= 2 || move.SpectrumLines > 0 || move.Refracted ? HapticStrength.Heavy : HapticStrength.Medium);
            }
            else
            {
                audioService?.Play(Sfx.Place, 0.95f + 0.1f * UnityEngine.Random.value);
                _haptics?.Play(HapticStrength.Light);
            }
            if (move.PrismBecameCharged) audioService?.Play(Sfx.Charged);
        }

        private IEnumerator GameOverRoutine()
        {
            _highScores.Save(_best);
            _saves.Delete();
            yield return new WaitForSeconds(gameOverDelay);
            bool newBest = _session.Score > _bestAtGameStart && _session.Score > 0;
            audioService?.Play(newBest ? Sfx.NewBest : Sfx.GameOver);
            _haptics?.Play(HapticStrength.Medium);
            gameOverView.Show(_session.Score, _best, newBest);
            _gameOverRoutine = null;
        }

        private void OnGameOverHome()
        {
            gameOverView.HideImmediate();
            HomeRequested?.Invoke();
        }

        private void ToggleRefraction()
        {
            if (_session == null || _paused) return;
            if (_session.SetRefractionArmed(!_session.RefractionArmed))
            {
                audioService?.Play(Sfx.Click, _session.RefractionArmed ? 1.25f : 0.9f);
                _haptics?.Play(HapticStrength.Light);
                RefreshPrismUi(instant: false);
                dragController.RefreshPreview();
                _saves.Save(_session.CreateSnapshot());
            }
        }

        private void RefreshPrismUi(bool instant)
        {
            if (_session == null) return;
            bool prism = _rules.Prism.RefractionEnabled;
            if (prism && prismMeter != null)
                prismMeter.SetState(_session.PrismCharge, _rules.Prism.MeterMax, _session.IsPrismCharged, _session.RefractionArmed, instant);
            boardFx?.SetAxisVisible(prism && _session.RefractionArmed);
        }

        private void OnPiecePickedUp()
        {
            audioService?.Play(Sfx.PickUp);
            _haptics?.Play(HapticStrength.Light);
        }

        private void OnDropRejected() => audioService?.Play(Sfx.Invalid, 1f, 0.6f);

        private void OnLayoutChanged()
        {
            if (boardView.RefreshLayout() && _session != null)
            {
                // Cell size changed: re-deal tray visuals at the new size (no animation, same pieces).
                dragController.CancelDrag();
                RefreshTray(animate: false);
                return;
            }
            foreach (TraySlot slot in traySlots) slot.Relayout(dragController.BoardScaleFor(slot.Rect));
        }

        private void RefreshTray(bool animate)
        {
            float pitch = boardView.Pitch;
            float cellSize = boardView.CellSize;
            for (int i = 0; i < traySlots.Length; i++)
            {
                TraySlot slot = traySlots[i];
                TrayPiece piece = _session.GetTrayPiece(slot.SlotIndex);
                Color color = piece != null ? theme.GetBlockColor(piece.ColorIndex) : Color.clear;
                float boardToSlot = dragController.BoardScaleFor(slot.Rect);
                slot.SetPiece(piece, color, pitch, cellSize, boardToSlot, _session.CanPlaceAnywhere(slot.SlotIndex), animate);
            }
        }

        // ---- IPlacementHandler ----

        public bool CanPlace(int slot, int row, int col) => _session != null && _session.CanPlace(slot, row, col);

        public bool CanPlaceAnywhere(int slot) => _session != null && _session.CanPlaceAnywhere(slot);

        public PlacementPreview PreviewPlacement(int slot, int row, int col) =>
            _session != null ? _session.PreviewPlacement(slot, row, col) : PlacementPreview.Invalid;

        public bool TryPlace(int slot, int row, int col) => _session != null && _session.TryPlace(slot, row, col) != null;

        public TrayPiece GetTrayPiece(int slot) => _session?.GetTrayPiece(slot);

        public Color GetPieceColor(TrayPiece piece) => theme.GetBlockColor(piece.ColorIndex);
    }
}

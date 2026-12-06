using System;
using System.Collections.Generic;

namespace PrismBlocks.Core
{
    /// <summary>
    /// One Classic game: board + tray + score + combo + game-over state. This is the single authority
    /// for gameplay rules; views only read from it and call <see cref="TryPlace"/>.
    /// Analytics, audio, haptics and (later) ads subscribe to the events — the session never knows about them.
    /// </summary>
    public sealed class GameSession
    {
        private readonly GameRules _rules;
        private readonly ShapeLibrary _library;
        private readonly PrismRandom _rng;
        private readonly PieceGenerator _generator;
        private readonly ComboTracker _combo;
        private readonly TrayPiece[] _tray = new TrayPiece[PieceGenerator.TraySize];
        private readonly ShapeDefinition[] _trayShapes = new ShapeDefinition[PieceGenerator.TraySize];

        public BoardState Board { get; } = new BoardState();
        public IReadOnlyList<TrayPiece> Tray => _tray;
        public GameRules Rules => _rules;
        public int Score { get; private set; }
        public int ComboStreak => _combo.Streak;
        public int MovesMade { get; private set; }
        public int TotalLinesCleared { get; private set; }
        public bool IsGameOver { get; private set; }

        /// <summary>Prism meter charge (Prism Mode). Refraction can be armed when it reaches MeterMax.</summary>
        public int PrismCharge { get; private set; }
        public bool RefractionArmed { get; private set; }
        public bool IsPrismCharged => _rules.Prism.RefractionEnabled && PrismCharge >= _rules.Prism.MeterMax;
        private int SpectrumMinColors => _rules.Prism.SpectrumEnabled ? _rules.Prism.SpectrumMinColors : 0;

        /// <summary>Raised after every successful placement (after clears, scoring and refill).</summary>
        public event Action<MoveResult> MoveCompleted;

        /// <summary>Raised once when no remaining tray piece can be placed.</summary>
        public event Action<GameSession> GameOver;

        private GameSession(GameRules rules, ShapeLibrary library, ulong seed)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _library = library ?? throw new ArgumentNullException(nameof(library));
            _rules.Validate();
            _rng = new PrismRandom(seed);
            _generator = new PieceGenerator(_library, _rules.Generator, _rng);
            _combo = new ComboTracker(_rules.Scoring.ComboBreakAfterMisses);
        }

        public static GameSession NewGame(GameRules rules, ShapeLibrary library, ulong seed)
        {
            var session = new GameSession(rules, library, seed);
            session.RefillTray();
            session.IsGameOver = !session.AnyTrayPieceFits();
            return session;
        }

        /// <summary>Restores a saved session. Returns null if the snapshot is corrupt or incompatible.</summary>
        public static GameSession FromSnapshot(GameSnapshot snapshot, GameRules rules, ShapeLibrary library)
        {
            if (snapshot == null || snapshot.Version != GameSnapshot.CurrentVersion) return null;
            if (!PrismRandom.TryParseState(snapshot.RngState, out ulong rngState)) return null;
            if (snapshot.TrayShapeIds == null || snapshot.TrayShapeIds.Length != PieceGenerator.TraySize) return null;
            if (snapshot.TrayColors == null || snapshot.TrayColors.Length != PieceGenerator.TraySize) return null;
            if (snapshot.Score < 0 || snapshot.MovesMade < 0 || snapshot.LinesCleared < 0) return null;

            var session = new GameSession(rules, library, 0UL);
            int maxColor = session._rules.Generator.ColorCount;
            if (!session.Board.TryLoad(snapshot.Cells, maxColor)) return null;

            int piecesInTray = 0;
            for (int i = 0; i < PieceGenerator.TraySize; i++)
            {
                string id = snapshot.TrayShapeIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                if (!library.TryGet(id, out ShapeDefinition shape)) return null;
                int color = snapshot.TrayColors[i];
                if (color < 1 || color > maxColor) return null;
                session._tray[i] = new TrayPiece(shape, (byte)color);
                piecesInTray++;
            }
            if (piecesInTray == 0) return null;

            session._rng.State = rngState;
            session.Score = snapshot.Score;
            session.MovesMade = snapshot.MovesMade;
            session.TotalLinesCleared = snapshot.LinesCleared;
            session._combo.Restore(snapshot.ComboStreak, snapshot.MissesSinceClear);
            if (snapshot.PrismCharge < 0) return null;
            session.PrismCharge = session._rules.Prism.RefractionEnabled ? Math.Min(snapshot.PrismCharge, session._rules.Prism.MeterMax) : 0;
            session.RefractionArmed = snapshot.RefractionArmed && session.IsPrismCharged;
            session.IsGameOver = !session.AnyTrayPieceFits();
            return session;
        }

        public GameSnapshot CreateSnapshot()
        {
            var snap = new GameSnapshot();
            Board.CopyColors(snap.Cells);
            for (int i = 0; i < PieceGenerator.TraySize; i++)
            {
                snap.TrayShapeIds[i] = _tray[i]?.Shape.Id ?? string.Empty;
                snap.TrayColors[i] = _tray[i]?.ColorIndex ?? 0;
            }
            snap.Score = Score;
            snap.ComboStreak = _combo.Streak;
            snap.MissesSinceClear = _combo.MissesSinceClear;
            snap.MovesMade = MovesMade;
            snap.LinesCleared = TotalLinesCleared;
            snap.RngState = _rng.SerializeState();
            snap.PrismCharge = PrismCharge;
            snap.RefractionArmed = RefractionArmed;
            return snap;
        }

        public TrayPiece GetTrayPiece(int slot) =>
            slot >= 0 && slot < _tray.Length ? _tray[slot] : null;

        public bool CanPlace(int slot, int row, int col)
        {
            TrayPiece piece = GetTrayPiece(slot);
            return !IsGameOver && piece != null && Board.CanPlace(piece.Shape, row, col);
        }

        public bool CanPlaceAnywhere(int slot)
        {
            TrayPiece piece = GetTrayPiece(slot);
            return piece != null && Board.CanPlaceAnywhere(piece.Shape);
        }

        /// <summary>Lines that would clear for a hover preview (includes the mirror when armed).</summary>
        public LineSet PreviewClears(int slot, int row, int col) => PreviewPlacement(slot, row, col).Lines;

        /// <summary>Full hover preview: clears, mirror cells and Spectrum lines.</summary>
        public PlacementPreview PreviewPlacement(int slot, int row, int col)
        {
            TrayPiece piece = GetTrayPiece(slot);
            if (IsGameOver || piece == null) return PlacementPreview.Invalid;
            return Board.Predict(piece.Shape, row, col, piece.ColorIndex, RefractionArmed, SpectrumMinColors);
        }

        /// <summary>Arms or disarms Refraction. Arming only succeeds when the Prism meter is full.</summary>
        public bool SetRefractionArmed(bool armed)
        {
            if (armed && (IsGameOver || !IsPrismCharged)) return false;
            RefractionArmed = armed;
            return true;
        }

        /// <summary>
        /// Attempts to place the tray piece in <paramref name="slot"/> with its bounding-box top-left at
        /// (row, col). Returns null when the move is illegal; the session is unchanged in that case.
        /// </summary>
        public MoveResult TryPlace(int slot, int row, int col)
        {
            if (!CanPlace(slot, row, col)) return null;

            TrayPiece piece = _tray[slot];
            bool refract = RefractionArmed && Board.CanRefract(piece.Shape, row, col);
            PlacementOutcome outcome = Board.Place(piece.Shape, row, col, piece.ColorIndex, refract, SpectrumMinColors);
            _tray[slot] = null;

            int lines = outcome.Cleared.Count;
            int spectrumLines = outcome.Spectrum.Count;
            int streak = _combo.Register(lines > 0);
            int cellsPlaced = piece.Shape.CellCount * (refract ? 2 : 1);
            ScoreBreakdown score = ScoreCalculator.Calculate(_rules.Scoring, cellsPlaced, lines, streak, outcome.BoardEmptyAfter,
                spectrumLines, _rules.Prism.SpectrumBonusPercent);

            bool wasCharged = IsPrismCharged;
            if (refract)
            {
                // The refraction move consumes the meter and does not recharge it.
                PrismCharge = 0;
                RefractionArmed = false;
            }
            else if (_rules.Prism.RefractionEnabled && lines > 0)
            {
                int gain = lines * _rules.Prism.ChargePerLine + spectrumLines * _rules.Prism.ChargePerSpectrumLine;
                PrismCharge = Math.Min(_rules.Prism.MeterMax, PrismCharge + gain);
            }

            Score += score.Total;
            MovesMade++;
            TotalLinesCleared += lines;

            bool refilled = false;
            if (IsTrayEmpty())
            {
                RefillTray();
                refilled = true;
            }

            bool gameOver = !AnyTrayPieceFits();
            IsGameOver = gameOver;
            if (gameOver) RefractionArmed = false;

            var result = new MoveResult
            {
                Slot = slot,
                Row = row,
                Col = col,
                Shape = piece.Shape,
                ColorIndex = piece.ColorIndex,
                PlacedMask = outcome.PlacedMask,
                MirrorMask = outcome.MirrorMask,
                Cleared = outcome.Cleared,
                Spectrum = outcome.Spectrum,
                PrismChargeAfter = PrismCharge,
                PrismBecameCharged = !wasCharged && IsPrismCharged,
                PerfectClear = outcome.BoardEmptyAfter && lines > 0,
                Score = score,
                ScoreAfter = Score,
                ComboStreak = streak,
                TrayRefilled = refilled,
                CausedGameOver = gameOver,
            };

            MoveCompleted?.Invoke(result);
            if (gameOver) GameOver?.Invoke(this);
            return result;
        }

        private bool IsTrayEmpty()
        {
            for (int i = 0; i < _tray.Length; i++)
            {
                if (_tray[i] != null) return false;
            }
            return true;
        }

        private bool AnyTrayPieceFits()
        {
            for (int i = 0; i < _tray.Length; i++) _trayShapes[i] = _tray[i]?.Shape;
            return TraySolver.AnyFits(Board.Occupied, _trayShapes);
        }

        private void RefillTray()
        {
            TrayPiece[] dealt = _generator.DealTray(Board, Score);
            for (int i = 0; i < _tray.Length; i++) _tray[i] = dealt[i];
        }
    }
}

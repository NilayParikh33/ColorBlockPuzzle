using System;

namespace PrismBlocks.Core
{
    /// <summary>
    /// Plain serializable save of an in-progress session (JsonUtility-friendly: no ulong, no dictionaries).
    /// Lets players resume exactly where they were after the OS kills the app — important on low-RAM Android.
    /// </summary>
    [Serializable]
    public sealed class GameSnapshot
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public int[] Cells = new int[BoardGeometry.CellCount];
        public string[] TrayShapeIds = new string[PieceGenerator.TraySize];
        public int[] TrayColors = new int[PieceGenerator.TraySize];
        public int Score;
        public int ComboStreak;
        public int MissesSinceClear;
        public int MovesMade;
        public int LinesCleared;
        public string RngState;
        public int PrismCharge;
        public bool RefractionArmed;
    }
}

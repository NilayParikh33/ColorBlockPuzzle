using PrismBlocks.Core;
using UnityEngine;

namespace PrismBlocks.Gameplay
{
    /// <summary>
    /// What the drag controller needs from a game mode. Classic implements it today;
    /// Challenge and Daily Puzzle will implement it later without changing the input code.
    /// </summary>
    public interface IPlacementHandler
    {
        bool CanPlace(int slot, int row, int col);
        bool CanPlaceAnywhere(int slot);
        /// <summary>Full preview: line clears, mirror cells (Refraction) and Spectrum lines.</summary>
        PlacementPreview PreviewPlacement(int slot, int row, int col);
        bool TryPlace(int slot, int row, int col);
        TrayPiece GetTrayPiece(int slot);
        Color GetPieceColor(TrayPiece piece);
    }
}

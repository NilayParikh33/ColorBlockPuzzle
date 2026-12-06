using PrismBlocks.Core;
using UnityEngine;

namespace PrismBlocks.Configuration
{
    /// <summary>
    /// One game mode: its id (used for save files / best score keys), display name and rules.
    /// Classic and Prism are two assets of this type. Remote Config will later override a copy of the rules.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Prism Blocks/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Tooltip("Stable id used in save keys. Never change after release (players would lose their best score).")]
        [SerializeField] private string modeId = "classic";
        [SerializeField] private string displayName = "Classic";
        [SerializeField] private GameRules rules = GameRules.CreateDefault();

        public string ModeId => string.IsNullOrEmpty(modeId) ? "classic" : modeId;
        public string DisplayName => displayName;
        public bool IsPrismMode => rules != null && rules.Prism != null && (rules.Prism.RefractionEnabled || rules.Prism.SpectrumEnabled);

        /// <summary>
        /// Returns a deep copy so runtime validation / remote overrides never modify the asset on disk.
        /// </summary>
        public GameRules CreateRulesCopy()
        {
            GameRules copy = JsonUtility.FromJson<GameRules>(JsonUtility.ToJson(rules));
            UpgradeLegacyScoring(copy);
            copy.Validate();
            return copy;
        }

        /// <summary>
        /// Assets saved before the Dec 2026 scoring rebalance still carry the old numbers (10 points per line,
        /// difficulty from 1,000 points). Detects that exact signature and applies the new defaults, scaling
        /// difficulty thresholds ×10 so the game gets harder at the same point in a run. Custom tuning is left alone.
        /// </summary>
        public static bool UpgradeLegacyScoring(GameRules r)
        {
            if (r == null || r.Scoring == null || r.Scoring.LineClearBase != 10 || r.Scoring.PerfectClearBonus != 300) return false;
            r.Scoring = new ScoringRules();
            if (r.Generator != null)
            {
                if (r.Generator.GuaranteeSolvableTrayUntilScore == 1500) r.Generator.GuaranteeSolvableTrayUntilScore = 15000;
                if (r.Generator.Stages != null)
                    foreach (DifficultyStage stage in r.Generator.Stages) stage.MinScore *= 10;
            }
            return true;
        }

        /// <summary>Editor: upgrade the asset itself (called by the scene builder). Returns true if it changed.</summary>
        public bool UpgradeAssetIfLegacy() => UpgradeLegacyScoring(rules);

        /// <summary>Used by the editor scene builder when it creates the mode assets.</summary>
        public void Configure(string id, string name, GameRules modeRules)
        {
            modeId = id;
            displayName = name;
            rules = modeRules;
        }

        private void OnValidate()
        {
            if (rules == null) rules = GameRules.CreateDefault();
            rules.Validate();
        }
    }
}

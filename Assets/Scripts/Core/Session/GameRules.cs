using System;

namespace PrismBlocks.Core
{
    /// <summary>All tunable rules for a session. Serializable for ScriptableObjects / Remote Config.</summary>
    [Serializable]
    public sealed class GameRules
    {
        public ScoringRules Scoring = new ScoringRules();
        public GeneratorRules Generator = GeneratorRules.CreateDefault();
        public PrismRules Prism = new PrismRules();

        /// <summary>Classic: the pure genre game, no special mechanics.</summary>
        public static GameRules CreateDefault() => new GameRules();

        /// <summary>Prism Mode: Classic + Spectrum Lines + Refraction.</summary>
        public static GameRules CreatePrismMode()
        {
            var rules = new GameRules();
            rules.Prism.SpectrumEnabled = true;
            rules.Prism.RefractionEnabled = true;
            return rules;
        }

        /// <summary>Clamps invalid values (e.g. from a bad remote config) to safe ones.</summary>
        public void Validate()
        {
            if (Scoring == null) Scoring = new ScoringRules();
            if (Generator == null) Generator = GeneratorRules.CreateDefault();
            if (Prism == null) Prism = new PrismRules();
            Scoring.Validate();
            Generator.Validate();
            Prism.Validate(Generator.ColorCount);
        }
    }
}

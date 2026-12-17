using System;
using Game.Simulation.World;

namespace Game.Presentation.Audio
{
    public enum AdaptiveMusicTheme : byte
    {
        SerenePeace = 0,        // Plentiful harvests, balanced treasury, open trade
        ImperialProsperity = 1, // Monument construction, rising civilizational prestige
        DiplomaticTension = 2,  // Border friction, high rival threat, tariffs raised
        MartialWar = 3,         // Active warfare, mobilization, field clashes
        FamineCrisis = 4,       // Granary depletion, drought, public bread riots
        MonumentalTriumph = 5   // Major wonder completed, victory achieved
    }

    /// <summary>
    /// Adaptive Dynamic Music Controller.
    /// Evaluates authoritative simulation indicators and transitions between period-accurate
    /// musical themes based on real civilizational tension and prosperity.
    /// Zero allocations per evaluation cycle.
    /// </summary>
    public sealed class AdaptiveMusicController
    {
        public AdaptiveMusicTheme CurrentTheme { get; private set; } = AdaptiveMusicTheme.SerenePeace;
        public float TransitionProgress { get; private set; } = 1.0f; // 1.0 = fully blended

        public event Action<AdaptiveMusicTheme> OnThemeChanged;

        public AdaptiveMusicTheme EvaluateTheme(SimulationWorld world, uint playerKingdomId)
        {
            if (world == null) return AdaptiveMusicTheme.SerenePeace;

            var polity = world.GetPolity(playerKingdomId);
            if (polity == null) return AdaptiveMusicTheme.SerenePeace;

            AdaptiveMusicTheme targetTheme;

            // 1. Check Active Warfare
            bool atWar = false;
            if (world.Wars != null)
            {
                for (int i = 0; i < world.Wars.ActiveWars.Count; i++)
                {
                    var w = world.Wars.ActiveWars[i];
                    if (w.AggressorKingdomId == playerKingdomId || w.DefenderKingdomId == playerKingdomId)
                    {
                        atWar = true;
                        break;
                    }
                }
            }

            if (atWar)
            {
                targetTheme = AdaptiveMusicTheme.MartialWar;
            }
            // 2. Check Acute Famine / Civil Unrest
            else if (polity.GranaryGrainTons < 150f || polity.PublicDiscontent > 0.50f)
            {
                targetTheme = AdaptiveMusicTheme.FamineCrisis;
            }
            // 3. Check Monumental Triumph
            else if (world.Monuments != null && HasRecentlyCompletedMonument(world, playerKingdomId))
            {
                targetTheme = AdaptiveMusicTheme.MonumentalTriumph;
            }
            // 4. Check Imperial Prosperity
            else if (polity.TreasurySilverDeben > 6000f && polity.Legitimacy > 0.95f)
            {
                targetTheme = AdaptiveMusicTheme.ImperialProsperity;
            }
            // 5. Default Serene Peace
            else
            {
                targetTheme = AdaptiveMusicTheme.SerenePeace;
            }

            if (targetTheme != CurrentTheme)
            {
                CurrentTheme = targetTheme;
                TransitionProgress = 0f;
                OnThemeChanged?.Invoke(CurrentTheme);
            }

            return CurrentTheme;
        }

        public void Update(float deltaTime)
        {
            if (TransitionProgress < 1.0f)
            {
                TransitionProgress = Math.Min(1.0f, TransitionProgress + (deltaTime * 0.5f)); // 2-second crossfade
            }
        }

        private static bool HasRecentlyCompletedMonument(SimulationWorld world, uint kingdomId)
        {
            if (world.Monuments == null) return false;
            for (int i = 0; i < world.Monuments.Projects.Count; i++)
            {
                var p = world.Monuments.Projects[i];
                if (p.KingdomId == kingdomId && p.TotalProgress >= 1.0f && p.ActualCompletionDate.Year == world.Clock.CurrentDate.Year && p.ActualCompletionDate.Month == world.Clock.CurrentDate.Month)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

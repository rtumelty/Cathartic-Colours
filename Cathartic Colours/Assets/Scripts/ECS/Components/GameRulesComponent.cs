using Data;
using Simulation;
using Unity.Entities;

namespace ECS.Components
{
    /// <summary>
    /// The rules of the running game (ADR-005), built from <c>GameConfiguration</c> when a game starts or resumes
    /// (CC-008.3). Unmanaged, so <c>BoardStepSystem</c> can be Burst-compiled without reading <c>GameManager</c>.
    /// Never saved: a resume rebuilds it from the saved mode and spawn toggle, the same way a new game does.
    /// </summary>
    public struct GameRulesComponent : IComponentData
    {
        public GameRules Rules;

        /// <summary>
        /// The one builder for new and resumed games: tier points and the spawn toggle become <see cref="StepSettings"/>,
        /// and the mode picks the rule from each family through <see cref="GameRules.For"/>.
        /// </summary>
        public static GameRulesComponent From(GameConfiguration config)
        {
            var settings = new StepSettings
            {
                Points = new TierPoints
                {
                    Tier1 = config.tier1Points,
                    Tier2 = config.tier2Points,
                    Tier3 = config.tier3Points,
                    Tier4 = config.tier4Points
                },
                SpawnEnabled = config.spawnNextColourSystem
            };
            var rules = GameRules.For(config.gameMode, settings);

            // CC-035: the mode's spawn bias profile, as it is now. Never saved, so a resume picks up the current one.
            // An empty slot, or a Uniform profile, leaves the even split.
            var profile = config.ProfileFor(config.gameMode);
            if (profile != null && profile.policy == SpawnColorPolicyKind.NeedBiased)
            {
                rules.SpawnColor = SpawnColorPolicyKind.NeedBiased;
                rules.Bias = SpawnBias.Create(profile.ToSettings());
            }
            return new GameRulesComponent { Rules = rules };
        }
    }
}

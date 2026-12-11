// The report of the spawn tuning tool (CC-035.4): report.md with a table per mode, and games.csv with a row per game.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Scripting.LifecycleManagement;

namespace Simulation.Tests
{
    /// <summary>The measures of all the games of one mode and profile.</summary>
    internal sealed class ProfileSummary
    {
        public int Games;
        public double MeanMoves, MedianMoves, P10Moves, P90Moves;
        public double MeanScore;
        public double MeanDrought, P90Drought;
        public double PercentSpawnsAtCap, PercentSpawnsWithHelp, MeanDanger;
        public double PercentHopelessDominant, PercentMoveCap;

        public static ProfileSummary Of(IList<GameResult> results)
        {
            var s = new ProfileSummary { Games = results.Count };
            if (results.Count == 0)
                return s;

            var moves = new List<double>();
            var droughts = new List<double>();
            double score = 0;
            long spawns = 0, cap = 0, help = 0, danger = 0;
            int hopeless = 0, capped = 0;
            foreach (var r in results)
            {
                moves.Add(r.Moves);
                droughts.Add(r.LongestDrought);
                score += r.Score;
                spawns += r.Spawns;
                cap += r.SpawnsAtCap;
                help += r.SpawnsWithHelp;
                danger += r.DangerSum;
                if (r.HopelessDominant) hopeless++;
                if (r.End == GameEnd.MoveCap) capped++;
            }
            moves.Sort();
            droughts.Sort();
            s.MeanMoves = Mean(moves);
            s.MedianMoves = Percentile(moves, 50);
            s.P10Moves = Percentile(moves, 10);
            s.P90Moves = Percentile(moves, 90);
            s.MeanScore = score / results.Count;
            s.MeanDrought = Mean(droughts);
            s.P90Drought = Percentile(droughts, 90);
            s.PercentSpawnsAtCap = spawns == 0 ? 0 : 100.0 * cap / spawns;
            s.PercentSpawnsWithHelp = spawns == 0 ? 0 : 100.0 * help / spawns;
            s.MeanDanger = spawns == 0 ? 0 : (double)danger / spawns;
            s.PercentHopelessDominant = 100.0 * hopeless / results.Count;
            s.PercentMoveCap = 100.0 * capped / results.Count;
            return s;
        }

        static double Mean(List<double> sorted)
        {
            double sum = 0;
            foreach (var v in sorted) sum += v;
            return sum / sorted.Count;
        }

        /// <summary>Nearest-rank percentile of an ascending list.</summary>
        static double Percentile(List<double> sorted, int percent)
        {
            if (percent == 50 && sorted.Count % 2 == 0)
                return (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2.0;
            int rank = (int)Math.Ceiling(percent / 100.0 * sorted.Count);
            return sorted[Math.Max(1, Math.Min(sorted.Count, rank)) - 1];
        }
    }

    [NoAutoStaticsCleanup]
    internal static class SpawnTuningReport
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Writes report.md and games.csv into the folder (created if needed) and returns the report path.</summary>
        public static string Write(string folder, SpawnTuningRun run)
        {
            Directory.CreateDirectory(folder);
            var reportPath = Path.Combine(folder, "report.md");
            File.WriteAllText(reportPath, Markdown(run));
            File.WriteAllText(Path.Combine(folder, "games.csv"), Csv(run));
            return reportPath;
        }

        public static string Markdown(SpawnTuningRun run)
        {
            var sb = new StringBuilder();
            sb.Append("# Spawn tuning report\n\n");
            sb.Append("## Run\n\n");
            sb.Append("- Games per profile: ").Append(run.Games.ToString(Inv)).Append('\n');
            sb.Append("- Seeds: 1 to ").Append(run.Games.ToString(Inv)).Append(" (the same seeds for every profile)\n");
            sb.Append("- Move cap: ").Append(run.MoveCap.ToString(Inv)).Append(" moves per game\n");
            sb.Append("- Modes and board sizes: ");
            for (int i = 0; i < run.Modes.Count; i++)
            {
                var size = SpawnTuningRunner.BoardSizeFor(run.Modes[i]);
                if (i > 0) sb.Append(", ");
                sb.Append(run.Modes[i]).Append(' ').Append(size.x.ToString(Inv)).Append('x').Append(size.y.ToString(Inv));
            }
            sb.Append('\n');
            sb.Append("- Profiles: ").Append(run.Profiles.Count.ToString(Inv));
            sb.Append(string.IsNullOrEmpty(run.ProfilesFile) ? "" : " (the Uniform baseline first, the rest from `" + run.ProfilesFile + "`)");
            sb.Append('\n');
            sb.Append("- Player: a greedy bot, always the move with the most merges\n\n");

            foreach (var mode in run.Modes)
            {
                var size = SpawnTuningRunner.BoardSizeFor(mode);
                sb.Append("## ").Append(mode).Append(' ').Append(size.x.ToString(Inv)).Append('x').Append(size.y.ToString(Inv)).Append("\n\n");
                sb.Append("| Profile | Games | Moves mean | Moves median | Moves p10 | Moves p90 | Score mean | Drought mean | Drought p90 | Danger mean | Spawns near cap % | Spawns helped % | Hopeless % | Move cap % |\n");
                sb.Append("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|\n");
                foreach (var profile in run.Profiles)
                {
                    var s = ProfileSummary.Of(run.ResultsFor(mode, profile));
                    sb.Append("| ").Append(profile.Name)
                        .Append(" | ").Append(s.Games.ToString(Inv))
                        .Append(" | ").Append(F1(s.MeanMoves))
                        .Append(" | ").Append(F1(s.MedianMoves))
                        .Append(" | ").Append(F1(s.P10Moves))
                        .Append(" | ").Append(F1(s.P90Moves))
                        .Append(" | ").Append(F1(s.MeanScore))
                        .Append(" | ").Append(F1(s.MeanDrought))
                        .Append(" | ").Append(F1(s.P90Drought))
                        .Append(" | ").Append(F1(s.MeanDanger))
                        .Append(" | ").Append(F1(s.PercentSpawnsAtCap))
                        .Append(" | ").Append(F1(s.PercentSpawnsWithHelp))
                        .Append(" | ").Append(F1(s.PercentHopelessDominant))
                        .Append(" | ").Append(F1(s.PercentMoveCap))
                        .Append(" |\n");
                }
                sb.Append('\n');
            }

            sb.Append("## Profile settings\n\n");
            foreach (var profile in run.Profiles)
                sb.Append("- **").Append(profile.Name).Append("**: `").Append(profile.Describe()).Append("`\n");
            sb.Append('\n');

            sb.Append("## How to read this\n\n");
            sb.Append("Each row is one profile, played over the same seeded games by a bot that always takes the move with the most merges. ");
            sb.Append("**Moves** is how long a game lasts (mean, median, and the 10th and 90th percentile: a short p10 means some games end quickly). ");
            sb.Append("**Score mean** is the average final score. ");
            sb.Append("**Drought** is the longest run of spawns in one game that were not the colour the board needed most (the colour whose blocks the most pairs of merges were waiting for; spawns with no single most-needed colour are skipped); the table gives its mean and 90th percentile over games, and a lower number means the bias answers need sooner. ");
            sb.Append("**Danger mean** is the average danger (0 to 100) the colour policy saw at a spawn. ");
            sb.Append("**Spawns near cap %** is the share of all spawns made with help at ").Append(SpawnTuningRunner.NearCapShare.ToString(Inv)).Append("% or more of its maximum (the full maximum needs 100% danger, a full board with no merges), and **Spawns helped %** is the share made with any help at all (both are 0 for Uniform). ");
            sb.Append("**Hopeless %** is the share of games that ended in game over with one colour making up at least ").Append(SpawnTuningRunner.DominantShare.ToString(Inv)).Append("% of the blocks, the kind of ending the bias is meant to prevent. ");
            sb.Append("**Move cap %** is the share of games still going after ").Append(run.MoveCap.ToString(Inv)).Append(" moves, which were stopped there. ");
            sb.Append("A good profile lowers Drought and Hopeless against Uniform without making games so long that most hit the move cap.\n");
            return sb.ToString();
        }

        public static string Csv(SpawnTuningRun run)
        {
            var sb = new StringBuilder();
            sb.Append("mode,profile,seed,moves,score,end,longest_drought,spawns,mean_danger,spawns_near_cap,spawns_helped,hopeless_dominant\n");
            foreach (var r in run.Results)
            {
                sb.Append(r.Mode).Append(',').Append(r.Profile).Append(',').Append(r.Seed.ToString(Inv))
                    .Append(',').Append(r.Moves.ToString(Inv)).Append(',').Append(r.Score.ToString(Inv))
                    .Append(',').Append(r.End).Append(',').Append(r.LongestDrought.ToString(Inv))
                    .Append(',').Append(r.Spawns.ToString(Inv))
                    .Append(',').Append((r.Spawns == 0 ? 0 : (double)r.DangerSum / r.Spawns).ToString("0.0", Inv))
                    .Append(',').Append(r.SpawnsAtCap.ToString(Inv))
                    .Append(',').Append(r.SpawnsWithHelp.ToString(Inv)).Append(',').Append(r.HopelessDominant ? 1 : 0)
                    .Append('\n');
            }
            return sb.ToString();
        }

        static string F1(double value) => value.ToString("0.0", Inv);
    }
}

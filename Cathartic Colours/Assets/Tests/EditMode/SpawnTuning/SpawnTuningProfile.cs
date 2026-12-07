// Spawn tuning profiles (CC-035.4): a named spawn colour policy setting, read from a simple text file.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Simulation.Tests
{
    /// <summary>
    /// One profile of the tuning tool: the Uniform baseline (today's game) or a need-biased policy with its settings.
    /// Profile file format: one profile per line, <c>name key=value key=value ...</c>, <c>#</c> starts a comment.
    /// Keys: measure=MergePotential|Local, depth, fill, merges, mergecap, help, helpexp, helpcap, comfort=on|off,
    /// comfortat, comfortexp, comfortcap. Missing keys take the defaults below. <c>policy=uniform</c> (or the name
    /// <c>uniform</c>) makes the line the baseline.
    /// </summary>
    internal sealed class SpawnTuningProfile
    {
        public const string BaselineName = "Uniform";

        public string Name;
        public bool IsUniform;
        public SpawnBiasSettings Settings;

        /// <summary>The settings a line starts from: the default need and danger, help 30 / 1.5 / 50, comfort off (25 / 1 / 30 if turned on).</summary>
        public static SpawnBiasSettings DefaultSettings => new SpawnBiasSettings
        {
            Need = NeedSettings.Default,
            Danger = DangerSettings.Default,
            HelpThreshold = 30,
            HelpExponent = 1.5f,
            HelpCap = 50,
            ComfortEnabled = false,
            ComfortThreshold = 25,
            ComfortExponent = 1f,
            ComfortCap = 30
        };

        public static SpawnTuningProfile Baseline() =>
            new SpawnTuningProfile { Name = BaselineName, IsUniform = true, Settings = DefaultSettings };

        /// <summary>The need and danger settings used to measure each spawn (the profile's own, or the defaults for Uniform).</summary>
        public NeedSettings MeasureNeed => IsUniform ? NeedSettings.Default : Settings.Need;
        public DangerSettings MeasureDanger => IsUniform ? DangerSettings.Default : Settings.Danger;

        /// <summary>The rules of a game with this profile: the mode's own, with the need-biased policy unless Uniform.</summary>
        public GameRules BuildRules(GameMode mode)
        {
            var rules = GameRules.For(mode, StepSettings.Default);
            if (!IsUniform)
            {
                rules.SpawnColor = SpawnColorPolicyKind.NeedBiased;
                rules.Bias = SpawnBias.Create(Settings);
            }
            return rules;
        }

        /// <summary>The full settings in one line, as the profile file would write them.</summary>
        public string Describe()
        {
            if (IsUniform)
                return "policy=uniform";
            var s = Settings;
            var sb = new StringBuilder();
            sb.Append("measure=").Append(s.Need.Measure);
            sb.Append(" depth=").Append(s.Need.Depth.ToString(CultureInfo.InvariantCulture));
            sb.Append(" fill=").Append(s.Danger.FillWeight.ToString(CultureInfo.InvariantCulture));
            sb.Append(" merges=").Append(s.Danger.MergeWeight.ToString(CultureInfo.InvariantCulture));
            sb.Append(" mergecap=").Append(s.Danger.MergeCap.ToString(CultureInfo.InvariantCulture));
            sb.Append(" help=").Append(s.HelpThreshold.ToString(CultureInfo.InvariantCulture));
            sb.Append(" helpexp=").Append(s.HelpExponent.ToString(CultureInfo.InvariantCulture));
            sb.Append(" helpcap=").Append(s.HelpCap.ToString(CultureInfo.InvariantCulture));
            sb.Append(" comfort=").Append(s.ComfortEnabled ? "on" : "off");
            sb.Append(" comfortat=").Append(s.ComfortThreshold.ToString(CultureInfo.InvariantCulture));
            sb.Append(" comfortexp=").Append(s.ComfortExponent.ToString(CultureInfo.InvariantCulture));
            sb.Append(" comfortcap=").Append(s.ComfortCap.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        public static List<SpawnTuningProfile> ParseFile(string path)
        {
            try
            {
                return Parse(File.ReadAllLines(path));
            }
            catch (FormatException e)
            {
                throw new FormatException($"{path}: {e.Message}", e);
            }
        }

        /// <summary>Parses profile lines. A bad line throws a <see cref="FormatException"/> that names its line number (1-based).</summary>
        public static List<SpawnTuningProfile> Parse(IEnumerable<string> lines)
        {
            var profiles = new List<SpawnTuningProfile>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int lineNumber = 0;
            foreach (var raw in lines)
            {
                lineNumber++;
                var line = raw;
                int hash = line.IndexOf('#');
                if (hash >= 0)
                    line = line.Substring(0, hash);
                line = line.Trim();
                if (line.Length == 0)
                    continue;
                try
                {
                    var profile = ParseLine(line);
                    if (!names.Add(profile.Name))
                        throw new FormatException($"the name '{profile.Name}' is used twice");
                    profiles.Add(profile);
                }
                catch (FormatException e)
                {
                    throw new FormatException($"line {lineNumber}: {e.Message} ('{raw.Trim()}')", e);
                }
            }
            return profiles;
        }

        /// <summary>The baseline first, any other Uniform line dropped, then the rest in file order.</summary>
        public static List<SpawnTuningProfile> WithBaselineFirst(IEnumerable<SpawnTuningProfile> profiles)
        {
            var result = new List<SpawnTuningProfile> { Baseline() };
            foreach (var p in profiles)
                if (!p.IsUniform)
                    result.Add(p);
            return result;
        }

        static SpawnTuningProfile ParseLine(string line)
        {
            var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var name = parts[0];
            if (name.IndexOf('=') >= 0)
                throw new FormatException("a profile starts with its name, then key=value pairs");

            var profile = new SpawnTuningProfile { Name = name, Settings = DefaultSettings };
            if (string.Equals(name, BaselineName, StringComparison.OrdinalIgnoreCase))
            {
                profile.Name = BaselineName;
                profile.IsUniform = true;
            }
            var s = profile.Settings;
            for (int i = 1; i < parts.Length; i++)
            {
                int eq = parts[i].IndexOf('=');
                if (eq <= 0 || eq == parts[i].Length - 1)
                    throw new FormatException($"'{parts[i]}' is not key=value");
                var key = parts[i].Substring(0, eq).ToLowerInvariant();
                var value = parts[i].Substring(eq + 1);
                switch (key)
                {
                    case "policy":
                        if (string.Equals(value, "uniform", StringComparison.OrdinalIgnoreCase)) profile.IsUniform = true;
                        else if (string.Equals(value, "needbiased", StringComparison.OrdinalIgnoreCase)) profile.IsUniform = false;
                        else throw new FormatException($"policy must be uniform or needbiased, not '{value}'");
                        break;
                    case "measure":
                        if (string.Equals(value, "MergePotential", StringComparison.OrdinalIgnoreCase)) s.Need.Measure = NeedMeasure.MergePotential;
                        else if (string.Equals(value, "Local", StringComparison.OrdinalIgnoreCase)) s.Need.Measure = NeedMeasure.Local;
                        else throw new FormatException($"measure must be MergePotential or Local, not '{value}'");
                        break;
                    case "depth": s.Need.Depth = Int(key, value); break;
                    case "fill": s.Danger.FillWeight = Int(key, value); break;
                    case "merges": s.Danger.MergeWeight = Int(key, value); break;
                    case "mergecap": s.Danger.MergeCap = Int(key, value); break;
                    case "help": s.HelpThreshold = Int(key, value); break;
                    case "helpexp": s.HelpExponent = Float(key, value); break;
                    case "helpcap": s.HelpCap = Int(key, value); break;
                    case "comfort":
                        if (string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)) s.ComfortEnabled = true;
                        else if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase)) s.ComfortEnabled = false;
                        else throw new FormatException($"comfort must be on or off, not '{value}'");
                        break;
                    case "comfortat": s.ComfortThreshold = Int(key, value); break;
                    case "comfortexp": s.ComfortExponent = Float(key, value); break;
                    case "comfortcap": s.ComfortCap = Int(key, value); break;
                    default: throw new FormatException($"unknown key '{key}'");
                }
            }
            profile.Settings = s;
            return profile;
        }

        static int Int(string key, string value)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result))
                throw new FormatException($"{key} must be a whole number, not '{value}'");
            return result;
        }

        static float Float(string key, string value)
        {
            if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result))
                throw new FormatException($"{key} must be a number, not '{value}'");
            return result;
        }
    }
}

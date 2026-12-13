using System;
using System.Collections.Generic;
using System.IO;

namespace DeskLoafWin
{
    public enum ActivityLevel
    {
        Calm,
        Normal,
        Active
    }

    public enum Direction
    {
        Left,
        Right
    }

    public struct DoubleRange
    {
        public double Min;
        public double Max;

        public DoubleRange(double min, double max)
        {
            Min = min;
            Max = max;
        }
    }

    public struct IntRange
    {
        public int Min;
        public int Max;

        public IntRange(int min, int max)
        {
            Min = min;
            Max = max;
        }
    }

    public sealed class LevelMultipliers
    {
        public double Calm { get; private set; }
        public double Normal { get; private set; }
        public double Active { get; private set; }

        public LevelMultipliers(double calm, double normal, double active)
        {
            Calm = calm;
            Normal = normal;
            Active = active;
        }

        public double ValueFor(ActivityLevel level)
        {
            switch (level)
            {
                case ActivityLevel.Calm: return Calm;
                case ActivityLevel.Normal: return Normal;
                case ActivityLevel.Active: return Active;
                default: return Normal;
            }
        }
    }

    public sealed class BehaviorProfile
    {
        public DoubleRange SeatedSeconds { get; private set; }
        public DoubleRange SleepSeconds { get; private set; }
        public DoubleRange? LoafSeconds { get; private set; }
        public double StretchAfterWakeChance { get; private set; }
        public double YawnCooldownSeconds { get; private set; }
        public IntRange WalkCycles { get; private set; }
        public double WalkSourcePixelsPerSecond { get; private set; }
        public double WalkWeight { get; private set; }
        public double SleepWeight { get; private set; }
        public double? SeatedNextWalkWeight { get; private set; }
        public double? SeatedNextLoafWeight { get; private set; }
        public double? SeatedNextSleepWeight { get; private set; }
        public double? LoafNextSeatedWeight { get; private set; }
        public double? LoafNextSleepWeight { get; private set; }
        public double? SleepNextSeatedWeight { get; private set; }
        public double? SleepNextLoafWeight { get; private set; }
        public int? SleepLoafRepeatWindow { get; private set; }
        public Dictionary<string, LevelMultipliers> ActivityLevelMultipliers { get; private set; }
        public double YawnWeight { get; private set; }

        public static readonly BehaviorProfile Standard = new BehaviorProfile(
            new DoubleRange(20.0, 90.0),
            new DoubleRange(60.0, 300.0),
            null,
            0.6,
            240.0,
            new IntRange(3, 12),
            180.0,
            50.0,
            40.0,
            null, null, null, null, null, null, null, null, null,
            10.0);

        public BehaviorProfile(
            DoubleRange seatedSeconds,
            DoubleRange sleepSeconds,
            DoubleRange? loafSeconds,
            double stretchAfterWakeChance,
            double yawnCooldownSeconds,
            IntRange walkCycles,
            double walkSourcePixelsPerSecond,
            double walkWeight,
            double sleepWeight,
            double? seatedNextWalkWeight,
            double? seatedNextLoafWeight,
            double? seatedNextSleepWeight,
            double? loafNextSeatedWeight,
            double? loafNextSleepWeight,
            double? sleepNextSeatedWeight,
            double? sleepNextLoafWeight,
            int? sleepLoafRepeatWindow,
            Dictionary<string, LevelMultipliers> activityLevelMultipliers,
            double yawnWeight)
        {
            SeatedSeconds = seatedSeconds;
            SleepSeconds = sleepSeconds;
            LoafSeconds = loafSeconds;
            StretchAfterWakeChance = stretchAfterWakeChance;
            YawnCooldownSeconds = yawnCooldownSeconds;
            WalkCycles = walkCycles;
            WalkSourcePixelsPerSecond = walkSourcePixelsPerSecond;
            WalkWeight = walkWeight;
            SleepWeight = sleepWeight;
            SeatedNextWalkWeight = seatedNextWalkWeight;
            SeatedNextLoafWeight = seatedNextLoafWeight;
            SeatedNextSleepWeight = seatedNextSleepWeight;
            LoafNextSeatedWeight = loafNextSeatedWeight;
            LoafNextSleepWeight = loafNextSleepWeight;
            SleepNextSeatedWeight = sleepNextSeatedWeight;
            SleepNextLoafWeight = sleepNextLoafWeight;
            SleepLoafRepeatWindow = sleepLoafRepeatWindow;
            ActivityLevelMultipliers = activityLevelMultipliers;
            YawnWeight = yawnWeight;
        }

        public static BehaviorProfile LoadBeside(string runtimePath)
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(runtimePath));
            string behaviorPath = Path.Combine(dir, "behavior.json");
            if (!File.Exists(behaviorPath))
            {
                return Standard;
            }

            string json = File.ReadAllText(behaviorPath);
            Dictionary<string, object> obj = JsonUtil.ParseObject(json, behaviorPath);

            DoubleRange seatedSeconds = ParseDoubleRange(obj, "seatedSeconds", behaviorPath);
            DoubleRange sleepSeconds = ParseDoubleRange(obj, "sleepSeconds", behaviorPath);
            DoubleRange? loafSeconds = ParseOptionalLoafRange(obj, behaviorPath);

            double stretchAfterWakeChance = JsonUtil.GetDouble(obj, "stretchAfterWakeChance", behaviorPath);
            double yawnCooldownSeconds = JsonUtil.GetDouble(obj, "yawnCooldownSeconds", behaviorPath);
            IntRange walkCycles = ParseIntRange(obj, "walkCycles", behaviorPath);
            double walkSourcePixelsPerSecond = JsonUtil.GetDouble(obj, "walkSourcePixelsPerSecond", behaviorPath);
            double walkWeight = JsonUtil.GetDouble(obj, "walkWeight", behaviorPath);
            double sleepWeight = JsonUtil.GetDouble(obj, "sleepWeight", behaviorPath);
            double yawnWeight = JsonUtil.GetDouble(obj, "yawnWeight", behaviorPath);

            double? seatedNextWalkWeight = JsonUtil.GetOptionalDouble(obj, "seatedNextWalkWeight", behaviorPath);
            double? seatedNextLoafWeight = JsonUtil.GetOptionalDouble(obj, "seatedNextLoafWeight", behaviorPath);
            double? seatedNextSleepWeight = JsonUtil.GetOptionalDouble(obj, "seatedNextSleepWeight", behaviorPath);
            double? loafNextSeatedWeight = JsonUtil.GetOptionalDouble(obj, "loafNextSeatedWeight", behaviorPath);
            double? loafNextSleepWeight = JsonUtil.GetOptionalDouble(obj, "loafNextSleepWeight", behaviorPath);
            double? sleepNextSeatedWeight = JsonUtil.GetOptionalDouble(obj, "sleepNextSeatedWeight", behaviorPath);
            double? sleepNextLoafWeight = JsonUtil.GetOptionalDouble(obj, "sleepNextLoafWeight", behaviorPath);

            int? sleepLoafRepeatWindow = JsonUtil.GetOptionalInt(obj, "sleepLoafRepeatWindow", behaviorPath);
            if (sleepLoafRepeatWindow.HasValue && (sleepLoafRepeatWindow.Value < 2 || sleepLoafRepeatWindow.Value > 32))
            {
                throw new InvalidDataException("Invalid behavior.json field sleepLoafRepeatWindow: expected an integer from 2 through 32.");
            }

            Dictionary<string, LevelMultipliers> multipliers = ParseMultipliers(obj, behaviorPath);

            double[] weights = new double[]
            {
                walkWeight, sleepWeight, yawnWeight,
                seatedNextWalkWeight.HasValue ? seatedNextWalkWeight.Value : 0.0,
                seatedNextLoafWeight.HasValue ? seatedNextLoafWeight.Value : 0.0,
                seatedNextSleepWeight.HasValue ? seatedNextSleepWeight.Value : 0.0,
                loafNextSeatedWeight.HasValue ? loafNextSeatedWeight.Value : 0.0,
                loafNextSleepWeight.HasValue ? loafNextSleepWeight.Value : 0.0,
                sleepNextSeatedWeight.HasValue ? sleepNextSeatedWeight.Value : 0.0,
                sleepNextLoafWeight.HasValue ? sleepNextLoafWeight.Value : 0.0
            };

            if (seatedSeconds.Min < 1.0 || sleepSeconds.Min < 1.0 ||
                double.IsInfinity(seatedSeconds.Max) || double.IsInfinity(sleepSeconds.Max) ||
                stretchAfterWakeChance < 0.0 || stretchAfterWakeChance > 1.0 ||
                double.IsInfinity(yawnCooldownSeconds) || yawnCooldownSeconds < 0.0 ||
                walkCycles.Min < 1 || walkCycles.Min > 100 ||
                walkCycles.Max < 1 || walkCycles.Max > 100 ||
                walkSourcePixelsPerSecond < 1.0 || walkSourcePixelsPerSecond > 1000.0 ||
                walkWeight + sleepWeight + yawnWeight <= 0.0)
            {
                throw new InvalidDataException("Invalid behavior.json base duration, movement, or transition weight.");
            }

            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] < 0.0 || weights[i] > 1000.0)
                {
                    throw new InvalidDataException("Invalid behavior.json base duration, movement, or transition weight.");
                }
            }

            return new BehaviorProfile(
                seatedSeconds, sleepSeconds, loafSeconds,
                stretchAfterWakeChance, yawnCooldownSeconds,
                walkCycles, walkSourcePixelsPerSecond,
                walkWeight, sleepWeight,
                seatedNextWalkWeight, seatedNextLoafWeight, seatedNextSleepWeight,
                loafNextSeatedWeight, loafNextSleepWeight,
                sleepNextSeatedWeight, sleepNextLoafWeight,
                sleepLoafRepeatWindow, multipliers, yawnWeight);
        }

        private static DoubleRange ParseDoubleRange(Dictionary<string, object> obj, string key, string context)
        {
            double[] values = JsonUtil.GetDoubleArray(obj, key, context);
            if (values.Length != 2 || values[0] > values[1])
            {
                throw new InvalidDataException(string.Format("Invalid range for '{0}' in {1}.", key, context));
            }
            return new DoubleRange(values[0], values[1]);
        }

        private static IntRange ParseIntRange(Dictionary<string, object> obj, string key, string context)
        {
            int[] values = JsonUtil.GetIntArray(obj, key, context);
            if (values.Length != 2 || values[0] > values[1])
            {
                throw new InvalidDataException(string.Format("Invalid range for '{0}' in {1}.", key, context));
            }
            return new IntRange(values[0], values[1]);
        }

        private static DoubleRange? ParseOptionalLoafRange(Dictionary<string, object> obj, string context)
        {
            double[] values = JsonUtil.GetOptionalDoubleArray(obj, "loafSeconds", context);
            if (values == null)
            {
                return null;
            }
            if (values.Length != 2 || values[0] < 1.0 || values[0] > values[1])
            {
                throw new InvalidDataException("Invalid behavior.json field loafSeconds: expected a finite ordered range with lower bound >= 1.");
            }
            return new DoubleRange(values[0], values[1]);
        }

        private static Dictionary<string, LevelMultipliers> ParseMultipliers(Dictionary<string, object> obj, string context)
        {
            Dictionary<string, object> raw = JsonUtil.GetOptionalDict(obj, "activityLevelMultipliers", context);
            if (raw == null)
            {
                return null;
            }
            Dictionary<string, LevelMultipliers> result = new Dictionary<string, LevelMultipliers>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, object> kv in raw)
            {
                string section = kv.Key;
                if (section != "seated" && section != "loaf" && section != "sleep")
                {
                    throw new InvalidDataException(string.Format("Invalid behavior.json field activityLevelMultipliers.{0}: unknown scheduler section.", section));
                }
                Dictionary<string, object> levels = kv.Value as Dictionary<string, object>;
                if (levels == null || levels.Count != 3 ||
                    !levels.ContainsKey("calm") || !levels.ContainsKey("normal") || !levels.ContainsKey("active"))
                {
                    throw new InvalidDataException(string.Format("Invalid behavior.json field activityLevelMultipliers.{0}: expected calm, normal, and active values.", section));
                }

                double calm = ParseMultiplierValue(levels["calm"], section, "calm", context);
                double normal = ParseMultiplierValue(levels["normal"], section, "normal", context);
                double active = ParseMultiplierValue(levels["active"], section, "active", context);
                result[section] = new LevelMultipliers(calm, normal, active);
            }
            return result;
        }

        private static double ParseMultiplierValue(object raw, string section, string level, string context)
        {
            double v = JsonUtil.AsDouble(raw, string.Format("activityLevelMultipliers.{0}.{1}", section, level), context);
            if (v < 0.1 || v > 10.0)
            {
                throw new InvalidDataException(string.Format("Invalid behavior.json field activityLevelMultipliers.{0}.{1}: expected a finite value from 0.1 through 10.", section, level));
            }
            return v;
        }
    }

    public sealed class PetRandom
    {
        private ulong state;

        public PetRandom()
        {
            byte[] buf = Guid.NewGuid().ToByteArray();
            state = BitConverter.ToUInt64(buf, 0) ^ BitConverter.ToUInt64(buf, 8);
        }

        public PetRandom(ulong seed)
        {
            state = seed;
        }

        public ulong NextUInt64()
        {
            state += 0x9e3779b97f4a7c15UL;
            ulong value = state;
            value = (value ^ (value >> 30)) * 0xbf58476d1ce4e5b9UL;
            value = (value ^ (value >> 27)) * 0x94d049bb133111ebUL;
            return value ^ (value >> 31);
        }

        public double NextDouble()
        {
            return (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);
        }

        public double NextDouble(double min, double max)
        {
            if (max <= min)
            {
                return min;
            }
            return min + (max - min) * NextDouble();
        }

        public int NextIntInclusive(int min, int max)
        {
            if (max <= min)
            {
                return min;
            }
            ulong span = (ulong)(max - min + 1);
            return min + (int)(NextUInt64() % span);
        }
    }

    public enum ScheduledKind
    {
        Walk,
        Sleep,
        Loaf,
        Seated,
        Yawn
    }

    public sealed class ScheduledAction
    {
        public ScheduledKind Kind { get; private set; }
        public Direction WalkDirection { get; private set; }
        public double Destination { get; private set; }

        public ScheduledAction(ScheduledKind kind)
        {
            Kind = kind;
            WalkDirection = Direction.Right;
            Destination = 0.0;
        }

        public ScheduledAction(Direction direction, double destination)
        {
            Kind = ScheduledKind.Walk;
            WalkDirection = direction;
            Destination = destination;
        }
    }

    public sealed class BehaviorScheduler
    {
        private readonly BehaviorProfile profile;
        private readonly PetCapabilities capabilities;
        private readonly PetRandom random;
        private ScheduledKind? last;
        private double nextYawn;
        private readonly List<ScheduledKind> recentRest = new List<ScheduledKind>();

        public BehaviorProfile Profile { get { return profile; } }

        public BehaviorScheduler(BehaviorProfile profile, PetCapabilities capabilities)
            : this(profile, capabilities, new PetRandom())
        {
        }

        public BehaviorScheduler(BehaviorProfile profile, PetCapabilities capabilities, ulong seed)
            : this(profile, capabilities, new PetRandom(seed))
        {
        }

        private BehaviorScheduler(BehaviorProfile profile, PetCapabilities capabilities, PetRandom random)
        {
            this.profile = profile;
            this.capabilities = capabilities;
            this.random = random;
        }

        public double SeatedDelay(ActivityLevel level)
        {
            double fallback = level == ActivityLevel.Calm ? 1.35 : (level == ActivityLevel.Active ? 0.7 : 1.0);
            return random.NextDouble(profile.SeatedSeconds.Min, profile.SeatedSeconds.Max) * Multiplier("seated", level, fallback);
        }

        public double LoafDelay(ActivityLevel level)
        {
            DoubleRange range = profile.LoafSeconds.HasValue ? profile.LoafSeconds.Value : new DoubleRange(60.0, 240.0);
            double fallback = level == ActivityLevel.Calm ? 1.25 : (level == ActivityLevel.Active ? 0.75 : 1.0);
            return random.NextDouble(range.Min, range.Max) * Multiplier("loaf", level, fallback);
        }

        public double SleepDelay(ActivityLevel level)
        {
            double fallback = level == ActivityLevel.Calm ? 1.2 : (level == ActivityLevel.Active ? 0.8 : 1.0);
            return random.NextDouble(profile.SleepSeconds.Min, profile.SleepSeconds.Max) * Multiplier("sleep", level, fallback);
        }

        private double Multiplier(string state, ActivityLevel level, double fallback)
        {
            if (profile.ActivityLevelMultipliers != null)
            {
                LevelMultipliers lm;
                if (profile.ActivityLevelMultipliers.TryGetValue(state, out lm))
                {
                    return lm.ValueFor(level);
                }
            }
            return fallback;
        }

        public void RecordRest(string kind)
        {
            ScheduledKind mapped;
            if (kind == "loaf")
            {
                mapped = ScheduledKind.Loaf;
            }
            else if (kind == "sleep")
            {
                mapped = ScheduledKind.Sleep;
            }
            else if (kind == "seated")
            {
                mapped = ScheduledKind.Seated;
            }
            else
            {
                return;
            }

            recentRest.Add(mapped);
            if (recentRest.Count > 4)
            {
                recentRest.RemoveAt(0);
            }
        }

        public bool ShouldStretchAfterWake()
        {
            return capabilities.Stretch && random.NextDouble() < profile.StretchAfterWakeChance;
        }

        public void RecordYawn(double time)
        {
            if (capabilities.Yawn)
            {
                nextYawn = time + profile.YawnCooldownSeconds;
            }
        }

        public ScheduledAction Choose(double time, string state, double x, DoubleRange range, double rightStride, double leftStride)
        {
            List<WalkOption> walkOptions = new List<WalkOption>();
            AddWalkOption(walkOptions, Direction.Left, x - range.Min, leftStride);
            AddWalkOption(walkOptions, Direction.Right, range.Max - x, rightStride);

            int window = profile.SleepLoafRepeatWindow.HasValue ? profile.SleepLoafRepeatWindow.Value : 3;
            int startIdx = Math.Max(0, recentRest.Count - Math.Max(0, window));
            int suffixLen = recentRest.Count - startIdx;
            bool repeatedCycle = false;
            if (suffixLen >= 2)
            {
                ScheduledKind penult = recentRest[recentRest.Count - 2];
                ScheduledKind ult = recentRest[recentRest.Count - 1];
                if (state == "loaf")
                {
                    repeatedCycle = (penult == ScheduledKind.Sleep && ult == ScheduledKind.Loaf);
                }
                else
                {
                    repeatedCycle = (penult == ScheduledKind.Loaf && ult == ScheduledKind.Sleep);
                }
            }

            List<WeightedOption> options = new List<WeightedOption>();
            if (state == "loaf")
            {
                options.Add(new WeightedOption(ScheduledKind.Seated, profile.LoafNextSeatedWeight.HasValue ? profile.LoafNextSeatedWeight.Value : 60.0));
                double sleepW = (!capabilities.SleepLoaf || repeatedCycle) ? 0.0 : (profile.LoafNextSleepWeight.HasValue ? profile.LoafNextSleepWeight.Value : 40.0);
                options.Add(new WeightedOption(ScheduledKind.Sleep, sleepW));
            }
            else if (state == "sleep")
            {
                options.Add(new WeightedOption(ScheduledKind.Seated, profile.SleepNextSeatedWeight.HasValue ? profile.SleepNextSeatedWeight.Value : 60.0));
                double loafW = (!capabilities.SleepLoaf || !profile.LoafSeconds.HasValue || repeatedCycle) ? 0.0 : (profile.SleepNextLoafWeight.HasValue ? profile.SleepNextLoafWeight.Value : 40.0);
                options.Add(new WeightedOption(ScheduledKind.Loaf, loafW));
            }
            else
            {
                bool loafEnabled = capabilities.Loaf && profile.LoafSeconds.HasValue;
                AddFilteredSeatedOption(options, ScheduledKind.Walk, walkOptions.Count == 0 ? 0.0 : (profile.SeatedNextWalkWeight.HasValue ? profile.SeatedNextWalkWeight.Value : profile.WalkWeight));
                AddFilteredSeatedOption(options, ScheduledKind.Loaf, loafEnabled ? (profile.SeatedNextLoafWeight.HasValue ? profile.SeatedNextLoafWeight.Value : 0.0) : 0.0);
                AddFilteredSeatedOption(options, ScheduledKind.Sleep, capabilities.Sleep ? (profile.SeatedNextSleepWeight.HasValue ? profile.SeatedNextSleepWeight.Value : profile.SleepWeight) : 0.0);
                AddFilteredSeatedOption(options, ScheduledKind.Yawn, (capabilities.Yawn && time >= nextYawn) ? profile.YawnWeight : 0.0);
            }

            double total = 0.0;
            for (int i = 0; i < options.Count; i++)
            {
                total += options[i].Weight;
            }
            if (total <= 0.0)
            {
                last = null;
                return null;
            }

            double roll = random.NextDouble() * total;
            for (int i = 0; i < options.Count; i++)
            {
                WeightedOption opt = options[i];
                if (roll < opt.Weight)
                {
                    last = opt.Kind;
                    switch (opt.Kind)
                    {
                        case ScheduledKind.Walk:
                        {
                            int pick = random.NextIntInclusive(0, walkOptions.Count - 1);
                            WalkOption wo = walkOptions[pick];
                            int minCycles = Math.Min(profile.WalkCycles.Min, wo.Limit);
                            int cycles = random.NextIntInclusive(minCycles, wo.Limit);
                            double sign = wo.Direction == Direction.Left ? -1.0 : 1.0;
                            double destination = x + sign * wo.Stride * cycles;
                            double clamped = Math.Min(Math.Max(destination, range.Min), range.Max);
                            return new ScheduledAction(wo.Direction, clamped);
                        }
                        case ScheduledKind.Sleep:
                            return new ScheduledAction(ScheduledKind.Sleep);
                        case ScheduledKind.Loaf:
                            return new ScheduledAction(ScheduledKind.Loaf);
                        case ScheduledKind.Seated:
                            return new ScheduledAction(ScheduledKind.Seated);
                        case ScheduledKind.Yawn:
                            RecordYawn(time);
                            return new ScheduledAction(ScheduledKind.Yawn);
                    }
                }
                roll -= opt.Weight;
            }
            return null;
        }

        private void AddWalkOption(List<WalkOption> list, Direction direction, double available, double stride)
        {
            if (stride > 0.0 && available >= stride)
            {
                int limit = (int)Math.Min(profile.WalkCycles.Max, Math.Floor(available / stride));
                if (limit >= 1)
                {
                    list.Add(new WalkOption(direction, stride, limit));
                }
            }
        }

        private void AddFilteredSeatedOption(List<WeightedOption> list, ScheduledKind kind, double weight)
        {
            if ((!last.HasValue || last.Value != kind) && weight > 0.0)
            {
                list.Add(new WeightedOption(kind, weight));
            }
        }

        private struct WalkOption
        {
            public readonly Direction Direction;
            public readonly double Stride;
            public readonly int Limit;

            public WalkOption(Direction direction, double stride, int limit)
            {
                Direction = direction;
                Stride = stride;
                Limit = limit;
            }
        }

        private struct WeightedOption
        {
            public readonly ScheduledKind Kind;
            public readonly double Weight;

            public WeightedOption(ScheduledKind kind, double weight)
            {
                Kind = kind;
                Weight = weight;
            }
        }
    }
}

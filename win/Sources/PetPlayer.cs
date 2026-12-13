using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace DeskLoafWin
{
    public enum ActivityKind
    {
        Seated,
        Loaf,
        WalkLeft,
        WalkRight,
        Sleep,
        Stretch,
        Yawn
    }

    public sealed class PetCapabilities
    {
        public bool WalkTransitions { get; private set; }
        public bool Sleep { get; private set; }
        public bool Loaf { get; private set; }
        public bool SleepLoaf { get; private set; }
        public bool Stretch { get; private set; }
        public bool Yawn { get; private set; }

        public PetCapabilities(bool walkTransitions, bool sleep, bool loaf, bool sleepLoaf, bool stretch, bool yawn)
        {
            WalkTransitions = walkTransitions;
            Sleep = sleep;
            Loaf = loaf;
            SleepLoaf = sleepLoaf;
            Stretch = stretch;
            Yawn = yawn;
        }
    }

    public sealed class PetPlayer
    {
        private enum Phase
        {
            Seated,
            StandLeft,
            StandRight,
            WalkLeft,
            WalkRight,
            SitLeft,
            SitRight,
            SeatedToLoaf,
            Loaf,
            LoafToSeated,
            LoafToSleep,
            SleepingToLoaf,
            LieDown,
            Sleeping,
            WakeUp,
            Stretch,
            Yawn
        }

        private struct BlinkEntry
        {
            public int Index;
            public double End;

            public BlinkEntry(int index, double end)
            {
                Index = index;
                End = end;
            }
        }

        private static readonly string[] CoreClipIds = new string[] { "seated-idle", "walk-left", "walk-right" };
        private static readonly string[] WalkTransitionClipIds = new string[] { "stand-left", "sit-left", "stand-right", "sit-right" };
        private static readonly string[] SleepGroupClipIds = new string[] { "sleeping-idle", "lie-down", "wake-up" };
        private static readonly string[] LoafGroupClipIds = new string[] { "loaf-idle", "seated-to-loaf", "loaf-to-seated" };
        private static readonly string[] SleepLoafGroupClipIds = new string[] { "loaf-to-sleep", "sleep-to-loaf" };
        private static readonly HashSet<string> LoopClipIds = new HashSet<string>(
            new string[] { "seated-idle", "walk-left", "walk-right", "sleeping-idle", "loaf-idle" },
            StringComparer.Ordinal);

        private readonly SpriteLibrary library;
        private readonly PetCapabilities capabilities;
        private readonly ActivityKind[] demoActivities;
        private readonly double walkSpeed;
        private readonly PetRandom random;
        private Phase phase = Phase.Seated;
        private double elapsed;
        private readonly List<BlinkEntry> blinkCycle = new List<BlinkEntry>();
        private int lastFidgetIndex = -1;
        private int walkCycles;
        private int? demoIndex;
        private double? walkDestination;

        private ActivityKind activity = ActivityKind.Seated;
        private double x;
        private DoubleRange horizontalRange = new DoubleRange(0.0, 0.0);
        private double pointsPerPixel = 1.0;

        public PetCapabilities Capabilities { get { return capabilities; } }
        public bool IsDemo { get { return demoIndex.HasValue; } }
        public bool IsSeated { get { return phase == Phase.Seated && activity == ActivityKind.Seated; } }
        public bool IsLoafing { get { return phase == Phase.Loaf && activity == ActivityKind.Loaf; } }
        public bool IsSleeping { get { return phase == Phase.Sleeping && activity == ActivityKind.Sleep; } }
        public ActivityKind Activity { get { return activity; } }
        public double X { get { return x; } }
        public DoubleRange HorizontalRange { get { return horizontalRange; } }
        public string ClipId { get { return PhaseToClipId(phase); } }
        private SpriteClip Clip { get { return library.Clips[ClipId]; } }

        public PetPlayer(SpriteLibrary library, double walkSpeed)
            : this(library, walkSpeed, new PetRandom())
        {
        }

        public PetPlayer(SpriteLibrary library, double walkSpeed, ulong seed)
            : this(library, walkSpeed, new PetRandom(seed))
        {
        }

        private PetPlayer(SpriteLibrary library, double walkSpeed, PetRandom random)
        {
            this.library = library;
            this.walkSpeed = walkSpeed;
            this.random = random;

            HashSet<string> ids = new HashSet<string>(library.Clips.Keys, StringComparer.Ordinal);
            List<string> missing = new List<string>();
            for (int i = 0; i < CoreClipIds.Length; i++)
            {
                if (!ids.Contains(CoreClipIds[i]))
                {
                    missing.Add(CoreClipIds[i]);
                }
            }
            if (missing.Count > 0)
            {
                throw new InvalidDataException(string.Format("Runtime missing required clips: {0}.", string.Join(", ", missing.ToArray())));
            }

            bool walkTransitions = IncludesGroup(ids, WalkTransitionClipIds);
            bool sleep = IncludesGroup(ids, SleepGroupClipIds);
            bool loaf = IncludesGroup(ids, LoafGroupClipIds);
            bool sleepLoaf = IncludesGroup(ids, SleepLoafGroupClipIds);
            if (sleepLoaf && !(sleep && loaf))
            {
                throw new InvalidDataException("Sleep/loaf transitions require both sleep and loaf support.");
            }

            foreach (KeyValuePair<string, SpriteClip> kv in library.Clips)
            {
                SpritePlayback expected = LoopClipIds.Contains(kv.Key) ? SpritePlayback.Loop : SpritePlayback.Once;
                if (kv.Value.Playback != expected)
                {
                    throw new InvalidDataException(string.Format("{0} playback must be {1}.", kv.Key, expected == SpritePlayback.Loop ? "loop" : "once"));
                }
            }

            bool stretch = ids.Contains("stretch");
            bool yawn = ids.Contains("yawn");
            capabilities = new PetCapabilities(walkTransitions, sleep, loaf, sleepLoaf, stretch, yawn);

            List<ActivityKind> demo = new List<ActivityKind>();
            if (loaf)
            {
                demo.Add(ActivityKind.Loaf);
            }
            demo.Add(ActivityKind.WalkRight);
            demo.Add(ActivityKind.WalkLeft);
            if (sleep)
            {
                demo.Add(ActivityKind.Sleep);
            }
            if (sleepLoaf)
            {
                demo.Add(ActivityKind.Loaf);
                demo.Add(ActivityKind.Sleep);
            }
            if (stretch)
            {
                demo.Add(ActivityKind.Stretch);
            }
            if (yawn)
            {
                demo.Add(ActivityKind.Yawn);
            }
            demo.Add(ActivityKind.Seated);
            demoActivities = demo.ToArray();

            ResetBlink();
        }

        private static bool IncludesGroup(HashSet<string> ids, string[] group)
        {
            int present = 0;
            for (int i = 0; i < group.Length; i++)
            {
                if (ids.Contains(group[i]))
                {
                    present++;
                }
            }
            if (present == 0)
            {
                return false;
            }
            if (present == group.Length)
            {
                return true;
            }
            string[] sorted = (string[])group.Clone();
            Array.Sort(sorted, StringComparer.Ordinal);
            throw new InvalidDataException(string.Format("Supply all clips in the group: {0}.", string.Join(", ", sorted)));
        }

        private static string PhaseToClipId(Phase p)
        {
            switch (p)
            {
                case Phase.Seated: return "seated-idle";
                case Phase.SeatedToLoaf: return "seated-to-loaf";
                case Phase.Loaf: return "loaf-idle";
                case Phase.LoafToSeated: return "loaf-to-seated";
                case Phase.LoafToSleep: return "loaf-to-sleep";
                case Phase.SleepingToLoaf: return "sleep-to-loaf";
                case Phase.StandLeft: return "stand-left";
                case Phase.StandRight: return "stand-right";
                case Phase.WalkLeft: return "walk-left";
                case Phase.WalkRight: return "walk-right";
                case Phase.SitLeft: return "sit-left";
                case Phase.SitRight: return "sit-right";
                case Phase.LieDown: return "lie-down";
                case Phase.Sleeping: return "sleeping-idle";
                case Phase.WakeUp: return "wake-up";
                case Phase.Stretch: return "stretch";
                case Phase.Yawn: return "yawn";
                default: return "seated-idle";
            }
        }

        public int FrameIndex
        {
            get
            {
                if (phase == Phase.Seated)
                {
                    for (int i = 0; i < blinkCycle.Count; i++)
                    {
                        if (elapsed < blinkCycle[i].End)
                        {
                            return blinkCycle[i].Index;
                        }
                    }
                }
                return Clip.FrameIndex(elapsed);
            }
        }

        public BitmapSource Image { get { return Clip.Frames[FrameIndex].Image; } }

        public double TimeToCycleEnd { get { return Math.Max(0.0, CycleDuration - elapsed); } }

        public double NextUpdate
        {
            get
            {
                double boundary;
                if (phase == Phase.Seated && blinkCycle.Count > 0)
                {
                    boundary = blinkCycle[blinkCycle.Count - 1].End - elapsed;
                    for (int i = 0; i < blinkCycle.Count; i++)
                    {
                        if (elapsed < blinkCycle[i].End)
                        {
                            boundary = blinkCycle[i].End - elapsed;
                            break;
                        }
                    }
                }
                else
                {
                    boundary = Clip.TimeToNextFrame(elapsed);
                }

                if (phase == Phase.WalkLeft || phase == Phase.WalkRight)
                {
                    return Math.Min(Math.Min(boundary, TimeToCycleEnd), 1.0 / 30.0);
                }
                return Math.Min(boundary, TimeToCycleEnd);
            }
        }

        public double WalkStride(Direction direction)
        {
            string clipName = direction == Direction.Left ? "walk-left" : "walk-right";
            return walkSpeed * pointsPerPixel * library.Clips[clipName].Duration;
        }

        public void SetStage(DoubleRange range, double scale, double? initialX)
        {
            horizontalRange = range;
            pointsPerPixel = scale;
            double baseX = initialX.HasValue ? initialX.Value : x;
            x = Math.Min(Math.Max(baseX, range.Min), range.Max);
            if (walkDestination.HasValue)
            {
                walkDestination = Math.Min(Math.Max(walkDestination.Value, range.Min), range.Max);
            }
        }

        public bool Supports(ActivityKind candidate)
        {
            switch (candidate)
            {
                case ActivityKind.Seated:
                case ActivityKind.WalkLeft:
                case ActivityKind.WalkRight:
                    return true;
                case ActivityKind.Sleep:
                    return capabilities.Sleep;
                case ActivityKind.Loaf:
                    return capabilities.Loaf;
                case ActivityKind.Stretch:
                    return capabilities.Stretch;
                case ActivityKind.Yawn:
                    return capabilities.Yawn;
                default:
                    return false;
            }
        }

        public void Select(ActivityKind nextActivity, double? destination, bool routeNow)
        {
            if (!Supports(nextActivity))
            {
                return;
            }
            demoIndex = null;
            activity = nextActivity;
            walkDestination = destination;
            if (routeNow)
            {
                RouteFromRest();
            }
        }

        public void ToggleDemo(bool routeNow)
        {
            if (IsDemo)
            {
                Select(ActivityKind.Seated, null, routeNow);
            }
            else
            {
                demoIndex = 0;
                walkDestination = null;
                activity = demoActivities[0];
                if (routeNow)
                {
                    RouteFromRest();
                }
            }
        }

        public void ApplyPendingActivity()
        {
            RouteFromRest();
        }

        public void Advance(double delta)
        {
            double remaining = delta;
            while (remaining > 1e-12)
            {
                RouteFromRest();
                double end = CycleDuration;
                double toEnd = Math.Max(0.0, end - elapsed);
                double step = Math.Min(remaining, toEnd);

                if (phase == Phase.WalkLeft || phase == Phase.WalkRight)
                {
                    Direction dir = phase == Phase.WalkLeft ? Direction.Left : Direction.Right;
                    double sign = dir == Direction.Left ? -1.0 : 1.0;
                    double edge = dir == Direction.Left ? horizontalRange.Min : horizontalRange.Max;
                    double limit = walkDestination.HasValue ? walkDestination.Value : edge;
                    double distance = Math.Max(0.0, (limit - x) * sign);
                    double travel = walkSpeed * pointsPerPixel * step;
                    double moved = Math.Min(distance, travel);
                    x = Math.Min(Math.Max(x + sign * moved, horizontalRange.Min), horizontalRange.Max);
                    ActivityKind expectedWalk = dir == Direction.Left ? ActivityKind.WalkLeft : ActivityKind.WalkRight;
                    if (distance <= travel + 0.000001 && activity == expectedWalk)
                    {
                        FinishWalkRequest();
                    }
                }

                remaining -= step;
                if (step >= toEnd - 1e-12)
                {
                    FinishCycle();
                }
                else
                {
                    elapsed += step;
                }
            }
        }

        private double CycleDuration
        {
            get
            {
                if (phase == Phase.Seated)
                {
                    if (IsDemo && activity == ActivityKind.Seated)
                    {
                        return 2.0;
                    }
                    if (blinkCycle.Count > 0)
                    {
                        return blinkCycle[blinkCycle.Count - 1].End;
                    }
                    return Clip.Duration;
                }
                return Clip.Duration;
            }
        }

        private void RouteFromRest()
        {
            if (phase == Phase.Loaf && elapsed > 0.0)
            {
                return;
            }
            if (phase == Phase.Seated && blinkCycle.Count > 0 && elapsed >= blinkCycle[0].End)
            {
                return;
            }
            if ((phase == Phase.WalkLeft || phase == Phase.WalkRight) && elapsed == 0.0)
            {
                Direction dir = phase == Phase.WalkLeft ? Direction.Left : Direction.Right;
                ActivityKind expected = dir == Direction.Left ? ActivityKind.WalkLeft : ActivityKind.WalkRight;
                if (activity != expected)
                {
                    FinishWalking(dir);
                }
            }

            if (phase == Phase.Seated)
            {
                switch (activity)
                {
                    case ActivityKind.WalkLeft:
                        Enter(capabilities.WalkTransitions ? Phase.StandLeft : Phase.WalkLeft);
                        break;
                    case ActivityKind.WalkRight:
                        Enter(capabilities.WalkTransitions ? Phase.StandRight : Phase.WalkRight);
                        break;
                    case ActivityKind.Sleep:
                        Enter(Phase.LieDown);
                        break;
                    case ActivityKind.Loaf:
                        Enter(Phase.SeatedToLoaf);
                        break;
                    case ActivityKind.Stretch:
                        Enter(Phase.Stretch);
                        break;
                    case ActivityKind.Yawn:
                        Enter(Phase.Yawn);
                        break;
                }
            }
            else if (phase == Phase.Loaf)
            {
                if (activity == ActivityKind.Sleep && capabilities.SleepLoaf)
                {
                    Enter(Phase.LoafToSleep);
                }
                else if (activity != ActivityKind.Loaf)
                {
                    Enter(Phase.LoafToSeated);
                }
            }
            else if (phase == Phase.Sleeping)
            {
                if (activity == ActivityKind.Loaf && capabilities.SleepLoaf)
                {
                    Enter(Phase.SleepingToLoaf);
                }
                else if (activity != ActivityKind.Sleep)
                {
                    Enter(Phase.WakeUp);
                }
            }
        }

        private void FinishCycle()
        {
            switch (phase)
            {
                case Phase.Seated:
                    if (IsDemo && activity == ActivityKind.Seated)
                    {
                        NextDemoActivity();
                    }
                    else
                    {
                        ResetBlink();
                    }
                    break;
                case Phase.StandLeft:
                    Enter(activity == ActivityKind.WalkLeft ? Phase.WalkLeft : Phase.SitLeft);
                    break;
                case Phase.StandRight:
                    Enter(activity == ActivityKind.WalkRight ? Phase.WalkRight : Phase.SitRight);
                    break;
                case Phase.WalkLeft:
                    walkCycles += 1;
                    if (IsDemo && walkCycles >= 5 && activity == ActivityKind.WalkLeft)
                    {
                        FinishWalkRequest();
                    }
                    if (activity != ActivityKind.WalkLeft)
                    {
                        FinishWalking(Direction.Left);
                    }
                    break;
                case Phase.WalkRight:
                    walkCycles += 1;
                    if (IsDemo && walkCycles >= 5 && activity == ActivityKind.WalkRight)
                    {
                        FinishWalkRequest();
                    }
                    if (activity != ActivityKind.WalkRight)
                    {
                        FinishWalking(Direction.Right);
                    }
                    break;
                case Phase.SitLeft:
                case Phase.SitRight:
                case Phase.WakeUp:
                case Phase.LoafToSeated:
                    Enter(Phase.Seated);
                    break;
                case Phase.LieDown:
                case Phase.LoafToSleep:
                    Enter(Phase.Sleeping);
                    break;
                case Phase.SeatedToLoaf:
                case Phase.SleepingToLoaf:
                    Enter(Phase.Loaf);
                    break;
                case Phase.Loaf:
                    if (IsDemo && activity == ActivityKind.Loaf)
                    {
                        NextDemoActivity();
                    }
                    break;
                case Phase.Sleeping:
                    if (IsDemo && activity == ActivityKind.Sleep)
                    {
                        NextDemoActivity();
                    }
                    break;
                case Phase.Stretch:
                    FinishExpression(ActivityKind.Stretch);
                    break;
                case Phase.Yawn:
                    FinishExpression(ActivityKind.Yawn);
                    break;
            }
            elapsed = 0.0;
            RouteFromRest();
        }

        private void Enter(Phase nextPhase)
        {
            phase = nextPhase;
            elapsed = 0.0;
            walkCycles = 0;
            if (phase == Phase.Seated)
            {
                ResetBlink();
            }
        }

        private void FinishWalking(Direction direction)
        {
            if (capabilities.WalkTransitions)
            {
                Enter(direction == Direction.Left ? Phase.SitLeft : Phase.SitRight);
            }
            else
            {
                Enter(Phase.Seated);
            }
        }

        private void FinishWalkRequest()
        {
            if (IsDemo)
            {
                NextDemoActivity();
            }
            else
            {
                activity = ActivityKind.Seated;
            }
        }

        private void FinishExpression(ActivityKind expression)
        {
            if (activity == expression)
            {
                if (IsDemo)
                {
                    NextDemoActivity();
                }
                else
                {
                    activity = ActivityKind.Seated;
                }
            }
            Enter(Phase.Seated);
        }

        private void NextDemoActivity()
        {
            if (!demoIndex.HasValue)
            {
                return;
            }
            int next = (demoIndex.Value + 1) % demoActivities.Length;
            demoIndex = next;
            activity = demoActivities[next];
        }

        private void ResetBlink()
        {
            blinkCycle.Clear();
            SeatedIdleConfig idle = library.SeatedIdle;
            if (idle == null)
            {
                return;
            }
            double end = random.NextDouble(idle.MinInterval, idle.MaxInterval);
            blinkCycle.Add(new BlinkEntry(idle.Neutral, end));

            if (idle.Fidgets != null && idle.Fidgets.Length > 0)
            {
                int totalWeight = 0;
                for (int i = 0; i < idle.Fidgets.Length; i++)
                {
                    if (idle.Fidgets.Length > 1 && i == lastFidgetIndex)
                    {
                        continue;
                    }
                    totalWeight += idle.Fidgets[i].Weight;
                }
                int chosen = 0;
                if (totalWeight > 0)
                {
                    double roll = random.NextDouble() * totalWeight;
                    for (int i = 0; i < idle.Fidgets.Length; i++)
                    {
                        if (idle.Fidgets.Length > 1 && i == lastFidgetIndex)
                        {
                            continue;
                        }
                        if (roll < idle.Fidgets[i].Weight)
                        {
                            chosen = i;
                            break;
                        }
                        roll -= idle.Fidgets[i].Weight;
                    }
                }
                lastFidgetIndex = chosen;
                int[] frames = idle.Fidgets[chosen].Frames;
                for (int i = 0; i < frames.Length; i++)
                {
                    int idx = frames[i];
                    end += Clip.Frames[idx].Duration;
                    blinkCycle.Add(new BlinkEntry(idx, end));
                }
                return;
            }

            for (int i = 0; i < idle.Blink.Length; i++)
            {
                int idx = idle.Blink[i];
                end += Clip.Frames[idx].Duration;
                blinkCycle.Add(new BlinkEntry(idx, end));
            }
        }
    }
}

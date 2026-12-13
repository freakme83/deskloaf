using System;

namespace DeskLoafWin
{
    public sealed class PetSession
    {
        private const double ManualIdleHold = 90.0;
        private const double WakeSettle = 2.0;

        private readonly PetPlayer player;
        private readonly BehaviorScheduler scheduler;
        private double? wait;
        private bool stretchAfterWake;
        private double activeTime;
        private ActivityKind? manualActivity;
        private bool autonomous;
        private ActivityLevel level;
        private bool paused;
        private bool hidden;

        public PetPlayer Player { get { return player; } }
        public double ActiveTime { get { return activeTime; } }
        public ActivityKind? ManualActivity { get { return manualActivity; } }
        public bool Autonomous { get { return autonomous; } }
        public ActivityLevel Level { get { return level; } }
        public bool IsSuspended { get { return paused || hidden; } }

        public bool Paused
        {
            get { return paused; }
            set
            {
                if (paused != value)
                {
                    paused = value;
                    ResumeIfVisible();
                }
            }
        }

        public bool Hidden
        {
            get { return hidden; }
            set
            {
                if (hidden != value)
                {
                    hidden = value;
                    ResumeIfVisible();
                }
            }
        }

        public PetSession(PetPlayer player, BehaviorScheduler scheduler, bool autonomous, ActivityLevel level)
        {
            this.player = player;
            this.scheduler = scheduler;
            this.autonomous = autonomous;
            this.level = level;
            Reconcile();
        }

        public double? NextUpdate
        {
            get
            {
                if (IsSuspended)
                {
                    return null;
                }
                double w = wait.HasValue ? wait.Value : double.PositiveInfinity;
                return Math.Min(player.NextUpdate, w);
            }
        }

        public void Select(ActivityKind activity)
        {
            if (!player.Supports(activity))
            {
                return;
            }
            ClearWait();
            manualActivity = activity;
            if (activity == ActivityKind.Yawn)
            {
                scheduler.RecordYawn(activeTime);
            }
            player.Select(activity, null, !IsSuspended);
            Reconcile();
        }

        public void ToggleDemo()
        {
            ClearWait();
            manualActivity = null;
            player.ToggleDemo(!IsSuspended);
            Reconcile();
        }

        public void SetAutonomous(bool enabled)
        {
            autonomous = enabled;
            ClearWait();
            manualActivity = null;
            player.Select(ActivityKind.Seated, null, !IsSuspended);
            Reconcile();
        }

        public void SetLevel(ActivityLevel nextLevel)
        {
            level = nextLevel;
            if (autonomous && !player.IsDemo && !manualActivity.HasValue && player.IsSeated && !stretchAfterWake)
            {
                wait = scheduler.SeatedDelay(nextLevel);
            }
        }

        public void Advance(double delta)
        {
            if (IsSuspended)
            {
                return;
            }
            double remaining = delta;
            while (remaining > 1e-12)
            {
                double w = wait.HasValue ? wait.Value : double.PositiveInfinity;
                double step = Math.Min(remaining, Math.Min(player.TimeToCycleEnd, w));
                if (step <= 1e-12)
                {
                    Reconcile();
                    w = wait.HasValue ? wait.Value : double.PositiveInfinity;
                    step = Math.Min(remaining, Math.Min(player.TimeToCycleEnd, w));
                    if (step <= 1e-12)
                    {
                        break;
                    }
                }
                player.Advance(step);
                activeTime += step;
                remaining -= step;
                if (wait.HasValue)
                {
                    double nextWait = wait.Value - step;
                    wait = nextWait <= 1e-9 ? 0.0 : nextWait;
                }
                Reconcile();
            }
        }

        private void ClearWait()
        {
            wait = null;
            stretchAfterWake = false;
        }

        private void ResumeIfVisible()
        {
            if (IsSuspended)
            {
                return;
            }
            player.ApplyPendingActivity();
            Reconcile();
        }

        private void Reconcile()
        {
            if (IsSuspended || !autonomous || player.IsDemo)
            {
                return;
            }

            if (manualActivity.HasValue)
            {
                ActivityKind manual = manualActivity.Value;
                if ((manual == ActivityKind.Seated && player.IsSeated) ||
                    (manual == ActivityKind.Sleep && player.IsSleeping) ||
                    (manual == ActivityKind.Loaf && player.IsLoafing))
                {
                    if (!wait.HasValue)
                    {
                        wait = ManualIdleHold;
                    }
                    if (wait.Value > 1e-9)
                    {
                        return;
                    }
                    player.Select(ActivityKind.Seated, null, true);
                }
                else if (manual == ActivityKind.WalkLeft || manual == ActivityKind.WalkRight ||
                         manual == ActivityKind.Yawn || manual == ActivityKind.Stretch)
                {
                    if (!player.IsSeated)
                    {
                        return;
                    }
                }
                else
                {
                    return;
                }

                manualActivity = null;
                wait = null;
            }

            if (player.IsSleeping)
            {
                if (!wait.HasValue)
                {
                    double cycle = player.TimeToCycleEnd;
                    if (cycle <= 0.0)
                    {
                        cycle = 1.0;
                    }
                    double limit = Math.Max(1.0, Math.Floor(scheduler.Profile.SleepSeconds.Max / cycle));
                    double cycles = Math.Max(1.0, Math.Min(limit, Math.Ceiling(scheduler.SleepDelay(level) / cycle)));
                    wait = cycles * cycle;
                }
                if (wait.Value <= 1e-9)
                {
                    wait = null;
                    ScheduledAction nextFromSleep = scheduler.Choose(
                        activeTime,
                        "sleep",
                        player.X,
                        player.HorizontalRange,
                        player.WalkStride(Direction.Right),
                        player.WalkStride(Direction.Left));
                    scheduler.RecordRest("sleep");
                    if (nextFromSleep != null && nextFromSleep.Kind == ScheduledKind.Loaf)
                    {
                        player.Select(ActivityKind.Loaf, null, true);
                    }
                    else
                    {
                        stretchAfterWake = scheduler.ShouldStretchAfterWake();
                        player.Select(ActivityKind.Seated, null, true);
                    }
                }
                return;
            }

            if (player.IsLoafing)
            {
                if (!wait.HasValue)
                {
                    wait = scheduler.LoafDelay(level);
                }
                if (wait.Value > 1e-9)
                {
                    return;
                }
                wait = null;
                scheduler.RecordRest("loaf");
                ScheduledAction nextFromLoaf = scheduler.Choose(
                    activeTime,
                    "loaf",
                    player.X,
                    player.HorizontalRange,
                    player.WalkStride(Direction.Right),
                    player.WalkStride(Direction.Left));
                if (nextFromLoaf != null && nextFromLoaf.Kind == ScheduledKind.Sleep)
                {
                    player.Select(ActivityKind.Sleep, null, true);
                }
                else
                {
                    player.Select(ActivityKind.Seated, null, true);
                }
                return;
            }

            if (!player.IsSeated)
            {
                return;
            }
            if (!wait.HasValue)
            {
                wait = stretchAfterWake ? WakeSettle : scheduler.SeatedDelay(level);
            }
            if (wait.Value > 1e-9)
            {
                return;
            }

            wait = null;
            if (stretchAfterWake)
            {
                stretchAfterWake = false;
                player.Select(ActivityKind.Stretch, null, true);
                return;
            }

            ScheduledAction action = scheduler.Choose(
                activeTime,
                "seated",
                player.X,
                player.HorizontalRange,
                player.WalkStride(Direction.Right),
                player.WalkStride(Direction.Left));

            if (action == null)
            {
                wait = scheduler.SeatedDelay(level);
                return;
            }

            switch (action.Kind)
            {
                case ScheduledKind.Walk:
                    ActivityKind walkActivity = action.WalkDirection == Direction.Left ? ActivityKind.WalkLeft : ActivityKind.WalkRight;
                    player.Select(walkActivity, action.Destination, true);
                    break;
                case ScheduledKind.Sleep:
                    scheduler.RecordRest("seated");
                    player.Select(ActivityKind.Sleep, null, true);
                    break;
                case ScheduledKind.Loaf:
                    scheduler.RecordRest("seated");
                    player.Select(ActivityKind.Loaf, null, true);
                    break;
                case ScheduledKind.Seated:
                    player.Select(ActivityKind.Seated, null, true);
                    break;
                case ScheduledKind.Yawn:
                    player.Select(ActivityKind.Yawn, null, true);
                    break;
            }
        }
    }

    public static class PlaybackClock
    {
        public static double Elapsed(double previous, double now, double scheduledDelay)
        {
            double elapsed = now - previous;
            if (elapsed >= 0.0 && elapsed <= scheduledDelay + 0.5)
            {
                return elapsed;
            }
            return 0.0;
        }
    }
}

using System;
using System.Windows;

namespace Meowse
{
    internal struct ForelegPose
    {
        internal const double UpperLength = 50;
        internal const double LowerLength = 54;
        private const double PadLength = 5.5;
        internal const double ReachLimit = UpperLength + LowerLength + PadLength - .01;
        internal Point Shoulder, Elbow, Wrist, Paw;

        internal static ForelegPose Solve(Point shoulder, Point contact, int side, double elbowProjection = .21)
        {
            Vector direction = contact - shoulder;
            double length = direction.Length;
            direction = length > .001 ? direction / length : new Vector(0, 1);
            double minReach = Math.Abs(UpperLength - LowerLength) + PadLength + .1;
            double reach = Math.Max(minReach, Math.Min(ReachLimit, length));
            double wristReach = reach - PadLength;
            double along = (UpperLength * UpperLength - LowerLength * LowerLength + wristReach * wristReach) / (2 * wristReach);
            double bend = Math.Sqrt(Math.Max(0, UpperLength * UpperLength - along * along));
            // Most of the elbow bend points toward the floor, with a smaller inward arc on screen.
            Vector inward = new Vector(direction.Y, -direction.X) * (-side * elbowProjection);
            return new ForelegPose {
                Shoulder = shoulder, Elbow = shoulder + direction * along + inward * bend,
                Wrist = shoulder + direction * wristReach, Paw = shoulder + direction * reach
            };
        }
    }

    internal sealed class PawMotion
    {
        private static readonly Point LeftRest = ControlsArt.BoardLocal(KittenArt.PawRest(KittenArt.SeatMatrix, 1));
        private static readonly Point RightRest = ControlsArt.BoardLocal(KittenArt.PawRest(KittenArt.SeatMatrix, -1));
        private KeyCap key;
        private Point origin;
        private long start, release;

        internal void Reset() { key = null; start = release = 0; }

        internal KeyCap Target(long now) { return now < release ? key : null; }

        internal void Aim(KeyCap target, Hand hand, long now)
        {
            origin = Position(hand == Hand.Left ? LeftRest : RightRest, hand, now);
            key = target;
            start = now;
            release = long.MaxValue;
        }

        internal void Release(long now) { release = Math.Max(now, start + 103); }

        internal void Prune(long now)
        {
            if (key != null && now >= release && now - release >= 140) Reset();
        }

        internal Point Position(Point rest, Hand hand, long now)
        {
            if (key == null) return rest;
            Point target = Contact(key, hand);
            long age = now - start;
            if (age < 92)
            {
                Point from = ControlsArt.BoardPoint(origin), to = ControlsArt.BoardPoint(target);
                double lift = 4.2 + Math.Min(6.5, (to - from).Length * .073);
                return ControlsArt.BoardLocal(StepForward(from, to, MotionPose.Smooth(age / 92.0), lift));
            }
            if (now < release) return target;
            Point returned = StepForward(ControlsArt.BoardPoint(target), ControlsArt.BoardPoint(rest),
                MotionPose.Smooth((now - release) / 140.0), 5.2);
            return ControlsArt.BoardLocal(returned);
        }

        internal double Reach(long now)
        {
            if (key == null) return 0;
            if (now < release) return MotionPose.Smooth((now - start) / 92.0);
            return 1 - MotionPose.Smooth((now - release) / 140.0);
        }

        internal static Point Contact(KeyCap target, Hand hand)
        {
            Point point = target.Center;
            if (target.Hand == Hand.Space) point.X += (hand == Hand.Left ? -0.26 : 0.26) * target.Bounds.Width;
            return point;
        }

        internal static Point Mix(Point a, Point b, double t) { return a + (b - a) * t; }

        internal static Point StepForward(Point from, Point to, double t, double lift)
        {
            Vector direction = to - from;
            Point first = from + direction * .13 - new Vector(0, lift * 1.47);
            Point second = to - direction * .18 - new Vector(0, lift * .72);
            Point a = Mix(from, first, t), b = Mix(first, second, t), c = Mix(second, to, t);
            return Mix(Mix(a, b, t), Mix(b, c, t), t);
        }
    }

    internal struct MotionSpring
    {
        private double velocity;
        internal double Value { get; private set; }

        internal MotionSpring(double value) : this()
        {
            Value = value;
            velocity = 0;
        }

        internal double MoveTo(double target, double seconds, double settleTime)
        {
            // Exact integration of a critically damped spring. Retargeting keeps its velocity.
            if (seconds <= 0) return Value;
            double omega = 4.5 / settleTime;
            double decay = Math.Exp(-omega * seconds);
            double error = Value - target;
            double slope = velocity + omega * error;
            Value = target + (error + slope * seconds) * decay;
            velocity = (velocity - omega * slope * seconds) * decay;
            return Value;
        }
    }

    internal sealed class PawTrail
    {
        private const int Capacity = 24;
        private readonly Point[] positions = new Point[Capacity];
        private readonly long[] times = new long[Capacity];
        private int next, count;

        internal static int Level(double energy)
        {
            if (energy < .68) return 0;
            if (energy < 1.48) return 1;
            return energy < 2.63 ? 2 : 3;
        }

        internal void Record(Point point, long now)
        {
            positions[next] = point;
            times[next] = now;
            next = (next + 1) % Capacity;
            count = Math.Min(count + 1, Capacity);
        }

        internal bool TrySample(long now, int age, Point current, out Point position)
        {
            for (int i = 1; i <= count; i++)
            {
                int index = (next + Capacity - i) % Capacity;
                long elapsed = now - times[index];
                if (elapsed < age) continue;
                if (elapsed > age + 25) break;
                position = positions[index];
                double distance = (position - current).Length;
                if (distance >= 3.0 && distance <= 61) return true;
            }
            position = current;
            return false;
        }
    }

    internal struct PointSpring
    {
        private MotionSpring x, y;

        internal PointSpring(Point point)
        {
            x = new MotionSpring(point.X);
            y = new MotionSpring(point.Y);
        }

        internal Point MoveTo(Point target, double seconds, double settleTime)
        {
            return new Point(x.MoveTo(target.X, seconds, settleTime), y.MoveTo(target.Y, seconds, settleTime));
        }
    }

    internal struct MotionPose
    {
        internal double HeadAngle, HeadX, HeadY, HeadPitch, BodyYaw, LookX, LookY, EyeOpen;
        internal double Breath, Tail, Stretch, Sleep, Energy, Accent, Alert;
        internal double Suspicion, Swat, Impact, Squash, Pet, Rub, Bubble;

        internal static MotionPose Sample(long time, long idle, long woke, double lookX, double lookY,
            long petAt, bool dragging, double speed, double accent, double petDirection = 1)
        {
            double glance = Sweep(idle, 2400, 570, 700, 790);
            double sneaking = Sweep(idle, 4050, 560, 690, 520);
            double swat = Sweep(idle, 5750, 260, 150, 480);
            double impact = Sweep(idle, 5990, 55, 125, 200);
            double caught = Sweep(idle, 6290, 170, 450, 560);
            double tailJoke = Sweep(idle, 9400, 540, 410, 730);
            double stretch = Sweep(idle, 11350, 610, 380, 1020);
            double drowsyBlink = Sweep(idle, 14500, 800, 540, 980);
            double sleep = Smooth((idle - Activity.SleepStartsAt) / 960.0);
            long sincePet = time - petAt;
            double pet = dragging ? 0 : Sweep(sincePet, 0, 170, 730, 510);
            double rub = pet * petDirection * (.70 + .30 * Math.Sin(sincePet / 115.0));
            double contentedBlink = pet * Sweep(sincePet, 440, 220, 90, 260);

            double awake = 1 - sleep;
            double wake = Sweep(time - woke, 0, 130, 115, 600);
            double blink = Sweep((time + 1800) % 5870, 4590, 85, 45, 155);
            double slowBlink = Sweep(idle, 7550, 170, 95, 260);
            double breath = Math.Sin(time / (sleep > .8 ? 630.0 : 510.0));
            double lively = Smooth((speed - 1.3) / 2.9) * awake;
            double bob = Math.Sin(time / 124.0) * lively;
            double suspicion = Math.Max(Math.Max(sneaking * .89, caught * .73), tailJoke * .72);
            double alert = Math.Max(lively * .80, Math.Max(accent, caught * .84));
            double open = (.99 + wake * .26 + accent * .18 + tailJoke * .09) * awake;
            double tail = Math.Sin(time / 530.0) * (.26 + glance * .42)
                + Math.Sin(time / 139.0) * (tailJoke * .66 + lively * .25 + pet * .43);

            return new MotionPose {
                Sleep = sleep, Stretch = stretch, Energy = lively, Accent = accent, Alert = alert,
                Suspicion = suspicion, Swat = swat, Impact = impact, Pet = pet, Rub = rub,
                Bubble = Smooth((idle - Activity.BubbleStartsAt) / 400.0),
                Squash = .032 * pet + .045 * sneaking + .043 * impact,
                Breath = breath * (.8 + sleep),
                HeadAngle = lookX * 5 + glance * 13 + sneaking * 11 - caught * 12 + tailJoke * 13
                    - stretch * 8 - sleep * 7 + rub * 17 + bob * 1.3 + (dragging ? 9 : 0),
                HeadX = lookX * 5 + glance * 9 - sneaking * 7 + swat * 3 + tailJoke * 9 - stretch * 4 + rub * 11,
                HeadY = breath * 1.35 - stretch * 6 - wake * 9 + sleep * 16 + drowsyBlink * 3
                    - accent * 3 - bob * 1.25 + pet * 3 + contentedBlink * 3 + sneaking * 7 + impact * 4,
                LookX = Math.Max(-1, Math.Min(1, lookX + glance * .74 - sneaking * .82 + caught * .86
                    + tailJoke * .83 + rub * .40)) * awake,
                LookY = Math.Max(-1, Math.Min(1, lookY - sneaking * .40 + swat * .64 + caught * .25)) * awake,
                EyeOpen = Math.Max(0, open * (1 - Math.Max(blink * (1 - .8 * pet), slowBlink))
                    * (1 - drowsyBlink * .98) * (1 - contentedBlink * .73)),
                Tail = tail * awake - sleep * .57
            };
        }

        internal static double Smooth(double value)
        {
            double x = Math.Max(0, Math.Min(1, value));
            return x * x * (3 - 2 * x);
        }

        internal static double Sweep(long time, int startsAt, int attack, int hold, int release)
        {
            long age = time - startsAt;
            if (age < attack) return Smooth(age / (double)attack);
            if (age < attack + hold) return 1;
            return 1 - Smooth((age - attack - hold) / (double)release);
        }
    }
}

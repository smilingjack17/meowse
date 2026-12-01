using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Meowse
{
    internal sealed class CatView : FrameworkElement
    {
        internal const double SceneWidth = 392;
        internal const double SceneHeight = 310;
        private static readonly KeyCap Spacebar = KeyboardDeck.Get(0x39);
        private static readonly Matrix NeutralBody = KittenArt.SeatMatrix;
        private static readonly Point NeutralLeft = KittenArt.PawRest(NeutralBody, -1);
        private static readonly Point NeutralRight = KittenArt.PawRest(NeutralBody, 1);

        private Activity input;
        private MotionPose pose;
        private long time, previousFrame = -1;
        private bool tracking;
        private double mouseGrip, leftPressure, rightPressure, leftTrace, rightTrace;
        private Matrix bodyMatrix = NeutralBody, headMatrix = NeutralBody;
        private Point leftPoint = NeutralLeft, rightPoint = NeutralRight;
        private readonly PawTrail leftTrail = new PawTrail();
        private readonly PawTrail rightTrail = new PawTrail();
        private readonly TorsoSkin torso = new TorsoSkin();
        private Vector pointer;
        private PointSpring bodyMotion, pointerMotion, headMotion, gazeMotion;
        private PointSpring leftMotion = new PointSpring(NeutralLeft);
        private PointSpring rightMotion = new PointSpring(NeutralRight);
        private MotionSpring bodyLean, gripMotion, tailMotion, squashMotion;
        private MotionSpring suspicionMotion, alertMotion, sleepMotion, petMotion;
        private MotionSpring headTilt, headPitch, bodyYaw = new MotionSpring(.20);
        private MotionSpring eyelids = new MotionSpring(.99);

        internal BitmapSource Photo { get; set; }

        internal void SetFrame(Activity activity, long now, double gazeX, double gazeY, long petAt, bool dragging, bool enabled, double petDirection = 1)
        {
            input = activity;
            time = now;
            tracking = enabled;
            activity.Advance(now);
            double elapsed = previousFrame < 0 ? 1.0 / 60 : Math.Max(0, Math.Min(.10, (now - previousFrame) / 1000.0));
            previousFrame = now;
            Vector aim = enabled ? activity.Pointer(now) : default(Vector);
            Point smoothedPointer = pointerMotion.MoveTo(new Point(aim.X, aim.Y), elapsed, .125);
            pointer = new Vector(smoothedPointer.X, smoothedPointer.Y);

            // The keyboard faces the cat, so its physical left is on the viewer's right.
            Hand physicalLeft = ControlsArt.ViewerHand(Hand.Left);
            Hand physicalRight = ControlsArt.ViewerHand(Hand.Right);
            KeyCap left = enabled ? activity.Target(physicalLeft) : null;
            KeyCap right = enabled ? activity.Target(physicalRight) : null;
            KeyCap typing = enabled ? activity.TypingTarget : null;
            double grip = enabled ? activity.MouseWeight(now) * (1 - pose.Pet * .92) : 0;
            mouseGrip = Math.Max(0, Math.Min(1, gripMotion.MoveTo(grip, elapsed, grip > mouseGrip ? .14 : .18)));
            double typingMix = MotionPose.Smooth(mouseGrip / .82);
            Point mouse = ControlsArt.MouseContact(pointer);

            Point l = left == null ? NeutralLeft : ControlsArt.BoardPoint(PawMotion.Contact(left, physicalLeft));
            Point r = right == null ? NeutralRight : ControlsArt.BoardPoint(PawMotion.Contact(right, physicalRight));
            Point typingAim = typing == null ? NeutralRight : ControlsArt.BoardPoint(PawMotion.Contact(typing, Activity.TypingHand));
            bool lookingAtKey = left != null || right != null;
            double pitch = 0;
            double keyTurn = 0;
            if (lookingAtKey)
            {
                Point keyAim = left == null ? r : right == null ? l : PawMotion.Mix(l, r, .5);
                if (typing != null) keyAim = PawMotion.Mix(keyAim, typingAim, typingMix);
                double row = MotionPose.Smooth((keyAim.Y - 215) / 60);
                pitch = .67 + .33 * row;
                keyTurn = (keyAim.X - 181) / 94.0;
                gazeX = keyTurn * .85;
                gazeY = .72 + .28 * row;
            }
            // Without a key target, gazeX and gazeY already describe the real desktop cursor.
            double mouseAttention = lookingAtKey ? mouseGrip * .12 : 0;
            gazeX += ((mouse.X - 182) / 176.0 - gazeX) * mouseAttention;
            gazeY += ((mouse.Y - 155) / 155.0 - gazeY) * mouseAttention;
            MotionPose target = MotionPose.Sample(now, enabled ? activity.IdleFor(now) : 0,
                enabled ? activity.WokeAt : -10000, gazeX, gazeY, petAt, dragging,
                enabled ? activity.Energy(now) : 0, enabled ? activity.Accent(now) : 0, petDirection);
            target.HeadPitch = pitch * (1 - target.Pet);
            target.HeadX += 3.6 * keyTurn * (1 - target.Pet);
            target.BodyYaw = .20 + mouseGrip * .68 - keyTurn * .10;
            pose = FollowPose(target, elapsed);

            Point prankKey = ControlsArt.BoardPoint(PawMotion.Contact(Spacebar, physicalLeft));
            l = PawMotion.Mix(l, prankKey, pose.Swat);
            l = PawMotion.Mix(l, mouse, mouseGrip);
            r = PawMotion.Mix(r, typingAim, typingMix);
            double leftShift = l.X - NeutralLeft.X, rightShift = r.X - NeutralRight.X;
            double split = typing == null ? 0 : typingMix;
            double reachAcross = split * MotionPose.Smooth((r.X - l.X - 78) / 106);
            double keyboardX = leftShift * .24 + rightShift * .31;
            double supportX = Math.Max(-6, Math.Min(5, rightShift * .085)) * split;
            double mouseDrift = mouse.X - ControlsArt.MouseContact(default(Vector)).X;
            double mouseX = -35 + Math.Max(-5, Math.Min(5, mouseDrift * .38)) + supportX;
            double chestCommit = Math.Max(mouseGrip, (grip + mouseGrip) * .5);
            double wantX = keyboardX + (mouseX - keyboardX) * chestCommit + pose.Rub * 4.5;
            double wantY = Math.Max(0, Math.Max(l.Y, r.Y) - 213) * .30
                + chestCommit * 10 + reachAcross * 7 + pose.Sleep * 5 - pose.Stretch * 5;
            double wantLean = Math.Max(-5, Math.Min(5, wantX * .075)) + pose.Rub * 5;
            Point body = bodyMotion.MoveTo(new Point(wantX, wantY * .81), elapsed, .16);
            double lean = bodyLean.MoveTo(wantLean, elapsed, .24);
            bodyMatrix = KittenArt.ChestMatrix(body.X, body.Y, pose);
            headMatrix = KittenArt.HeadMatrix(bodyMatrix, pose, lean);

            Point restLeft = NeutralLeft + new Vector(-pose.Stretch * 9, pose.Stretch * 8);
            Point restRight = NeutralRight + new Vector(pose.Stretch * 10, pose.Stretch * 9);
            leftPoint = enabled
                ? ControlsArt.BoardPoint(activity.PawPoint(physicalLeft, ControlsArt.BoardLocal(restLeft), now))
                : restLeft;
            rightPoint = enabled
                ? ControlsArt.BoardPoint(activity.PawPoint(physicalRight, ControlsArt.BoardLocal(restRight), now))
                : restRight;
            if (typingMix > 0)
            {
                Point typingPoint = ControlsArt.BoardPoint(activity.TypingPoint(ControlsArt.BoardLocal(restRight), now));
                rightPoint = PawMotion.Mix(rightPoint, typingPoint, typingMix);
            }
            double keyPressure = left == null ? 0 : activity.Depth(left, now);
            double ordinaryPressure = right == null ? 0 : activity.Depth(right, now);
            double typingPressure = typing == null ? 0 : activity.Depth(typing, now);
            rightPressure = ordinaryPressure + (typingPressure - ordinaryPressure) * typingMix;
            if (pose.Swat > .001)
            {
                leftPoint = PawMotion.Mix(leftPoint, prankKey, pose.Swat);
                leftPoint.Y -= Math.Sin(pose.Swat * Math.PI) * 13 * (1 - pose.Impact * .6);
                keyPressure = Math.Max(keyPressure, pose.Impact);
            }
            leftPressure = Math.Max(keyPressure * (1 - mouseGrip), mouseGrip * Math.Max(activity.MouseButton(0, now), activity.MouseButton(1, now)));
            leftPoint += ControlsArt.KeyTravel * keyPressure;
            rightPoint += ControlsArt.KeyTravel * rightPressure;
            leftPoint = PawMotion.StepForward(leftPoint, mouse, mouseGrip, 8.3);
            leftPoint = leftMotion.MoveTo(leftPoint, elapsed, .072);
            rightPoint = rightMotion.MoveTo(rightPoint, elapsed, .072);
            leftTrail.Record(leftPoint, now);
            rightTrail.Record(rightPoint, now);
            leftTrace = enabled ? activity.Reach(physicalLeft, now) * (1 - mouseGrip) : 0;
            double keyboardReach = activity.Reach(physicalRight, now);
            rightTrace = enabled ? keyboardReach + (activity.TypingReach(now) - keyboardReach) * typingMix : 0;
            InvalidateVisual();
        }

        private MotionPose FollowPose(MotionPose target, double elapsed)
        {
            Point head = headMotion.MoveTo(new Point(target.HeadX, target.HeadY), elapsed, .17);
            target.HeadX = head.X;
            target.HeadY = head.Y;
            target.HeadAngle = headTilt.MoveTo(target.HeadAngle, elapsed, .19);
            target.HeadPitch = headPitch.MoveTo(target.HeadPitch, elapsed, .23);
            target.BodyYaw = bodyYaw.MoveTo(target.BodyYaw, elapsed, .27);
            Point gaze = gazeMotion.MoveTo(new Point(target.LookX, target.LookY), elapsed, .12);
            target.LookX = gaze.X;
            target.LookY = gaze.Y;
            target.EyeOpen = Math.Max(0, eyelids.MoveTo(target.EyeOpen, elapsed, .061));
            target.Tail = tailMotion.MoveTo(target.Tail, elapsed, .22);
            target.Squash = squashMotion.MoveTo(target.Squash, elapsed, .085);
            target.Suspicion = suspicionMotion.MoveTo(target.Suspicion, elapsed, .15);
            target.Alert = alertMotion.MoveTo(target.Alert, elapsed, .11);
            target.Sleep = sleepMotion.MoveTo(target.Sleep, elapsed, .19);
            target.Pet = petMotion.MoveTo(target.Pet, elapsed, .15);
            return target;
        }

        internal bool IsOverHead(Point local)
        {
            if (RenderSize.Width <= 0 || RenderSize.Height <= 0) return false;
            return KittenArt.IsOverHead(ToScene(local), headMatrix);
        }

        internal double PetDirection(Point local) { return KittenArt.PetDirection(ToScene(local), headMatrix); }

        internal static Vector CursorGaze(double xFraction, double yFraction)
        {
            return new Vector(Math.Max(-1, Math.Min(1, (xFraction - .50) * 4)),
                Math.Max(-1, Math.Min(1, (yFraction - .35) * 4)));
        }

        private Point ToScene(Point local)
        {
            return new Point(local.X * SceneWidth / RenderSize.Width, local.Y * SceneHeight / RenderSize.Height);
        }

        protected override void OnRender(DrawingContext draw)
        {
            base.OnRender(draw);
            if (input == null || RenderSize.Width <= 0 || RenderSize.Height <= 0) return;
            draw.PushTransform(new ScaleTransform(RenderSize.Width / SceneWidth, RenderSize.Height / SceneHeight));
            ControlsArt.DrawFloor(draw, KittenArt.SeatContact, pointer);
            KittenArt.DrawBody(draw, torso, bodyMatrix, pose);
            ControlsArt.Draw(draw, input, time, pointer, tracking, pose.Impact);
            DrawTrail(draw, leftTrail, leftPoint, -1, leftTrace);
            DrawTrail(draw, rightTrail, rightPoint, 1, rightTrace);
            KittenArt.DrawPaw(draw, bodyMatrix, leftPoint, -1, leftPressure, mouseReach: mouseGrip);
            KittenArt.DrawPaw(draw, bodyMatrix, rightPoint, 1, rightPressure);
            KittenArt.DrawHead(draw, headMatrix, pose, Photo);
            KittenArt.DrawEffects(draw, headMatrix, pose, time, input.BubblePoppedAt, !tracking);
            draw.Pop();
        }

        private void DrawTrail(DrawingContext draw, PawTrail trail, Point point, int side, double strength)
        {
            if (strength < .06) return;
            int level = PawTrail.Level(input.Energy(time));
            if (level == 0) return;
            int copies = level == 3 ? 4 : level;
            double opacity = (level == 1 ? .10 : level == 2 ? .28 : .49) * (.60 + .40 * strength);
            Point last = point;
            for (int i = copies - 1; i >= 0; i--)
            {
                Point earlier;
                if (!trail.TrySample(time, 22 + i * 24, point, out earlier) || (earlier - last).Length < 4.2)
                    continue;
                draw.PushOpacity(opacity * Math.Pow(.73, i));
                KittenArt.DrawPaw(draw, bodyMatrix, earlier, side, 0, true);
                draw.Pop();
                last = earlier;
            }
        }
    }
}

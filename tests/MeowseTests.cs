using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Meowse
{
    internal static class MeowseTests
    {
        private static readonly IntPtr Device = new IntPtr(1);
        private static readonly IntPtr Second = new IntPtr(2);

        [STAThread]
        private static void Main(string[] args)
        {
            CheckLocalization();
            CheckKeyboard();
            CheckMouse();
            CheckRenderedMouseClicks();
            CheckExpressions();
            CheckAnimationSpring();
            CheckPawTrail();
            CheckPawArrival();
            CheckCombinedControls();
            CheckCursorTracking();
            CheckPlantedHips();
            CheckForelegArticulation();
            CheckMouseReachDirection();
            CheckMousePlacement();
            CheckKeyReachContacts();
            CheckRenderedPawEcho();
            CheckMischief();
            CheckSleepBubble();
            CheckRegistration();
            RenderChecks(args);
            Console.WriteLine("PASS: mouse beside Space with movement clearance, short diagonal reach, lifted key paths and planted contact, seated torso, arm echoes, gaze, mouse clicks, petting, sleep bubble, overlay and photo");
        }

        private static void CheckLocalization()
        {
            string folder = Path.Combine(Path.GetTempPath(), "meowse-test-" + Guid.NewGuid().ToString("N"));
            var profile = new AppProfile(folder, null);
            var uiCulture = System.Threading.Thread.CurrentThread.CurrentUICulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("tr-TR");
                Expect(profile.LoadLanguage().Code == "en", "first launch uses English on a Turkish-language system");
                Expect(UiLanguage.FromCode("?").Code == "en", "invalid locale falls back to English");
                foreach (UiLanguage language in UiLanguage.All)
                {
                    profile.SaveLanguage(language);
                    Expect(profile.LoadLanguage().Code == language.Code, "every selected language round-trips");
                    foreach (UiText item in Enum.GetValues(typeof(UiText)))
                        Expect(!String.IsNullOrWhiteSpace(language[item]), "every language translates every UI string");
                }
                File.Delete(Path.Combine(folder, "language.txt"));
                var window = new PetWindow(profile);
                try
                {
                    var field = typeof(PetWindow).GetField("menu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var menu = (System.Windows.Forms.ContextMenuStrip)field.GetValue(window);
                    var picker = (System.Windows.Forms.ToolStripMenuItem)menu.Items["Language"];
                    Expect(window.Title == "meowse | Desktop cat" && picker.Text == "Language", "English appears in the window and menu");
                    foreach (UiLanguage option in UiLanguage.All)
                    {
                        var choice = (System.Windows.Forms.ToolStripMenuItem)picker.DropDownItems[option.Code];
                        choice.PerformClick();
                        Expect(window.Title == "meowse | " + option[UiText.DesktopCat] && picker.Text == option[UiText.Language]
                            && choice.Checked, "every language changes the live window and menu");
                        Expect(profile.LoadLanguage().Code == option.Code, "each menu selection persists for the next launch");
                    }
                }
                finally { window.Close(); }

                string previous = Path.Combine(folder, "previous-cat.png");
                File.WriteAllText(previous, "custom photo fixture");
                var migrating = new AppProfile(folder, previous);
                Expect(File.ReadAllText(migrating.ResolvePhoto()) == "custom photo fixture" && !File.Exists(previous),
                    "the custom photo follows the rebrand");
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentUICulture = uiCulture;
                File.Delete(Path.Combine(folder, "language.txt"));
                File.Delete(Path.Combine(folder, "cat.png"));
                File.Delete(Path.Combine(folder, "previous-cat.png"));
                if (Directory.Exists(folder)) Directory.Delete(folder);
            }
        }

        private static void CheckKeyboard()
        {
            var state = new Activity();
            state.Reset(0);
            KeyCap a = KeyboardDeck.Get(0x1e);
            KeyCap l = KeyboardDeck.Get(0x26);
            KeyCap space = KeyboardDeck.Get(0x39);
            KeyCap enter = KeyboardDeck.Get(0x1c);
            KeyCap right = KeyboardDeck.Get(0x14d);
            Expect(space.Bounds.Width > 5 * a.Bounds.Width, "dedicated spacebar");
            Expect(ControlsArt.KeyBounds(space).Bottom < ControlsArt.KeyBounds(KeyboardDeck.Get(0x02)).Top,
                "the spacebar is on the far edge, next to the cat");
            Expect(ControlsArt.KeyBounds(a).Left > ControlsArt.KeyBounds(l).Left,
                "keyboard turns 180 degrees, including left and right");
            Expect(ControlsArt.ViewerHand(a.Hand) == Hand.Right && ControlsArt.ViewerHand(l.Hand) == Hand.Left,
                "turning the keyboard switches the screen-side paws");
            Expect(Math.Round(CatView.SceneWidth * PetWindow.SmallScale) <= 215
                && Math.Round(CatView.SceneHeight * PetWindow.SmallScale) <= 170, "small menu uses the smaller footprint");
            Expect(enter.Hand == Hand.Right && right.Hand == Hand.Right, "Enter and arrows have right-hand positions");
            Expect(KeyboardDeck.Get(0x4d) == null && KeyboardDeck.Get(0x45) == null && KeyboardDeck.Get(0x11c) == null,
                "the compact deck omits numpad, NumLock and numpad Enter");
            double leftEdge = double.MaxValue, rightEdge = double.MinValue;
            foreach (KeyCap cap in KeyboardDeck.Caps)
            {
                Rect bounds = ControlsArt.KeyBounds(cap);
                leftEdge = Math.Min(leftEdge, bounds.Left);
                rightEdge = Math.Max(rightEdge, bounds.Right);
                Point contact = ControlsArt.BoardPoint(PawMotion.Contact(cap, Hand.Right));
                Expect(bounds.Contains(contact), "each paw target follows its scaled key");
            }
            Expect(rightEdge - leftEdge < 175, "typing and navigation fit in the smaller deck");
            Point original = new Point(165, 285);
            Expect((ControlsArt.BoardLocal(ControlsArt.BoardPoint(original)) - original).Length < .001, "keyboard transforms round-trip");
            Point boardFront = ControlsArt.BoardPoint(new Point(230, 235));
            Point boardBack = ControlsArt.BoardPoint(new Point(230, 280));
            Expect(boardFront.X < boardBack.X - 5 && boardFront.Y > boardBack.Y + 24,
                "the control plane angles toward the cat's anatomical right");
            RawInput.DecodeKeyboard(state, Device, 70, 0x1e, 0);
            RawInput.DecodeKeyboard(state, Device, 600, 0x1e, 0);
            Expect(state.Target(Hand.Left) == a && state.Target(Hand.Right) == null, "left key uses only the left paw");
            Expect(state.Depth(a, 600) > 0.99, "repeated make does not restart held key animation");
            Expect(!state.IsAsleep(20000), "sleep cannot start while a key is held");
            RawInput.DecodeKeyboard(state, Device, 650, 0x26, 0);
            Expect(state.Target(Hand.Left) == a && state.Target(Hand.Right) == l, "independent hands");
            RawInput.DecodeKeyboard(state, Second, 720, 0x1e, 0);
            RawInput.DecodeKeyboard(state, Device, 800, 0x1e, 1);
            Expect(state.Target(Hand.Left) == a && state.Depth(a, 950) > 0.99, "second keyboard holds the key after first release");
            state.RemoveDevice(Second, 960);
            state.Advance(1090);
            Expect(state.Target(Hand.Left) == null && state.Depth(a, 1090) == 0, "disconnected keyboard releases only its keys");
            Expect(state.Target(Hand.Right) == l, "disconnect preserves the other side");
            RawInput.DecodeKeyboard(state, Device, 1100, 0x1c, 0);
            Expect(state.Target(Hand.Right) == enter, "latest key within a hand wins");
            RawInput.DecodeKeyboard(state, Device, 1220, 0x1c, 1);
            Expect(state.Target(Hand.Right) == l, "releasing Enter returns to the still-held key");
            RawInput.DecodeKeyboard(state, Device, 1230, 0x26, 1);
            RawInput.DecodeKeyboard(state, Device, 1400, 0x39, 0);
            RawInput.DecodeKeyboard(state, Device, 1425, 0x39, 1);
            Expect((state.Target(Hand.Left) == space || state.Target(Hand.Right) == space) && state.Depth(space, 1480) > 0.8, "fast spacebar tap remains visible");
            state.Advance(1700);
            RawInput.DecodeKeyboard(state, Device, 1710, 0x39, 0);
            Expect(state.Depth(space, 1710) == 0 && state.Depth(space, 1790) > 0.9, "a genuine second tap starts a new depression");
            RawInput.DecodeKeyboard(state, Device, 1810, 0x39, 1);
            RawInput.DecodeKeyboard(state, Device, 1820, 0x4d, 2);
            Expect(state.Target(Hand.Right) == right, "extended scan code selects the right arrow");
            state.Reset(2000);
            Expect(state.Target(Hand.Left) == null && state.Target(Hand.Right) == null && state.Depth(space, 2000) == 0, "pause clears held keys and effects");
        }

        private static void CheckMouse()
        {
            var state = new Activity();
            state.Reset(0);
            RawInput.DecodeMouse(state, Device, 100, 0x0001, 36, -22, 0);
            Vector mouse = state.Pointer(100);
            Expect(mouse.X > 0 && mouse.Y < 0, "mouse moves right and up");
            Expect(state.MouseButton(0, 180) > 0.9 && state.MouseButton(1, 180) == 0, "left click lights only its own button");
            RawInput.DecodeMouse(state, Device, 500, 0x0002 | 0x0004, -55, 47, 0);
            mouse = state.Pointer(500);
            Expect(mouse.X < 0 && mouse.Y > 0, "mouse moves left and down");
            Expect(state.MouseButton(0, 630) == 0 && state.MouseButton(1, 630) > 0.9, "release and right click are independent");
            RawInput.DecodeKeyboard(state, Device, 631, 0x39, 0);
            Expect(state.Target(Hand.Left) == KeyboardDeck.Get(0x39), "Space uses the paw away from the held mouse");
            RawInput.DecodeKeyboard(state, Device, 633, 0x39, 1);
            RawInput.DecodeMouse(state, Device, 640, 0x0008 | 0x0400, 0, 0, -120);
            Expect(state.Scroll(670) < 0, "scroll direction is preserved");
            Expect(state.Pointer(2100).Length < 0.25, "the miniature mouse eases back toward center");
        }

        private static void CheckRenderedMouseClicks()
        {
            var state = new Activity();
            state.Reset(0);
            BitmapSource neutral = RenderVisual(draw => ControlsArt.Draw(draw, state, 0, default(Vector), true, 0));
            Point home = ControlsArt.MousePoint(default(Vector));
            int mouseX = (int)home.X, mouseY = (int)home.Y;
            var viewerLeft = new Int32Rect(mouseX - 14, mouseY + 3, 10, 19);
            var viewerRight = new Int32Rect(mouseX + 2, mouseY + 4, 10, 17);
            RawInput.DecodeMouse(state, Device, 10, 1, 0, 0, 0);
            BitmapSource leftClick = RenderVisual(draw => ControlsArt.Draw(draw, state, 95, default(Vector), true, 0));
            Expect(ChangedPixels(neutral, leftClick, viewerRight) > 28 && ChangedPixels(neutral, leftClick, viewerLeft) < 5,
                "the logical left click highlights only the cat-side left button");
            state.Reset(100);
            RawInput.DecodeMouse(state, Device, 110, 4, 0, 0, 0);
            BitmapSource rightClick = RenderVisual(draw => ControlsArt.Draw(draw, state, 195, default(Vector), true, 0));
            Expect(ChangedPixels(neutral, rightClick, viewerLeft) > 28 && ChangedPixels(neutral, rightClick, viewerRight) < 5,
                "the logical right click highlights only the cat-side right button");
            state.Reset(200);
            RawInput.DecodeMouse(state, Device, 210, 0x10, 0, 0, 0);
            BitmapSource middleClick = RenderVisual(draw => ControlsArt.Draw(draw, state, 295, default(Vector), true, 0));
            Expect(ChangedPixels(neutral, middleClick, new Int32Rect(mouseX - 6, mouseY, 9, 13)) > 12,
                "the middle click highlights the wheel");
        }

        private static void CheckExpressions()
        {
            MotionPose quiet = MotionPose.Sample(0, 0, -10000, 0, 0, -10000, false, 0, 0);
            MotionPose playful = MotionPose.Sample(800, 0, -10000, 0, 0, -10000, false, 4, 0.8);
            MotionPose drowsy = MotionPose.Sample(15530, 15530, -10000, 0, 0, -10000, false, 0, 0);
            MotionPose sleep = MotionPose.Sample(19400, 19400, -10000, 0, 0, -10000, false, 0, 0);
            Expect(quiet.EyeOpen > 0.90, "the model starts with eyes wide open");
            Expect(playful.Alert > 0.68 && playful.Energy > 0.70 && playful.EyeOpen > quiet.EyeOpen,
                "fast taps and accent keys give an excited face");
            Expect(drowsy.EyeOpen < 0.05 && sleep.Sleep > 0.99 && sleep.EyeOpen < 0.01, "idle expressions still work");
        }

        [DllImport("user32.dll")]
        private static extern uint GetRegisteredRawInputDevices(IntPtr devices, ref uint count, uint elementSize);

        private static void CheckAnimationSpring()
        {
            var spring = new MotionSpring(0);
            double first = spring.MoveTo(100, 1.0 / 60, .12);
            Expect(first > 0 && first < 35, "a new target starts with eased movement");
            Expect(spring.MoveTo(-200, 0, .12) == first, "a retarget never snaps at the event time");

            var atThirty = new MotionSpring(-13.5);
            var atSixty = new MotionSpring(-13.5);
            for (int i = 0; i < 6; i++) atThirty.MoveTo(85, 1.0 / 30, .19);
            for (int i = 0; i < 12; i++) atSixty.MoveTo(85, 1.0 / 60, .19);
            Expect(Math.Abs(atThirty.Value - atSixty.Value) < 1e-8, "spring timing is independent of render frame rate");

            var moving = new PointSpring(new Point(140, 210));
            Point a = moving.MoveTo(new Point(200, 216), 1.0 / 60, .10);
            Point b = moving.MoveTo(new Point(93, 248), 1.0 / 60, .10);
            Expect((b - a).Length < 22 && (b - new Point(93, 248)).Length > 30,
                "a moving paw blends into the new trajectory rather than jumping");
        }

        private static void CheckPawArrival()
        {
            var state = new Activity();
            state.Reset(0);
            var view = new CatView();
            var device = new IntPtr(1);
            view.SetFrame(state, 0, 0, 0, -10000, false, true);
            RawInput.DecodeKeyboard(state, device, 90, 0x1e, 0);
            for (long now = 107; now <= 345; now += 17)
                view.SetFrame(state, now, 0, 0, -10000, false, true);

            var field = typeof(CatView).GetField("rightPoint",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Point settled = (Point)field.GetValue(view);
            Point contact = ControlsArt.BoardPoint(PawMotion.Contact(KeyboardDeck.Get(0x1e), Hand.Left));
            contact += ControlsArt.KeyTravel;
            Expect((settled - contact).Length < 2, "the smoothed paw settles over the held key");

            RawInput.DecodeKeyboard(state, device, 350, 0x14, 0);
            view.SetFrame(state, 367, 0, 0, -10000, false, true);
            Point first = (Point)field.GetValue(view);
            Expect((first - settled).Length < 14, "switching active keys preserves paw continuity");
        }

        private static void CheckCombinedControls()
        {
            var state = new Activity();
            state.Reset(0);
            Expect(ControlsArt.MousePoint(new Vector()).X < 100, "the mouse sits on the cat's anatomical right");
            var view = new CatView();
            view.SetFrame(state, 0, 0, 0, -10000, false, true);
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var left = typeof(CatView).GetField("leftPoint", flags);
            var right = typeof(CatView).GetField("rightPoint", flags);
            var head = typeof(CatView).GetField("headMatrix", flags);
            var poseField = typeof(CatView).GetField("pose", flags);
            Point neutralHead = ((Matrix)head.GetValue(view)).Transform(new Point(594, 420));

            // Enter usually belongs to the mouse-side paw in the flipped keyboard view.
            RawInput.DecodeKeyboard(state, Device, 90, 0x1c, 0);
            for (long now = 107; now <= 447; now += 17)
            {
                RawInput.DecodeMouse(state, Second, now, 0, 9, 2, 0);
                view.SetFrame(state, now, 0, 0, -10000, false, true);
            }
            Point key = ControlsArt.BoardPoint(PawMotion.Contact(KeyboardDeck.Get(0x1c), Hand.Left));
            Point mouse = ControlsArt.MouseContact(state.Pointer(447));
            Expect(((Point)right.GetValue(view) - key).Length < 4, "the available paw takes over a held key");
            Expect(((Point)left.GetValue(view) - mouse).Length < 6, "the right paw stays on the moving mouse while typing");
            Point loweredHead = ((Matrix)head.GetValue(view)).Transform(new Point(594, 420));
            MotionPose typing = (MotionPose)poseField.GetValue(view);
            Expect(loweredHead.Y - neutralHead.Y > 9 && typing.HeadPitch > .65 && typing.LookY > .65,
                "typing lowers the head as the eyes follow the keys");
            Expect(typing.BodyYaw > .7, "the chest turns toward the mouse while seated");

            RawInput.DecodeMouse(state, Second, 450, 1, 0, 0, 0);
            RawInput.DecodeKeyboard(state, Device, 455, 0x1e, 0);
            for (long now = 472; now <= 710; now += 17)
                view.SetFrame(state, now, 0, 0, -10000, false, true);
            Point letter = ControlsArt.BoardPoint(PawMotion.Contact(KeyboardDeck.Get(0x1e), Hand.Left));
            Expect(((Point)right.GetValue(view) - letter).Length < 4, "the free paw can also reach the opposite side");
            Expect(((Point)left.GetValue(view) - ControlsArt.MouseContact(state.Pointer(710))).Length < 4, "holding a mouse button preserves the grip");

            RawInput.DecodeKeyboard(state, Device, 715, 0x1e, 1);
            for (long now = 732; now <= 970; now += 17)
                view.SetFrame(state, now, 0, 0, -10000, false, true);
            Expect(((Point)right.GetValue(view) - key).Length < 4, "releasing A returns the free paw to still-held Enter");
            RawInput.DecodeMouse(state, Second, 975, 2, 0, 0, 0);
            for (long now = 992; now <= 1810; now += 17)
                view.SetFrame(state, now, 0, 0, -10000, false, true);
            Expect(((Point)left.GetValue(view) - key).Length < 4, "the usual paw resumes the held key after mouse activity ends");
        }

        private static void CheckPawTrail()
        {
            Expect(PawTrail.Level(0) == 0 && PawTrail.Level(.9) == 1
                && PawTrail.Level(1.9) == 2 && PawTrail.Level(3.1) == 3, "the trail has three typing intensity levels");
            var trail = new PawTrail();
            trail.Record(new Point(166, 232), 0);
            trail.Record(new Point(172, 228), 20);
            trail.Record(new Point(178, 223), 40);
            Point sample;
            Expect(trail.TrySample(40, 16, new Point(178, 223), out sample) && sample.X == 172,
                "a fast paw leaves a recent trace on its trajectory");
            trail.Record(new Point(178, 223), 60);
            Expect(!trail.TrySample(80, 16, new Point(178, 223), out sample), "a still paw has no trace");
            Expect(!trail.TrySample(200, 16, new Point(178, 223), out sample), "old samples cannot flash on screen");
        }

        private static void CheckCursorTracking()
        {
            var state = new Activity();
            state.Reset(0);
            var view = new CatView();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var pose = typeof(CatView).GetField("pose", flags);
            for (long now = 17; now <= 510; now += 17)
            {
                RawInput.DecodeMouse(state, Device, now, 0, -9, 7, 0);
                view.SetFrame(state, now, .90, -.75, -10000, false, true);
            }
            MotionPose looking = (MotionPose)pose.GetValue(view);
            Expect(looking.LookX > .72 && looking.LookY < -.6, "the eyes follow the desktop cursor even while reaching left");
            RawInput.DecodeKeyboard(state, Device, 520, 0x1c, 0);
            for (long now = 537; now <= 775; now += 17)
            {
                RawInput.DecodeMouse(state, Device, now, 0, -9, 7, 0);
                view.SetFrame(state, now, .90, -.75, -10000, false, true);
            }
            looking = (MotionPose)pose.GetValue(view);
            Expect(looking.LookY > .60 && looking.HeadPitch > .6, "typing keeps its downward gaze during mouse activity");
        }

        private static void CheckPlantedHips()
        {
            var relaxed = new MotionPose();
            var reaching = new MotionPose { BodyYaw = .85 };
            var skin = new TorsoSkin();
            BitmapSource resting = RenderVisual(draw => KittenArt.DrawBody(draw, skin, KittenArt.ChestMatrix(0, 0, relaxed), relaxed));
            BitmapSource leaned = RenderVisual(draw => KittenArt.DrawBody(draw, skin, KittenArt.ChestMatrix(-37, 12, reaching), reaching));
            Expect(ChangedPixels(resting, leaned, new Int32Rect(130, 195, 91, 20)) == 0,
                "the lower body stays at the same pixels while reaching");
            Expect(ChangedPixels(resting, leaned, new Int32Rect(95, 109, 133, 53)) > 500,
                "the upper body still leans toward the mouse");
        }

        private static void CheckForelegArticulation()
        {
            var shoulder = new Point(140, 152);
            ForelegPose seated = ForelegPose.Solve(shoulder, new Point(165, 209), -1);
            ForelegPose stretched = ForelegPose.Solve(shoulder, new Point(53, 350), -1);
            foreach (ForelegPose pose in new[] { seated, stretched })
            {
                Expect((pose.Elbow - pose.Shoulder).Length <= ForelegPose.UpperLength + .001,
                    "the projected upper arm cannot stretch beyond its segment length");
                Expect((pose.Wrist - pose.Elbow).Length <= ForelegPose.LowerLength + .001,
                    "the projected forearm cannot stretch beyond its segment length");
            }
            Expect((seated.Paw - new Point(165, 209)).Length < .01, "a reachable contact still lands exactly");
            Matrix chest = KittenArt.ChestMatrix(-31, 18, new MotionPose { BodyYaw = .85 });
            Point mouse = ControlsArt.MouseContact(new Vector(-19, 14));
            Expect((KittenArt.PlaceForeleg(chest, mouse, -1, mouseReach: 1).Paw - mouse).Length < 1,
                "the mouse stays reachable without stretching the arm");

            var rest = new Point(167, 211);
            var key = new Point(230, 262);
            Point raised = PawMotion.StepForward(rest, key, .5, 9);
            Expect(raised.Y < PawMotion.Mix(rest, key, .5).Y - 5,
                "the paw lifts above the direct path before planting on the key");
            Expect(PawMotion.StepForward(rest, key, 0, 9) == rest && PawMotion.StepForward(rest, key, 1, 9) == key,
                "the lift and plant meet their original contact points");
        }

        private static void CheckMouseReachDirection()
        {
            var state = new Activity();
            state.Reset(0);
            var view = new CatView();
            for (long now = 0; now <= 510; now += 17)
            {
                RawInput.DecodeMouse(state, Device, now, 0, -10, 6, 0);
                view.SetFrame(state, now, 0, 0, -10000, false, true);
            }
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            Matrix chest = (Matrix)typeof(CatView).GetField("bodyMatrix", flags).GetValue(view);
            Point target = (Point)typeof(CatView).GetField("leftPoint", flags).GetValue(view);
            ForelegPose reach = KittenArt.PlaceForeleg(chest, target, -1, mouseReach: 1);
            Vector direction = reach.Paw - reach.Shoulder;
            Expect(direction.Y >= 61 && Math.Abs(direction.X) / direction.Y < .70,
                "the foreleg descends diagonally from the shoulder to the mouse");
            Expect((reach.Paw - target).Length < 1.5, "the rendered pad reaches the mouse");
            Expect(direction.Length < 96, "the nearer position shortens the projected foreleg");
        }

        private static void CheckMousePlacement()
        {
            Point home = ControlsArt.MousePoint(default(Vector));
            double spaceRow = KeyboardDeck.Get(0x39).Center.Y;
            Expect(Math.Abs(ControlsArt.BoardLocal(home).Y - spaceRow) < 9,
                "the mouse is beside the Space row in the keyboard's own projection");
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            Type controls = typeof(ControlsArt);
            Rect deck = (Rect)controls.GetField("Deck", flags).GetValue(null);
            Matrix board = (Matrix)controls.GetField("BoardProjection", flags).GetValue(null);
            Matrix mouse = (Matrix)controls.GetField("MouseProjection", flags).GetValue(null);
            var mouseShell = (Geometry)controls.GetField("MouseShell", flags).GetValue(null);
            var keyboard = new RectangleGeometry(deck, 7.4, 7.4, new MatrixTransform(board));
            foreach (int x in new[] { -19, 19 })
            foreach (int y in new[] { -14, 14 })
            {
                Point atLimit = ControlsArt.MousePoint(new Vector(x, y));
                Matrix projectedMouse = mouse;
                projectedMouse.Translate(atLimit.X, atLimit.Y);
                Geometry footprint = mouseShell.Clone();
                footprint.Transform = new MatrixTransform(projectedMouse);
                Expect(keyboard.FillContainsWithDetail(footprint) == IntersectionDetail.Empty,
                    "the moved mouse shell stays clear of the keyboard");
            }
        }

        private static void CheckKeyReachContacts()
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var chest = typeof(CatView).GetField("bodyMatrix", flags);
            foreach (int scan in new[] { 0x01, 0x1e, 0x2c, 0x1c, 0x14d })
            {
                KeyCap key = KeyboardDeck.Get(scan);
                var input = new Activity();
                input.Reset(0);
                var view = new CatView();
                view.SetFrame(input, 0, 0, 0, -10000, false, true);
                input.Keyboard(Device, 20, key, true);
                for (long now = 37; now <= 430; now += 17)
                    view.SetFrame(input, now, 0, 0, -10000, false, true);

                int side = ControlsArt.ViewerHand(key.Hand) == Hand.Left ? -1 : 1;
                Point target = ControlsArt.BoardPoint(PawMotion.Contact(key, key.Hand)) + ControlsArt.KeyTravel;
                ForelegPose mounted = KittenArt.PlaceForeleg((Matrix)chest.GetValue(view), target, side);
                Expect((mounted.Paw - target).Length < 1.6, "the bounded foreleg reaches the selected keyboard contact");
            }
        }

        private static BitmapSource RenderVisual(Action<DrawingContext> paint)
        {
            var visual = new DrawingVisual();
            using (DrawingContext draw = visual.RenderOpen())
                paint(draw);
            var image = new RenderTargetBitmap((int)CatView.SceneWidth, (int)CatView.SceneHeight, 96, 96, PixelFormats.Pbgra32);
            image.Render(visual);
            return image;
        }

        private static void CheckRenderedPawEcho()
        {
            var view = new CatView();
            var size = new Size(CatView.SceneWidth, CatView.SceneHeight);
            view.Measure(size);
            view.Arrange(new Rect(size));
            var state = new Activity();
            state.Reset(0);
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var left = typeof(CatView).GetField("leftTrace", flags);
            var right = typeof(CatView).GetField("rightTrace", flags);
            int peak = 0;
            int[] keys = { 0x02, 0x2f, 0x05, 0x0f, 0x21, 0x10, 0x1c, 0x39, 0x1e, 0x14 };
            for (int frame = 0; frame < 50; frame++)
            {
                long now = frame * 1000 / 60;
                if (frame % 5 == 0) RawInput.DecodeKeyboard(state, Device, now, keys[frame / 5], 0);
                if (frame % 5 == 3) RawInput.DecodeKeyboard(state, Device, now, keys[frame / 5], 1);
                view.SetFrame(state, now, 0, 0, -10000, false, true);
                if (frame < 20 || frame % 2 != 0) continue;
                BitmapSource withEcho = Render(view);
                left.SetValue(view, 0.0);
                right.SetValue(view, 0.0);
                view.InvalidateVisual();
                BitmapSource withoutEcho = Render(view);
                peak = Math.Max(peak, ChangedPixels(withEcho, withoutEcho, new Int32Rect(86, 155, 192, 119)));
            }
            Expect(peak > 75, "fast typing draws a visible arm echo in the rendered scene");
        }

        private static int ChangedPixels(BitmapSource first, BitmapSource second, Int32Rect area)
        {
            int stride = area.Width * 4;
            var a = new byte[stride * area.Height];
            var b = new byte[a.Length];
            first.CopyPixels(area, a, stride, 0);
            second.CopyPixels(area, b, stride, 0);
            int count = 0;
            for (int i = 0; i < a.Length; i += 4)
                if (Math.Abs(a[i] - b[i]) + Math.Abs(a[i + 1] - b[i + 1])
                    + Math.Abs(a[i + 2] - b[i + 2]) + Math.Abs(a[i + 3] - b[i + 3]) > 34)
                    count++;
            return count;
        }

        private static void CheckMischief()
        {
            var input = new Activity();
            input.Reset(0);
            MotionPose forming = MotionPose.Sample(4660, 4660, -10000, 0, 0, -10000, false, 0, 0);
            MotionPose swat = MotionPose.Sample(6100, 6100, -10000, 0, 0, -10000, false, 0, 0);
            MotionPose pet = MotionPose.Sample(340, 0, -10000, 0, 0, 0, false, 0, 0, -1);
            MotionPose petBlink = MotionPose.Sample(700, 0, -10000, 0, 0, 0, false, 0, 0);
            MotionPose petDone = MotionPose.Sample(1500, 0, -10000, 0, 0, 0, false, 0, 0);
            Expect(forming.Suspicion > .6 && forming.Swat < .01, "the sneaky glance anticipates the swat");
            Expect(swat.Swat > .9 && swat.Impact > .9, "the paw hits the miniature key at the payoff");
            Expect(pet.Pet > .9 && pet.HeadX < -5 && pet.HeadAngle < -8, "the cat leans toward the pet");
            Expect(petBlink.EyeOpen < .4 && petDone.Pet == 0, "petting gives a slow blink and fades out");
            MotionPose tailLook = MotionPose.Sample(10000, 10000, -10000, 0, 0, -10000, false, 0, 0);
            Expect(tailLook.LookX > .7 && tailLook.HeadX > 8, "the idle cat glances at its own tail");

            var view = new CatView();
            view.SetFrame(input, 6100, 0, 0, -10000, false, true);
            Expect(input.Target(Hand.Left) == null && input.Target(Hand.Right) == null
                && input.Depth(KeyboardDeck.Get(0x39), 6100) == 0, "the swat does not register a real input event");

            RawInput.DecodeKeyboard(input, new IntPtr(1), 6120, 0x1e, 0);
            MotionPose cancelled = MotionPose.Sample(6120, input.IdleFor(6120), input.WokeAt, 0, 0, -10000, false, 0, 0);
            Expect(cancelled.Swat == 0 && cancelled.Impact == 0 && input.Target(Hand.Left) == KeyboardDeck.Get(0x1e),
                "a real key immediately interrupts the idle prank");
        }

        private static void CheckSleepBubble()
        {
            var state = new Activity();
            state.Reset(0);
            state.Mouse(Device, 500, 0, 4, -2, 0);
            Expect(state.BubblePoppedAt < 0, "awake motion cannot pop a bubble");
            long now = Activity.BubbleStartsAt + 1600;
            MotionPose asleep = MotionPose.Sample(now, state.IdleFor(now), state.WokeAt, 0, 0, -10000, false, 0, 0);
            Expect(asleep.Sleep > .99 && asleep.Bubble > .99, "the bubble grows after the cat falls asleep");
            state.Mouse(Device, now, 0, 2, 0, 0);
            MotionPose waking = MotionPose.Sample(now, state.IdleFor(now), state.WokeAt, 0, 0, -10000, false, 0, 0);
            Expect(waking.Bubble == 0 && state.BubblePoppedAt == now && state.WokeAt == now, "the first movement pops the bubble and wakes the cat");
            state.Mouse(Device, now + 20, 0, 2, 0, 0);
            Expect(state.BubblePoppedAt == now, "further motion does not restart the pop");
            long keyWake = now + Activity.BubbleStartsAt + 1000;
            RawInput.DecodeKeyboard(state, Device, keyWake, 0x39, 0);
            Expect(state.BubblePoppedAt == keyWake, "a key press also wakes the cat");
        }

        private static void CheckRegistration()
        {
            using (var window = new HwndSource(new HwndSourceParameters("Pati input test")))
            {
                uint size = (uint)(8 + IntPtr.Size);
                uint count = 0;
                RawInput.SetEnabled(window.Handle, true);
                Expect(GetRegisteredRawInputDevices(IntPtr.Zero, ref count, size) != uint.MaxValue && count == 2, "keyboard and mouse registered");
                RawInput.SetEnabled(window.Handle, false);
                count = 0;
                Expect(GetRegisteredRawInputDevices(IntPtr.Zero, ref count, size) == 0 && count == 0, "pause deregisters both devices");
            }
        }

        private static void RenderChecks(string[] args)
        {
            var view = new CatView();
            var size = new Size(CatView.SceneWidth, CatView.SceneHeight);
            view.Measure(size);
            view.Arrange(new Rect(size));
            var state = new Activity();
            state.Reset(0);
            view.SetFrame(state, 0, 0, 0, -10000, false, true);
            RenderTargetBitmap normal = Render(view);
            var pixel = new byte[4];
            normal.CopyPixels(new Int32Rect(0, 0, 1, 1), pixel, 4, 0);
            Expect(pixel[3] == 0, "corner is transparent");
            normal.CopyPixels(new Int32Rect(308, 287, 1, 1), pixel, 4, 0);
            Expect(pixel[3] < 25, "no opaque platform connects the keyboard and mouse");
            normal.CopyPixels(new Int32Rect(180, 86, 1, 1), pixel, 4, 0);
            Expect(pixel[3] >= 247 && pixel[0] < 30 && pixel[1] < 30 && pixel[2] < 30,
                "the Photoshop muzzle renders without a mouth or nose");
            Expect(GreenIrisPixels(normal, new Int32Rect(148, 54, 29, 44)) > 130
                && GreenIrisPixels(normal, new Int32Rect(182, 54, 29, 44)) > 130, "both irises retain the Photoshop color");
            Expect(view.IsOverHead(new Point(185, 84)) && !view.IsOverHead(new Point(185, 184)),
                "the new head reacts to clicks while the body does not");
            string photoPath = Path.Combine(Path.GetTempPath(), "pati-test-" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                var photo = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[] { 165, 89, 46, 255 }, 4);
                SavePng(photo, photoPath);
                view.Photo = PetWindow.ReadPhoto(photoPath);
                File.Delete(photoPath);
                view.InvalidateVisual();
                RenderTargetBitmap custom = Render(view);
                custom.CopyPixels(new Int32Rect(205, 85, 1, 1), pixel, 4, 0);
                Expect(pixel[3] > 245 && pixel[0] > pixel[1] + 28 && pixel[1] > pixel[2] + 16, "the user photo is rendered and the file released");
            }
            finally { File.Delete(photoPath); }
            if (args.Length == 1) SavePng(normal, args[0]);
        }

        private static RenderTargetBitmap Render(CatView view)
        {
            view.UpdateLayout();
            var image = new RenderTargetBitmap((int)CatView.SceneWidth, (int)CatView.SceneHeight, 96, 96, PixelFormats.Pbgra32);
            image.Render(view);
            return image;
        }

        private static int GreenIrisPixels(BitmapSource image, Int32Rect eye)
        {
            int stride = eye.Width * 4;
            var pixels = new byte[eye.Height * stride];
            image.CopyPixels(eye, pixels, stride, 0);
            int count = 0;
            for (int i = 0; i < pixels.Length; i += 4)
                if (pixels[i + 3] >= 247 && pixels[i + 1] > 200 && pixels[i + 2] > 160 && pixels[i] < 135)
                    count++;
            return count;
        }

        private static void SavePng(BitmapSource bitmap, string path)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = File.Create(path)) encoder.Save(stream);
        }

        private static void Expect(bool correct, string description)
        {
            if (!correct) throw new InvalidOperationException(description);
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("meowse")]
[assembly: AssemblyProduct("meowse")]
[assembly: AssemblyDescription("Offline desktop cat")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Meowse
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            var app = new Application();
            app.Run(new PetWindow(AppProfile.ForCurrentUser()));
        }
    }

    internal sealed class PetWindow : Window
    {
        internal const double SmallScale = .52;
        private const int ExtendedStyle = -20;
        private const long TransparentToMouse = 0x20;
        private const long NoActivate = 0x08000000;
        private const long ToolWindow = 0x80;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Activity activity = new Activity();
        private readonly CatView cat = new CatView();
        private TimeSpan previousRenderingTime = TimeSpan.MinValue;
        private readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
        private readonly Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
        private readonly Dictionary<UiText, Forms.ToolStripMenuItem> labels =
            new Dictionary<UiText, Forms.ToolStripMenuItem>();
        private readonly Dictionary<UiLanguage, Forms.ToolStripMenuItem> languageOptions =
            new Dictionary<UiLanguage, Forms.ToolStripMenuItem>();
        private readonly Forms.ToolStripMenuItem pause;
        private readonly Forms.ToolStripMenuItem clickThrough;
        private readonly AppProfile profile;
        private readonly string photoPath;
        private UiLanguage language;
        private IntPtr handle;
        private HwndSource source;
        private bool tracking;
        private bool passThrough;
        private bool dragging;
        private bool pressing;
        private bool headTarget;
        private Point pressPoint;
        private long petAt = -10000;
        private double petDirection = 1;

        private System.Drawing.Point previousCursor;
        private bool hasCursorSample;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr(IntPtr handle, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr(IntPtr handle, int index, IntPtr value);

        internal PetWindow(AppProfile profile)
        {
            this.profile = profile;
            language = profile.LoadLanguage();
            photoPath = profile.ResolvePhoto();
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Content = cat;
            Width = CatView.SceneWidth;
            Height = CatView.SceneHeight;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Rect area = SystemParameters.WorkArea;
            Left = area.Right - Width - 24;
            Top = area.Bottom - Height - 14;

            AddMenuItem(menu.Items, UiText.ChoosePhoto, delegate { ChoosePhoto(); });
            AddMenuItem(menu.Items, UiText.ResetPhoto, delegate { ResetPhoto(); });
            var sizeMenu = AddMenuItem(menu.Items, UiText.Size);
            AddMenuItem(sizeMenu.DropDownItems, UiText.Small, delegate { SetSize(SmallScale); });
            AddMenuItem(sizeMenu.DropDownItems, UiText.Medium, delegate { SetSize(1); });
            AddMenuItem(sizeMenu.DropDownItems, UiText.Large, delegate { SetSize(1.35); });

            var languageMenu = AddMenuItem(menu.Items, UiText.Language);
            foreach (UiLanguage option in UiLanguage.All)
            {
                var item = new Forms.ToolStripMenuItem(option.Name) { Name = option.Code };
                item.Click += delegate { ChangeLanguage(option); };
                languageMenu.DropDownItems.Add(item);
                languageOptions.Add(option, item);
            }

            menu.Items.Add(new Forms.ToolStripSeparator());
            pause = AddMenuItem(menu.Items, UiText.PauseInput, delegate { ToggleTracking(); });
            clickThrough = AddMenuItem(menu.Items, UiText.ClickThrough, delegate { ToggleClickThrough(); });
            AddMenuItem(menu.Items, UiText.Quit, delegate { Close(); });
            RefreshLabels();
            tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(typeof(Program).Assembly.Location)
                ?? System.Drawing.SystemIcons.Application;
            tray.ContextMenuStrip = menu;
            tray.Visible = true;

            MouseLeftButtonDown += BeginPress;
            MouseMove += DragOnMove;
            MouseLeftButtonUp += EndPress;
            LostMouseCapture += delegate { pressing = false; };
            MouseRightButtonUp += delegate { menu.Show(Forms.Cursor.Position); };
            try { if (File.Exists(photoPath)) cat.Photo = ReadPhoto(photoPath); }
            catch (Exception ex) { if (!IsPhotoError(ex)) throw; }
        }

        private Forms.ToolStripMenuItem AddMenuItem(Forms.ToolStripItemCollection items, UiText key, EventHandler click = null)
        {
            var item = new Forms.ToolStripMenuItem { Name = key.ToString() };
            if (click != null) item.Click += click;
            items.Add(item);
            labels.Add(key, item);
            return item;
        }

        private void ChangeLanguage(UiLanguage selection)
        {
            language = selection;
            RefreshLabels();
            try { profile.SaveLanguage(language); }
            catch (IOException) { ShowError(UiText.LanguageSaveError); }
            catch (UnauthorizedAccessException) { ShowError(UiText.LanguageSaveError); }
        }

        private void RefreshLabels()
        {
            foreach (var item in labels) item.Value.Text = language[item.Key];
            foreach (var item in languageOptions) item.Value.Checked = item.Key == language;
            Title = "meowse | " + language[UiText.DesktopCat];
            tray.Text = Title;
            RefreshTrackingLabel();
        }

        private void RefreshTrackingLabel()
        {
            pause.Checked = !tracking;
            pause.Text = language[tracking ? UiText.PauseInput : UiText.ResumeInput];
        }

        private void ShowError(UiText message)
        {
            MessageBox.Show(language[message], "meowse", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            handle = new WindowInteropHelper(this).Handle;
            source = HwndSource.FromHwnd(handle);
            source.AddHook(WindowMessage);
            Microsoft.Win32.SystemEvents.SessionSwitch += OnSessionChange;
            UpdateWindowStyle();
            ToggleTracking();
            CompositionTarget.Rendering += RenderFrame;
        }

        protected override void OnClosed(EventArgs e)
        {
            CompositionTarget.Rendering -= RenderFrame;
            Microsoft.Win32.SystemEvents.SessionSwitch -= OnSessionChange;
            if (source != null) source.RemoveHook(WindowMessage);
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            base.OnClosed(e);
        }

        private void OnSessionChange(object sender, Microsoft.Win32.SessionSwitchEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                activity.Reset(clock.ElapsedMilliseconds);
                hasCursorSample = false;
            }));
        }

        private IntPtr WindowMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (tracking)
            {
                if (message == RawInput.Message) RawInput.Read(lParam, activity, clock.ElapsedMilliseconds);
                if (message == RawInput.DeviceChange && wParam.ToInt64() == RawInput.DeviceRemoved)
                    activity.RemoveDevice(lParam, clock.ElapsedMilliseconds);
            }
            return IntPtr.Zero;
        }

        private void ToggleTracking()
        {
            try
            {
                RawInput.SetEnabled(handle, !tracking);
                tracking = !tracking;
                activity.Reset(clock.ElapsedMilliseconds);
                hasCursorSample = false;
            }
            catch (Win32Exception) { ShowError(UiText.TrackingError); }
            RefreshTrackingLabel();
        }

        private void ToggleClickThrough()
        {
            passThrough = !passThrough;
            clickThrough.Checked = passThrough;
            UpdateWindowStyle();
        }

        private void UpdateWindowStyle()
        {
            long style = GetWindowLongPtr(handle, ExtendedStyle).ToInt64() | NoActivate | ToolWindow;
            style = passThrough ? style | TransparentToMouse : style & ~TransparentToMouse;
            SetWindowLongPtr(handle, ExtendedStyle, new IntPtr(style));
        }

        private void BeginPress(object sender, MouseButtonEventArgs e)
        {
            pressPoint = e.GetPosition(cat);
            headTarget = cat.IsOverHead(pressPoint);
            pressing = CaptureMouse();
        }

        private void DragOnMove(object sender, MouseEventArgs e)
        {
            if (!pressing || e.LeftButton != MouseButtonState.Pressed) return;
            Point point = e.GetPosition(cat);
            if (Math.Abs(point.X - pressPoint.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(point.Y - pressPoint.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            pressing = false;
            ReleaseMouseCapture();
            dragging = true;
            try { if (Mouse.LeftButton == MouseButtonState.Pressed) DragMove(); }
            finally { dragging = false; }
        }

        private void EndPress(object sender, MouseButtonEventArgs e)
        {
            if (!pressing) return;
            pressing = false;
            ReleaseMouseCapture();
            if (!headTarget) return;
            petDirection = cat.PetDirection(pressPoint);
            petAt = clock.ElapsedMilliseconds;
            if (tracking) activity.Touch(petAt);
        }

        private void SetSize(double scale)
        {
            double right = Left + Width;
            double bottom = Top + Height;
            Width = Math.Round(CatView.SceneWidth * scale);
            Height = Math.Round(CatView.SceneHeight * scale);
            Left = right - Width;
            Top = bottom - Height;
        }

        private void RenderFrame(object sender, EventArgs e)
        {
            var rendering = (RenderingEventArgs)e;
            if (!IsVisible || rendering.RenderingTime == previousRenderingTime) return;
            previousRenderingTime = rendering.RenderingTime;
            long now = clock.ElapsedMilliseconds;
            Vector gaze = default(Vector);
            if (tracking && cat.RenderSize.Width > 0 && cat.RenderSize.Height > 0)
            {
                var cursor = Forms.Cursor.Position;
                if (hasCursorSample && activity.HasAbsoluteMouse)
                    activity.Mouse(IntPtr.Zero, now, 0, cursor.X - previousCursor.X, cursor.Y - previousCursor.Y, 0);
                activity.HasAbsoluteMouse = false;
                previousCursor = cursor;
                hasCursorSample = true;
                Point local = cat.PointFromScreen(new Point(cursor.X, cursor.Y));
                gaze = CatView.CursorGaze(local.X / cat.RenderSize.Width, local.Y / cat.RenderSize.Height);
            }
            cat.SetFrame(activity, now, gaze.X, gaze.Y, petAt, dragging, tracking, petDirection);
        }

        private void ChoosePhoto()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog {
                Title = language[UiText.PhotoTitle],
                Filter = language[UiText.ImageFiles] + "|*.png;*.jpg;*.jpeg",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                BitmapSource photo = ReadPhoto(dialog.FileName);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(photo));
                AppProfile.WriteFile(photoPath, png.Save);
                cat.Photo = photo;
            }
            catch (Exception ex)
            {
                if (!IsPhotoError(ex)) throw;
                ShowError(UiText.PhotoOpenError);
            }
        }

        private void ResetPhoto()
        {
            try { File.Delete(photoPath); cat.Photo = null; }
            catch (Exception ex)
            {
                if (!IsPhotoError(ex)) throw;
                ShowError(UiText.PhotoResetError);
            }
        }

        internal static BitmapSource ReadPhoto(string path)
        {
            string root = Path.GetPathRoot(path);
            if (String.IsNullOrEmpty(root) || root.StartsWith(@"\\", StringComparison.Ordinal)
                || new DriveInfo(root).DriveType == DriveType.Network)
                throw new IOException("Choose a local PNG or JPEG file.");

            using (var stream = File.OpenRead(path))
            {
                if (stream.Length > 24 * 1024 * 1024) throw new IOException("The image must not exceed 24 MB.");
                BitmapDecoder decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnDemand);
                if (!(decoder is PngBitmapDecoder) && !(decoder is JpegBitmapDecoder))
                    throw new FileFormatException("Choose a PNG or JPEG file.");
                BitmapFrame frame = decoder.Frames[0];
                if (frame.PixelWidth > 2048 || frame.PixelHeight > 2048)
                    throw new IOException("Image dimensions must not exceed 2048 × 2048 pixels.");
                var photo = new WriteableBitmap(frame);
                photo.Freeze();
                return photo;
            }
        }

        private static bool IsPhotoError(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException || ex is FileFormatException
                || ex is NotSupportedException || ex is ArgumentException || ex is COMException;
        }
    }
}

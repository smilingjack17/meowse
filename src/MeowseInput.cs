using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;

namespace Meowse
{
    internal sealed class Activity
    {
        internal const int SleepStartsAt = 17250;
        internal const int BubbleStartsAt = 17900;
        internal const Hand TypingHand = Hand.Left;
        private readonly Dictionary<IntPtr, HashSet<KeyCap>> keyboards = new Dictionary<IntPtr, HashSet<KeyCap>>();
        private readonly Dictionary<IntPtr, int> mice = new Dictionary<IntPtr, int>();
        private readonly List<KeyCap> held = new List<KeyCap>();
        private readonly int[] keyCounts = new int[KeyboardDeck.Caps.Count];
        private readonly Hand[] owners = new Hand[KeyboardDeck.Caps.Count];
        private readonly Pressure[] keys = new Pressure[KeyboardDeck.Caps.Count];
        private readonly int[] buttonCounts = new int[3];
        private readonly Pressure[] buttons = new Pressure[3];
        private readonly PawMotion[] paws = { new PawMotion(), new PawMotion() };
        private readonly PawMotion typingPaw = new PawMotion();
        private long clock, lastInput, mouseAt, mouseStarted, pointerAt, wheelAt, energyAt, accentAt, transientPause;
        private Vector pointer;
        private double wheel, energy;
        internal long WokeAt { get; private set; }
        internal long BubblePoppedAt { get; private set; }
        internal bool HasAbsoluteMouse { get; set; }

        internal void Reset(long now)
        {
            clock = lastInput = now;
            WokeAt = mouseAt = mouseStarted = pointerAt = wheelAt = energyAt = accentAt = -10000;
            BubblePoppedAt = -10000;
            transientPause = -1;
            pointer = default(Vector);
            wheel = energy = 0;
            keyboards.Clear();
            mice.Clear();
            held.Clear();
            Array.Clear(keyCounts, 0, keyCounts.Length);
            Array.Clear(owners, 0, owners.Length);
            Array.Clear(keys, 0, keys.Length);
            Array.Clear(buttonCounts, 0, buttonCounts.Length);
            Array.Clear(buttons, 0, buttons.Length);
            foreach (PawMotion paw in paws) paw.Reset();
            typingPaw.Reset();
            HasAbsoluteMouse = false;
        }

        internal void Advance(long now)
        {
            clock = now;
            if (transientPause >= 0 && now >= transientPause)
            {
                Keyboard(IntPtr.Zero, transientPause, KeyboardDeck.Get(0x245), false);
                clock = now;
                transientPause = -1;
            }
            for (int i = 0; i < keys.Length; i++) keys[i].Prune(now);
            for (int i = 0; i < buttons.Length; i++) buttons[i].Prune(now);
            foreach (PawMotion paw in paws) paw.Prune(now);
            typingPaw.Prune(now);
        }

        internal void PauseKey(long now)
        {
            if (transientPause >= 0) Keyboard(IntPtr.Zero, now, KeyboardDeck.Get(0x245), false);
            Keyboard(IntPtr.Zero, now, KeyboardDeck.Get(0x245), true);
            transientPause = now + 115;
        }

        internal void Keyboard(IntPtr device, long now, KeyCap key, bool down)
        {
            clock = now;
            if (key == null) return;
            HashSet<KeyCap> contacts;
            if (!keyboards.TryGetValue(device, out contacts))
            {
                if (!down) return;
                contacts = new HashSet<KeyCap>();
                keyboards.Add(device, contacts);
            }

            if (down)
            {
                if (!contacts.Add(key)) return;
                Touch(now);
                if (++keyCounts[key.Index] > 1) return;
                Hand hand = key.Hand == Hand.Space ? ChooseThumb(now) : key.Hand;
                owners[key.Index] = hand;
                keys[key.Index].Press(now);
                held.Add(key);
                paws[(int)hand].Aim(key, hand, now);
                typingPaw.Aim(key, TypingHand, now);
                energy = Math.Min(4.5, Energy(now) + 0.84);
                energyAt = now;
                if (key.Accent) accentAt = now;
            }
            else
            {
                if (!contacts.Remove(key)) return;
                if (contacts.Count == 0) keyboards.Remove(device);
                ReleaseKey(key, now);
            }
        }

        private Hand ChooseThumb(long now)
        {
            if (HasMouseButton() || MouseWeight(now) > 0.28) return TypingHand;
            return Target(Hand.Left) == null ? Hand.Left : Hand.Right;
        }

        private void ReleaseKey(KeyCap key, long now)
        {
            lastInput = now;
            if (--keyCounts[key.Index] != 0) return;
            held.Remove(key);
            keys[key.Index].Release(now);
            Hand hand = owners[key.Index];
            owners[key.Index] = default(Hand);
            ReleasePaw(paws[(int)hand], key, hand, now, false);
            ReleasePaw(typingPaw, key, TypingHand, now, true);
        }

        private void ReleasePaw(PawMotion paw, KeyCap key, Hand hand, long now, bool anyHand)
        {
            if (paw.Target(now) != key) return;
            for (int i = held.Count - 1; i >= 0; i--)
            {
                if (!anyHand && owners[held[i].Index] != hand) continue;
                paw.Aim(held[i], hand, now);
                return;
            }
            paw.Release(now);
        }

        internal void RemoveDevice(IntPtr device, long now)
        {
            clock = now;
            HashSet<KeyCap> contacts;
            if (keyboards.TryGetValue(device, out contacts))
            {
                keyboards.Remove(device);
                foreach (KeyCap key in contacts) ReleaseKey(key, now);
            }
            int mask;
            if (mice.TryGetValue(device, out mask))
            {
                mice.Remove(device);
                for (int i = 0; i < buttons.Length; i++)
                    if ((mask & (1 << i)) != 0 && --buttonCounts[i] == 0) buttons[i].Release(now);
                lastInput = now;
            }
        }

        internal void Mouse(IntPtr device, long now, int flags, int dx, int dy, short scroll)
        {
            clock = now;
            if ((flags & 0x0fff) == 0 && dx == 0 && dy == 0) return;
            if (now - mouseAt > 650 && !HasMouseButton()) mouseStarted = now;
            Touch(now);
            mouseAt = now;
            if (dx != 0 || dy != 0)
            {
                Vector prior = Pointer(now);
                pointer = new Vector(Clamp(prior.X * 0.62 + dx * 0.48, 19), Clamp(prior.Y * 0.62 + dy * 0.44, 14));
                pointerAt = now;
            }
            if (scroll != 0)
            {
                wheel = Clamp(scroll / 120.0, 1);
                wheelAt = now;
            }
            int mask;
            mice.TryGetValue(device, out mask);
            for (int i = 0; i < buttons.Length; i++)
            {
                int bit = 1 << i;
                if ((flags & (1 << (i * 2))) != 0 && (mask & bit) == 0)
                {
                    mask |= bit;
                    if (++buttonCounts[i] == 1) buttons[i].Press(now);
                }
                if ((flags & (2 << (i * 2))) != 0 && (mask & bit) != 0)
                {
                    mask &= ~bit;
                    if (--buttonCounts[i] == 0) buttons[i].Release(now);
                }
            }
            if (mask != 0) mice[device] = mask;
            else mice.Remove(device);
        }

        internal void Touch(long now)
        {
            long idle = IdleFor(now);
            if (idle >= SleepStartsAt) WokeAt = now;
            if (idle >= BubbleStartsAt) BubblePoppedAt = now;
            lastInput = now;
        }

        private bool HasMouseButton() { return buttonCounts[0] + buttonCounts[1] + buttonCounts[2] > 0; }
        internal long IdleFor(long now) { return held.Count > 0 || HasMouseButton() ? 0 : now - lastInput; }
        internal bool IsAsleep(long now) { return IdleFor(now) >= BubbleStartsAt; }
        internal KeyCap Target(Hand hand) { return paws[(int)hand].Target(clock); }
        internal Point PawPoint(Hand hand, Point rest, long now) { return paws[(int)hand].Position(rest, hand, now); }
        internal KeyCap TypingTarget { get { return typingPaw.Target(clock); } }
        internal Point TypingPoint(Point rest, long now) { return typingPaw.Position(rest, TypingHand, now); }
        internal double TypingReach(long now) { return typingPaw.Reach(now); }
        internal double Reach(Hand hand, long now) { return paws[(int)hand].Reach(now); }
        internal double Depth(KeyCap key, long now) { return keys[key.Index].Depth(now); }
        internal double MouseButton(int index, long now) { return buttons[index].Depth(now); }
        internal Vector Pointer(long now) { return pointer * Math.Exp(-Math.Max(0, now - pointerAt) / 300.0); }
        internal double Scroll(long now) { return wheel * (1 - MotionPose.Smooth((now - wheelAt) / 245.0)); }
        internal double Energy(long now) { return energy * Math.Exp(-Math.Max(0, now - energyAt) / 730.0); }
        internal double Accent(long now) { return MotionPose.Sweep(now - accentAt, 0, 90, 35, 400); }

        internal double MouseWeight(long now)
        {
            double enter = MotionPose.Smooth((now - mouseStarted) / 80.0);
            double leave = HasMouseButton() ? 1 : 1 - MotionPose.Smooth((now - mouseAt - 290) / 430.0);
            return enter * leave;
        }

        private static double Clamp(double x, double range) { return Math.Max(-range, Math.Min(range, x)); }

        private struct Pressure
        {
            private long start, lift;
            private double from;
            private bool present, holding;

            internal void Press(long now)
            {
                from = Math.Min(0.45, Depth(now));
                start = now;
                lift = long.MaxValue;
                present = holding = true;
            }

            internal void Release(long now)
            {
                holding = false;
                lift = Math.Max(start + 103, now);
            }

            internal void Prune(long now)
            {
                if (present && !holding && now - lift >= 112) this = default(Pressure);
            }

            internal double Depth(long now)
            {
                if (!present) return 0;
                if (!holding && now > lift) return 1 - MotionPose.Smooth((now - lift) / 112.0);
                return from + (1 - from) * MotionPose.Smooth((now - start) / 59.0);
            }
        }
    }

    internal static class RawInput
    {
        internal const int Message = 0x00ff;
        internal const int DeviceChange = 0x00fe;
        internal const int DeviceRemoved = 2;
        private const uint ReadInput = 0x10000003;
        private const uint InputSink = 0x100;
        private const uint DeviceNotify = 0x2000;
        private const uint Remove = 1;
        private const int Break = 1;
        private const int Extended = 2;
        private const int ExtendedPause = 4;
        private const int Absolute = 1;

        [StructLayout(LayoutKind.Sequential)]
        private struct Device
        {
            internal ushort UsagePage, Usage;
            internal uint Flags;
            internal IntPtr Window;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Header
        {
            internal uint Type, Size;
            internal IntPtr Device, Parameter;
        }

        private static readonly uint HeaderSize = (uint)Marshal.SizeOf(typeof(Header));

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices(Device[] devices, uint count, uint size);

        [DllImport("user32.dll")]
        private static extern unsafe uint GetRawInputData(IntPtr input, uint command, byte* data, ref uint dataSize, uint headerSize);

        internal static void SetEnabled(IntPtr window, bool enabled)
        {
            uint flags = enabled ? InputSink | DeviceNotify : Remove;
            IntPtr target = enabled ? window : IntPtr.Zero;
            var devices = new[] {
                new Device { UsagePage = 1, Usage = 2, Flags = flags, Window = target },
                new Device { UsagePage = 1, Usage = 6, Flags = flags, Window = target }
            };
            if (!RegisterRawInputDevices(devices, (uint)devices.Length, (uint)Marshal.SizeOf(typeof(Device))))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        internal static unsafe void Read(IntPtr input, Activity activity, long now)
        {
            const int capacity = 64;
            byte* bytes = stackalloc byte[capacity];
            uint size = capacity;
            try
            {
                uint received = GetRawInputData(input, ReadInput, bytes, ref size, HeaderSize);
                if (received == uint.MaxValue || received < HeaderSize) return;
                var header = (Header*)bytes;
                byte* data = bytes + HeaderSize;
                if (header->Type == 1 && received >= HeaderSize + 16)
                {
                    // Read physical scan position and transition flags only. No virtual key or text translation.
                    DecodeKeyboard(activity, header->Device, now, *(ushort*)data, *(ushort*)(data + 2));
                }
                if (header->Type == 0 && received >= HeaderSize + 24)
                {
                    bool absolute = (*(ushort*)data & Absolute) != 0;
                    if (absolute) activity.HasAbsoluteMouse = true;
                    DecodeMouse(activity, header->Device, now, *(ushort*)(data + 4), absolute ? 0 : *(int*)(data + 12),
                        absolute ? 0 : *(int*)(data + 16), *(short*)(data + 6));
                }
            }
            finally
            {
                for (int i = 0; i < capacity; i++) bytes[i] = 0;
            }
        }

        internal static void DecodeKeyboard(Activity activity, IntPtr device, long now, int scan, int flags)
        {
            if (scan == 0 || scan >= 0x7f) return;
            bool down = (flags & Break) == 0;
            if ((flags & ExtendedPause) != 0)
            {
                if (scan == 0x45 && down) activity.PauseKey(now);
                return;
            }
            if ((flags & Extended) != 0) scan |= 0x100;
            activity.Keyboard(device, now, KeyboardDeck.Get(scan), down);
        }

        internal static void DecodeMouse(Activity activity, IntPtr device, long now, int flags, int dx, int dy, short scroll)
        {
            activity.Mouse(device, now, flags, dx, dy, (short)((flags & 0x0c00) == 0 ? 0 : scroll));
        }
    }
}

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;

namespace Meowse
{
    internal enum Hand { Left, Right, Space }

    internal sealed class KeyCap
    {
        internal readonly int Index;
        internal readonly Rect Bounds;
        internal readonly string Legend;
        internal readonly Hand Hand;
        internal readonly bool Accent;

        internal KeyCap(int index, Rect bounds, string legend, Hand hand, bool accent)
        {
            Index = index;
            Bounds = bounds;
            Legend = legend;
            Hand = hand;
            Accent = accent;
        }

        internal Point Center { get { return new Point(Bounds.X + Bounds.Width / 2, Bounds.Y + Bounds.Height / 2); } }
    }

    internal static class KeyboardDeck
    {
        private const double Unit = 11.8;
        private const double Main = 113;
        private const double Navigation = 291;
        private const double NavigationUnit = 8.4;
        private static readonly double[] Rows = { 226, 236, 247, 258, 269, 280 };
        private static readonly Dictionary<int, KeyCap> byCode = new Dictionary<int, KeyCap>();
        private static readonly List<KeyCap> caps = new List<KeyCap>();
        internal static readonly ReadOnlyCollection<KeyCap> Caps = caps.AsReadOnly();

        static KeyboardDeck()
        {
            double x = 0;
            Add(0x01, 0, Main, x, 1.12, "ESC");
            x = 1.55;
            for (int i = 0; i < 12; i++)
            {
                Add(i < 10 ? 0x3b + i : 0x57 + i - 10, 0, Main, x, 1, "F" + (i + 1));
                x += 1 + (i == 3 || i == 7 ? 0.48 : 0);
            }
            Add(0x29, 1, Main, 0, 1);
            for (int i = 0; i < 12; i++) Add(0x02 + i, 1, Main, 1 + i, 1, i < 10 ? ((i + 1) % 10).ToString() : "");
            Add(0x0e, 1, Main, 13, 2, "⌫");
            Add(0x0f, 2, Main, 0, 1.5, "TAB");
            for (int i = 0; i < 12; i++) Add(0x10 + i, 2, Main, 1.5 + i, 1, "QWERTYUIOP[]"[i].ToString());
            Add(0x2b, 2, Main, 13.5, 1.5, "\\");
            Add(0x3a, 3, Main, 0, 1.75, "CAPS");
            for (int i = 0; i < 11; i++) Add(0x1e + i, 3, Main, 1.75 + i, 1, "ASDFGHJKL;'"[i].ToString());
            Add(0x1c, 3, Main, 12.75, 2.25, "↵", true);
            Add(0x2a, 4, Main, 0, 1.3, "⇧");
            Add(0x56, 4, Main, 1.3, 0.95);
            for (int i = 0; i < 10; i++) Add(0x2c + i, 4, Main, 2.25 + i, 1, "ZXCVBNM,./"[i].ToString());
            Add(0x36, 4, Main, 12.25, 2.75, "⇧");
            Add(0x1d, 5, Main, 0, 1.25, "CTRL");
            Add(0x15b, 5, Main, 1.25, 1.25, "◇");
            Add(0x38, 5, Main, 2.5, 1.25, "ALT");
            Add(0x39, 5, Main, 3.75, 6.25, "SPACE", true, Hand.Space);
            Add(0x138, 5, Main, 10, 1.25, "ALT");
            Add(0x15c, 5, Main, 11.25, 1.25, "◇");
            Add(0x15d, 5, Main, 12.5, 1.25, "≡");
            Add(0x11d, 5, Main, 13.75, 1.25, "CTRL");

            AddNavigation(0x137, 0, 0, "PRT");
            AddNavigation(0x46, 0, 1, "SCR");
            AddNavigation(0x245, 0, 2, "Ⅱ");
            AddNavigation(0x152, 1, 0, "INS");
            AddNavigation(0x147, 1, 1, "HM");
            AddNavigation(0x149, 1, 2, "P↑");
            AddNavigation(0x153, 2, 0, "DEL");
            AddNavigation(0x14f, 2, 1, "END");
            AddNavigation(0x151, 2, 2, "P↓");
            AddNavigation(0x148, 4, 1, "↑");
            AddNavigation(0x14b, 5, 0, "←");
            AddNavigation(0x150, 5, 1, "↓");
            AddNavigation(0x14d, 5, 2, "→");
        }

        internal static KeyCap Get(int code)
        {
            KeyCap cap;
            return byCode.TryGetValue(code, out cap) ? cap : null;
        }

        private static void AddNavigation(int code, int row, int column, string legend)
        {
            Add(code, row, Navigation, column, 1, legend, unit: NavigationUnit);
        }

        private static void Add(int code, int row, double section, double position, double width,
            string legend = "", bool accent = false, Hand? hand = null, double height = 9.25, double unit = Unit)
        {
            double x = section + unit * position;
            var bounds = new Rect(x, Rows[row], width * unit - 1.38, height);
            Hand side = hand ?? (bounds.X + bounds.Width / 2 < Main + Unit * 7.5 ? Hand.Left : Hand.Right);
            var cap = new KeyCap(caps.Count, bounds, legend, side, accent);
            byCode.Add(code, cap);
            caps.Add(cap);
        }
    }
}

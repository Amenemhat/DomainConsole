Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
public static class DCLabNativeWindows {
    delegate bool Visitor(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(int thread, Visitor callback, IntPtr data);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window, StringBuilder title, int size);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr window, IntPtr target, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr dialog, int id);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, uint message, IntPtr command, IntPtr control);
    public static bool ConfirmRestart(int process, string title) {
        var dialog = Locate(process, title, false);
        var ok = dialog == IntPtr.Zero ? IntPtr.Zero : GetDlgItem(dialog, 1);
        return ok != IntPtr.Zero && PostMessage(dialog, 0x111, new IntPtr(1), ok);
    }
    [StructLayout(LayoutKind.Sequential)] struct Point { public int X, Y; }
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, uint x, uint y, uint data, UIntPtr extra);
    public static bool ClickVisible(IntPtr window, int x, int y) {
        SetForegroundWindow(window);
        var point = new Point { X = x, Y = y };
        if (GetAncestor(WindowFromPoint(point), 2) != window || !SetCursorPos(x, y)) return false;
        mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero);
        mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero);
        return true;
    }
    // Crop of the live button label in the English runner's Russian WPF window at 100% DPI.
    // Match only the dark glyphs, so the click remains valid when the adjacent button appears or moves.
    static readonly string[] ResumeLabel = new[] {
        ".#######....................................................................................................................................................",
        ".#.....#....................................................................................................................................................",
        ".#.....#....###....###.....###....###.....###..#......#..#...#..####..#..........###..#..##..###...#...#..#.......####...###........#..#...#....##..........",
        ".#.....#...#...#..#...#......#...#...#......#...#....#...#...#........#.........#.....#.........#..#...#..#...#...#...#.....#.......#..#...#......#.........",
        ".#.....#.......#.............#..............#....####....#............#...............###.......#..#...#..#..#....#.................#..#......#.............",
        ".#.....#...............#.....#..............#.....###....#.#..........####............##.....####..#...#..#.......####....###...#####..#.#....#####.........",
        ".#.....#.......#..........#..#...........#..#....#.......#............#...............#.#...#...#...####..#.#.....#...#.............#..#......#.............",
        ".#.....#...#...#..#...#......#...#...#...#..#...#....#...##...........#.........#.....#..#..#...#......#..##......#...#.#...#.......#..##............#......",
        ".#.....#...####....###...######...###...#...#..#......#..#............####.......###..#...#..####......#..#.......####...####.......#..#.......####..#......",
    };
    // The restart label is sampled from the live WPF renderer at 100% DPI.
    static readonly string[] RestartLabel = new[] {
        ".#######..................................................................................................................##...............###....#.######...###..............",
        ".#.....#.................................................................................................................#....................#...#....#....#.................",
        ".#.....#....##...#.###....###..####...###...#####..#.......###.#####.#...#..#####.#..........###....###.#....###......#....##...#.................#....#......................",
        ".#.....#......#..##......#...............#..#......#...#..#......#...#...#....#...#.........#.........#.........#....#...#...#..#...#.........#...#....#....#.................",
        ".#.....#..#......#....#......#...........#..#..........#.........#...#..#.....#...#.........#......#..#..#..#....####...............#......###....#....#.....##...............",
        ".#.....#..#####..#....#..#####..##....####..#.......#............#...#........#...####.............#..#..#..#.....###.........#..#................#....#.......#..............",
        ".#.....#..#......#....#..............#...#..#.........#..........#...#........#...#...#.....#......#..#..........#.......#.........#...........#..#....#........#.............",
        ".#.....#.........#...#...#...........#...#..#........#....#......#...##.......#...#...#.....#.........#...##....#....#...#...#....#...............#....#........#.....#..#....",
        ".#.....#...####..####.....###..####...####..#........#.....###...#...#........#...####.......###.##...#........#......#...###.....#........####...#....#....####......#..#....",
    };
    public static bool ClickResumeLabel(IntPtr window, int left, int top, int width, int height) {
        return ClickLabel(window, left, top, width, height, ResumeLabel);
    }
    public static bool ClickRestartLabel(IntPtr window, int left, int top, int width, int height) {
        return ClickLabel(window, left, top, width, height, RestartLabel);
    }
    static bool ClickLabel(IntPtr window, int left, int top, int width, int height, string[] label) {
        using (var bitmap = new Bitmap(width, height)) {
            using (var graphics = Graphics.FromImage(bitmap)) {
                var dc = graphics.GetHdc();
                try { if (!PrintWindow(window, dc, 2)) return false; }
                finally { graphics.ReleaseHdc(dc); }
            }
            int right = (int)(width * 0.74), bottom = Math.Min(height - 1, (int)(height * 0.89));
            int startX = (int)(width * 0.23), startY = (int)(height * 0.30);
            var dark = new bool[right, bottom];
            for (int y = startY; y < bottom; y++) {
                for (int x = startX; x < right; x++) {
                    var pixel = bitmap.GetPixel(x, y);
                    dark[x, y] = pixel.R < 170 && pixel.G < 170 && pixel.B < 170;
                }
            }
            var hits = new List<Point>();
            int labelWidth = label[0].Length;
            for (int y = startY; y + label.Length <= bottom; y++) {
                for (int x = startX; x + labelWidth <= right; x++) {
                    if (!dark[x+1, y] || !dark[x+2, y] || !dark[x+3, y] || !dark[x+4, y]) continue;
                    int missing = 0, extra = 0;
                    for (int row = 0; row < label.Length && missing <= 42 && extra <= 60; row++) {
                        for (int col = 0; col < labelWidth; col++) {
                            bool seen = dark[x+col, y+row];
                            if (label[row][col] == '#') { if (!seen) missing++; }
                            else if (seen) extra++;
                        }
                    }
                    if (missing <= 42 && extra <= 60) hits.Add(new Point { X = x, Y = y });
                }
            }
            return hits.Count == 1 && ClickVisible(window, left + hits[0].X + labelWidth/2, top + hits[0].Y + 4);
        }
    }
    public static IntPtr Locate(int process, string title, bool prefix) {
        var match=IntPtr.Zero;
        foreach(ProcessThread thread in Process.GetProcessById(process).Threads) {
            EnumThreadWindows(thread.Id,delegate(IntPtr h,IntPtr unused) {
                var text=new StringBuilder(600); GetWindowText(h,text,text.Capacity);
                bool same=prefix?text.ToString().StartsWith(title,StringComparison.OrdinalIgnoreCase):text.ToString().Equals(title,StringComparison.OrdinalIgnoreCase);
                if(same){match=h;return false;}
                return true;
            },IntPtr.Zero);
            if(match!=IntPtr.Zero)break;
        }
        return match;
    }
    public static string Inventory(int process) {
        var names=new List<string>();
        foreach(ProcessThread thread in Process.GetProcessById(process).Threads) {
            EnumThreadWindows(thread.Id,delegate(IntPtr h,IntPtr unused){
                var text=new StringBuilder(600);var name=new StringBuilder(120);
                GetWindowText(h,text,text.Capacity);GetClassName(h,name,name.Capacity);
                names.Add(name.ToString()+"["+text.ToString()+"]");return true;
            },IntPtr.Zero);
        }
        return string.Join(", ",names);
    }
}
'@ -ReferencedAssemblies System.Drawing
function Application-Window($title,[bool]$prefix=$false){
 $process.Refresh()
 if($process.HasExited){throw "Application process exited with code $($process.ExitCode)"}
 $handle=[DCLabNativeWindows]::Locate($process.Id,$title,$prefix)
 if($handle -ne [IntPtr]::Zero){return [Windows.Automation.AutomationElement]::FromHandle($handle)}
}

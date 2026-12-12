using System;
using System.Runtime.InteropServices;

namespace SmoothFlow {
// Display queries run on the policy thread, away from input and animation.
internal sealed class DisplayTiming {
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct MonitorInfo {
        internal int Size;
        internal int Left,Top,Right,Bottom,WorkLeft,WorkTop,WorkRight,WorkBottom,Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=32)] internal string Device;
    }

    // Only these fields of the fixed Windows DEVMODEW layout are needed.
    [StructLayout(LayoutKind.Explicit, Size=220)]
    struct DisplayMode {
        [FieldOffset(68)] internal ushort Size;
        [FieldOffset(184)] internal int Frequency;
    }

    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromPoint(Native.Point point,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern bool EnumDisplaySettings(string device,int mode,ref DisplayMode settings);

    IntPtr previous;
    long nextCheck;
    internal int Frequency {get;private set;}

    internal void Update(Native.Point point,long now) {
        IntPtr monitor=MonitorFromPoint(point,2);
        if(monitor==previous && now<nextCheck)return;
        previous=monitor;
        nextCheck=now+3000;
        MonitorInfo info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};
        DisplayMode mode=new DisplayMode{Size=(ushort)Marshal.SizeOf(typeof(DisplayMode))};
        Frequency=GetMonitorInfo(monitor,ref info) && EnumDisplaySettings(info.Device,-1,ref mode)
            ?mode.Frequency:0;
    }

    internal static int OutputRate(int hz) {
        if(hz<48 || hz>500)return 240;
        // At least two samples per frame through 180 Hz. Higher-refresh
        // displays use a single sample to bound timer and input overhead.
        if(hz>180)return hz;
        int samples=Math.Max(2,(int)Math.Round(240.0/hz));
        return hz*samples;
    }
}
}

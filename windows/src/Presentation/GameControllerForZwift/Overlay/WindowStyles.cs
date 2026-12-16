using System.Runtime.InteropServices;

namespace GameControllerForZwift.UI.WPF.Overlay
{
    /// <summary>The window styles the mini overlay needs, which WPF has no property for (SCR-OVL-007).</summary>
    public static class WindowStyles
    {
        /// <summary>
        /// Makes a window that a click never activates, so it never takes the keyboard or the pointer from the game
        /// (SCR-OVL-007). It also keeps the window out of Alt+Tab. Returns true when the window has the style afterwards.
        /// </summary>
        public static bool MakeNonActivating(IntPtr window)
        {
            int style = NativeMethods.GetWindowLong(window, NativeMethods.GwlExStyle);
            _ = NativeMethods.SetWindowLong(window, NativeMethods.GwlExStyle, style | NativeMethods.WsExNoActivate | NativeMethods.WsExToolWindow);
            return IsNonActivating(window);
        }

        /// <summary>True when a click on the window does not activate it.</summary>
        public static bool IsNonActivating(IntPtr window) =>
            (NativeMethods.GetWindowLong(window, NativeMethods.GwlExStyle) & NativeMethods.WsExNoActivate) != 0;

        private static class NativeMethods
        {
            internal const int GwlExStyle = -20;
            internal const int WsExNoActivate = 0x08000000;
            internal const int WsExToolWindow = 0x00000080;

            // Two calls with int and pointer-sized arguments, so a marshalling generator adds nothing.
#pragma warning disable SYSLIB1054
            [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
            internal static extern int GetWindowLong(IntPtr hWnd, int nIndex);

            [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
            [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
            internal static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
#pragma warning restore SYSLIB1054
        }
    }
}

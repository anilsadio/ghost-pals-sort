using System;

namespace GhostPalsSort.Logic.Session
{
    [Flags]
    public enum InputBlockReason
    {
        None = 0,
        Popup = 1,
        Refit = 2,
        WinPresenting = 4,
        Settings = 8,
        Unlock = 16
    }
}

# Start at sign-in

!!! tldr "TL;DR"
    The installer can start the app when you sign in to Windows. It writes one registry value under your user, which needs no administrator rights. The app then opens minimized to the taskbar. If you start it again, the window that is already running comes back instead of a second copy.

## The Run key

Windows starts every program listed under this registry key when the user signs in:

```text
HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run
```

Each value is a name and a command line. Game Controller for Zwift uses a value named `GameControllerForZwift`:

```text
"C:\Users\<you>\AppData\Local\Programs\Game Controller for Zwift\GameControllerForZwift.exe" --minimized
```

The installer's **Start Game Controller for Zwift when I sign in to Windows** task writes it. An unchecked task leaves an existing value alone, and an upgrade keeps the task checked when the value exists. The uninstaller deletes it. See the [installer spec](../spec/features/installer.md).

To stop the app from starting at sign-in without uninstalling it, open **Settings > Apps > Startup** in Windows and turn off **Game Controller for Zwift**.

## Minimized

`--minimized` tells the app to open with its window on the taskbar. Everything else starts as usual: the app reads your controller and announces itself to Zwift, so it is ready when you open Zwift.

## One copy at a time

A second copy of the app would announce a second Voltage Gamepad to Zwift and listen on another port. So the first copy holds a named mutex for your user in this Windows session. A copy that starts later finds the mutex taken, sets a named event that the first copy waits on, and ends. The first copy then brings its window back.

```csharp
// SingleInstance.cs
var activate = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\" + name + "-activate");
var mutex = new Mutex(initiallyOwned: true, @"Local\" + name, out bool createdNew);
if (createdNew)
{
    return new SingleInstance(mutex, activate);
}

activate.Set();
```

The name holds your Windows security ID, and `Local\` keeps it inside your session. Another user on the same PC runs a copy of their own.

## Why not a service

A Windows service runs in a separate session with no desktop, so it could not show the app's window. A Run entry starts the app in your own session, like any program you open.

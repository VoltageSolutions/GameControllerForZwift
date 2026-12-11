# Install and first run

!!! tldr "TL;DR"
    Download `GameControllerForZwift-<version>-win-x64-setup.exe` from the newest release and run it. It installs for you only, with no administrator prompt and nothing else to install. Allow the app on private networks when Windows Firewall asks, then connect your controller. If you would rather not install anything, take the standalone zip instead.

This page gets the app running on your Windows computer. It takes about five minutes.

## 1. Download the app

Go to the [Releases page on GitHub](https://github.com/VoltageSolutions/GameControllerForZwift/releases) and open the newest release. Pick one download:

| Download | What it is | What you need |
|---|---|---|
| `GameControllerForZwift-<version>-win-x64-setup.exe` | The installer. **I recommend this one.** | Nothing else. |
| `GameControllerForZwift-<version>-win-x64-standalone.zip` | The app in a zip, to run from any folder. | Nothing else. |
| `GameControllerForZwift-<version>-win-x64.zip` | A smaller zip. | The .NET 10 Desktop Runtime. If this is missing, Windows tells you when you start the app and offers to download it for you. |

Each release also has a `SHA256SUMS.txt` file. You can use it to check that your download is complete and unchanged.

### Windows on ARM

If your PC has an ARM processor (for example a Snapdragon laptop), the x64 release runs on it through the built-in x64 emulation of Windows 11. CI starts every build on a Windows 11 ARM machine to check this. The installer and the standalone zip need nothing extra. The smaller zip needs the x64 version of the .NET 10 Desktop Runtime, which you can get from the [official .NET download page](https://dotnet.microsoft.com/download/dotnet/10.0). I suggest the **x64** runtime installer, not the Arm64 one. I do not offer a native Arm64 build yet.

## 2. Install and start

1. Run `GameControllerForZwift-<version>-win-x64-setup.exe`.
2. Read the license and click **Next**.
3. Keep the suggested folder, or pick another one.
4. Choose the extras you want. Both are off unless you turn them on:
    - **Start Game Controller for Zwift when I sign in to Windows** starts the app minimized to the taskbar, so it is ready when you open Zwift. See [Start at sign-in](../how-it-works/start-at-sign-in.md).
    - **Create a desktop shortcut**.
5. Click **Install**, then **Finish** with **Launch Game Controller for Zwift** checked.

The app is in the Start menu from now on. Only one copy runs at a time: if it is already open, starting it again brings back the window you have.

To update, run the installer of a newer release. It closes the app, keeps your saved mappings and settings, and remembers whether the app starts at sign-in. To remove the app, open **Settings > Apps > Installed apps** in Windows and uninstall **Game Controller for Zwift**. The uninstaller asks whether to remove your saved mappings, settings, and logs as well, and keeps them unless you say yes.

### Or use a zip

1. Right-click the zip file and choose **Extract All**.
2. Open the extracted folder and run `GameControllerForZwift.exe`.

### If Windows SmartScreen stops the app

The installer and the app are not digitally signed yet, so Microsoft Defender SmartScreen may show a warning the first time. Click **More info**, then **Run anyway**.

### Allow the app through Windows Firewall

The first time the app runs, Windows Firewall asks whether the app may use the network. Allow it on **private networks** (your home network). Zwift finds the app over your local network, so this step matters. Windows asks again when the app runs from a new folder, for example the first time after you install it in place of a zip.

!!! note "Why the app needs the network"
    Zwift discovers controllers on your network and then talks to them over a normal network connection. The app listens on TCP port 36866 (or the next free port up to 36876) and announces itself with mDNS on UDP port 5353. You do not need to open anything on your router.

## 3. Connect your game controller

1. Connect your controller to Windows with a USB cable or Bluetooth.
2. In the app, choose your controller from the list. The list updates by itself within about half a second when you connect or disconnect a controller. If you have only one controller, the app selects it for you.
3. Press some buttons. The matching row in the app lights up while you press it.

The app uses one controller at a time. If you connect left and right Nintendo Joy-Cons to your computer, the app will count them as a single controller.

## Next step

Your app is ready. Now [pair it with Zwift](pair-with-zwift.md).

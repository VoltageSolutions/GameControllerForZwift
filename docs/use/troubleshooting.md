# Troubleshooting

!!! tldr "TL;DR"
    If Zwift cannot see Voltage Gamepad, check that the app is running, that both devices share the same local network, and that Windows Firewall allows the app on private networks. For anything else, share the newest log file. **Help and feedback** opens the folder for you.

Most problems come down to Zwift not being able to see the app on the network. Work through the checks below in order.

## Zwift does not list Voltage Gamepad

1. **Is the app running?** Zwift only sees Voltage Gamepad while Game Controller for Zwift is open.
2. **Same network?** If Zwift runs on another device, that device and your Windows PC must be on the same local network. Guest Wi-Fi networks and some mesh or "client isolation" settings keep devices apart. A VPN on either device can do the same.
3. **Firewall allowed?** Windows Firewall must allow the app on **private networks**. If you clicked Cancel on the first-run prompt, open **Windows Security**, then **Firewall & network protection**, then **Allow an app through firewall**, and tick **Private** for Game Controller for Zwift.
4. **Private network profile?** Windows treats a network marked as **Public** more strictly. In Windows settings, open your Wi-Fi or Ethernet connection and set the network profile to **Private** if this is your home network.
5. **Reopen the pairing screen.** Close Zwift's pairing screen and open it again. Zwift searches for devices again when it opens.
6. **Only one copy.** Run only one copy of the app at a time.

!!! tip "Pair in the right order"
    Choose Voltage Gamepad as the **Power Source** first so that Zwift fills it in under **Controls**. Then switch Power Source back to your trainer. See [Pair with Zwift](pair-with-zwift.md).

## Zwift lost the connection

- Check that the app is still open and your PC has not gone to sleep.
- Open Zwift's pairing screen. If Voltage Gamepad shows as disconnected, select it again under **Controls**.
- If you restarted the app while Zwift was running and Zwift does not reconnect, restart Zwift as well.

When the app closes normally, it tells the network that Voltage Gamepad is leaving, so Zwift drops it straight away instead of waiting.

## A button does nothing in Zwift

- Check the mapping on the **Buttons** tab. When you press a button, its row lights up. If nothing lights up, the app is not seeing that input. Check that the right controller is selected on the **Connections** tab. If your controller is not in the list, disconnect it and connect it again. The list updates by itself.
- Check that the input is not set to **No action**.
- Remember that mappings go back to the defaults each time the app starts.

## Find and share the log file

The app writes one log file per day. It is in the `logs` folder of the app's data folder, whether you installed the app or unpacked a zip:

```text
%LOCALAPPDATA%\GameControllerForZwift\logs\gcfz-YYYYMMDD.log
```

I can open that folder from **Help and feedback**: I click the **...** menu, then **Help and feedback**, then **Open log folder**.

The file name holds the date, for example `gcfz-20260314.log`. The newest file is the one you want. The app deletes files older than 14 days.

If I ask for more detail, I turn on **Detailed logs** on the same screen, repeat the problem, and then share the log.

To share it:

1. Close the app so the log is complete.
2. Open an issue on the [Issues page](https://github.com/VoltageSolutions/GameControllerForZwift/issues) and describe what you did and what happened.
3. Attach the log file to the issue.

!!! note "What is in the log"
    The log records when controllers and Zwift connect, and any errors. With **Detailed logs** on, it also records each button press and what the app sends to Zwift. The app hides network addresses, MAC addresses, and your Windows user name. Have a quick look before you share it publicly, and remove anything you would rather keep private.

The app also writes warnings and errors to the Windows Event Log, if Windows lets it create the event source without administrator rights (under **Windows Logs**, then **Application**).

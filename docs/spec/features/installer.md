---
id: SPEC-INST
title: Installer
target: Windows v0.6.0
last-updated: 2026-12-14
---

# Installer

!!! tldr "TL;DR"
    The installer is a setup wizard for the current user, built with [Inno Setup](https://jrsoftware.org/isinfo.php) from `windows/installer/GameControllerForZwift.iss`. It needs no administrator rights and no .NET runtime. It can start the app when you sign in to Windows, minimized to the taskbar. Only one copy of the app runs at a time. The zip files stay available beside the installer.

## How to read this spec

Every rule has a stable ID (`INST-001` and up), so tests, issues, and other specs can point to it. **must**, **should**, and **may** mean the same as in the [saved configurations spec](saved-configurations.md#how-to-read-this-spec).

## Terms

- **Program folder:** where the installer puts the app. By default `%LOCALAPPDATA%\Programs\Game Controller for Zwift`.
- **Data folder:** `%LOCALAPPDATA%\GameControllerForZwift`. It holds saved mappings (`Profiles`), `settings.json`, and the logs (`logs`). The app writes it, not the installer.
- **Startup entry:** the value `GameControllerForZwift` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Windows starts the command it holds when you sign in. See [Start at sign-in](../../how-it-works/start-at-sign-in.md).

## Builds

| Rule | ID |
|---|---|
| A release must carry `GameControllerForZwift-<version>-win-x64-setup.exe`, listed in `SHA256SUMS.txt`. | INST-001 |
| Every pull request build must upload the installer as an artifact named after the file, with the version label `<version>-pr<number>-<short sha>`, and must install, upgrade, and uninstall it (`windows/tests/installer/installer-smoke.ps1`). | INST-002 |
| The installer must hold the self-contained publish output: `GameControllerForZwift.exe` and the files next to it, without symbol files. | INST-003 |
| The installer must install on x64 Windows and on Windows on Arm, where the app runs through x64 emulation. | INST-004 |
| The installer is not signed yet. | INST-005 |

## Install

| Rule | ID |
|---|---|
| The installer must not ask for administrator rights, and must install for the current user only. | INST-010 |
| The default folder must be `%LOCALAPPDATA%\Programs\Game Controller for Zwift`, Windows' folder for per-user programs. The app must keep its data, logs included, in the data folder and never in the program folder. An upgrade must reuse the folder of the earlier install. | INST-011 |
| The wizard must show, in order, the license, the folder, the tasks, and a finish page with **Launch Game Controller for Zwift**. The license page must have no accept or decline choice. It must say that installing accepts the terms, and offer **Next**. | INST-012 |
| The tasks must be **Start Game Controller for Zwift when I sign in to Windows** and **Create a desktop shortcut**, both off by default. The startup task must be on when the earlier install had a startup entry. | INST-013 |
| The installer must add a Start menu entry for the app. | INST-014 |
| The installer must run on Windows 10 version 1809 and later, and on Windows 11. | INST-015 |
| An install over a running app must close it first: ask every running copy to close its window, wait up to 8 seconds, and end the copies still running from the program folder. | INST-016 |
| An upgrade must remove libraries (`*.dll`) in the program folder that the new version does not have. | INST-017 |
| The startup task must write the startup entry as the quoted path of the installed `GameControllerForZwift.exe`, followed by `--minimized`. An unchecked task must leave an existing entry as it is. | INST-018 |
| The installer must register an uninstall entry in **Apps & features** named `Game Controller for Zwift`, with the version, publisher, and links in their own fields, not in the name. An installer with the same `AppId` must upgrade that install in place, whether it is a preview or a release build. | INST-019 |

## Earlier installs

| Rule | ID |
|---|---|
| When an earlier install exists, the installer must compare versions on major, minor, and patch only. Build labels such as `-pr42-f3ec319` must not count. | INST-020 |
| The first wizard page must say which of three things Setup is about to do: upgrade to a newer version, overwrite the same release, or replace a newer version with an older one. The text must name both full versions. | INST-021 |
| Before replacing a newer version with an older one, the installer must ask for confirmation, with **No** as the default. A silent install must stop unless it gets `/ALLOWDOWNGRADE`. | INST-022 |
| A version the installer cannot read must not stop the install or show a message. | INST-023 |
| The license page must show the license formatted, with headings, bold, italics, and links, not the Markdown marks of `LICENSE.md`. | INST-024 |
| The version in the uninstall entry must be the app's version, for example `0.6.0`, without the build label of a preview build. The label stays in the installer's file name. | INST-025 |

## Uninstall

| Rule | ID |
|---|---|
| The uninstaller must close the app the way INST-016 describes, then remove the program files, the shortcuts, and the uninstall entry. It must remove only files the installer put there, so a folder the user chose that holds other files keeps them. | INST-030 |
| The uninstaller must delete the startup entry. | INST-031 |
| The uninstaller must keep the data folder unless the user chooses to remove it. The prompt must name saved mappings, settings, and logs, and must default to keeping them. | INST-032 |
| A silent uninstall must keep the data folder unless it gets `/PURGEDATA`. | INST-033 |

## Starting the app

These rules belong to the app. The installer relies on them.

| Rule | ID |
|---|---|
| Started with `--minimized`, the app must open with its window minimized to the taskbar. It must connect to Zwift as it does when it opens normally. Other arguments must be ignored. | INST-040 |
| Only one copy of the app must run for each user in a Windows session. A second start must bring the window of the running copy back, restored if it was minimized, and then end. | INST-041 |

*Example: the app starts minimized when you sign in. Later you open it from the Start menu. The window that was waiting on the taskbar comes back, and no second Voltage Gamepad shows up in Zwift.*

??? note "Edge cases"
    - A copy running from an unpacked zip is asked to close during an install, but it is not ended if it stays open. Its files are not in the way.
    - The installer cannot add a Windows Firewall rule without administrator rights. Windows asks about the network the first time the installed app runs, also when the app ran before from a zip in another folder.
    - If the app is already running when you finish the wizard with **Launch Game Controller for Zwift** checked, the running window comes back (INST-041).

## Command line

The installer takes the standard Inno Setup switches. The ones that matter:

| Switch | Effect |
|---|---|
| `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` | Installs without any window or prompt. |
| `/DIR="<folder>"` | Installs into that folder. |
| `/TASKS="startup,desktopicon"` | Selects tasks. |
| `/LOG="<file>"` | Writes a log of the install. |
| `/PURGEDATA` | To the uninstaller: also removes the data folder. |
| `/ALLOWDOWNGRADE` | Lets a silent install replace a newer version with an older one. |

## Text

The wizard is English only. Its strings are in the `[CustomMessages]` section of the script, so they can be translated there later (see [Localization](../ux/localization.md)).

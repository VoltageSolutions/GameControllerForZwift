---
id: SPEC-LOG
title: Logging
target: Windows v0.7.0
last-updated: 2026-12-15
---

# Logging

!!! tldr "TL;DR"
    The app writes one log file per day in the logs folder of its data folder. It logs Information and above by default, and **Detailed logs** on the Help and feedback screen adds Debug for the app's own code. Old files are deleted at startup. Private details such as network addresses and your Windows user name are masked before a line is written. Logging never slows the app down and never stops it.

## How to read this spec

Every rule has a stable ID (`LOG-001` and up), so tests, issues, and other specs can point to it. **must**, **should**, and **may** mean the same as in the [saved configurations spec](saved-configurations.md#how-to-read-this-spec).

## Terms

- **Logs folder:** `logs` in the data folder (`%LOCALAPPDATA%\GameControllerForZwift\logs`). The [installer](installer.md) keeps it when you uninstall, unless you choose to remove your data.
- **App category:** a log category that is `GameControllerForZwift` or starts with `GameControllerForZwift.`. Categories from .NET and other libraries are not app categories.

## One place and one naming scheme

| Rule | ID |
|---|---|
| One extension method on the logging builder must configure every log provider. No other code may add a provider. | LOG-001 |
| Each category must be the full type name of the class that logs, which is what `ILogger<T>` gives. | LOG-002 |

## Levels

| Rule | ID |
|---|---|
| By default, every category must log Information and above. Debug and Trace must not reach any provider. | LOG-003 |
| With **Detailed logs** on, app categories must also log Debug. Other categories must stay at Information and above. | LOG-004 |
| **Detailed logs** must be off by default, must apply right away without a restart, and must be kept in `settings.json` between runs. | LOG-005 |
| The Help and feedback screen must offer **Detailed logs** next to **Open log folder** (see [Help and feedback](../screens/help.md)). | LOG-006 |

## Files

| Rule | ID |
|---|---|
| The app must write one file per day, named `gcfz-YYYYMMDD.log` after the local date of the entry, in the logs folder. | LOG-010 |
| Each entry must have a local timestamp, a level, the category, and the message, then the exception on the lines after it. | LOG-011 |
| At startup, the app must delete log files whose last write is more than 14 days old. | LOG-012 |
| At startup, after that, the app must delete the oldest log files first until the folder holds 20 MB or less. | LOG-013 |
| Writing must never block the thread that logs and must never throw. A line that cannot be written must be dropped without a message. | LOG-014 |
| The app must write the log in the background and must flush what is waiting when it closes. | LOG-015 |

## Windows Event Log

| Rule | ID |
|---|---|
| The Event Log must get Warning, Error, and Critical entries only. | LOG-020 |
| Entries must use the event source `GameControllerForZwift` in the Application log. | LOG-021 |
| If the source does not exist and cannot be created without administrator rights, the app must skip the Event Log without a message. | LOG-022 |

## Privacy

People attach logs to bug reports, so a line must not hold private details.

| Rule | ID |
|---|---|
| Before a line reaches the file or the Event Log, the app must mask IPv4 addresses as `<ip>`, IPv6 addresses as `<ip>`, and MAC addresses as `<mac>`. | LOG-030 |
| The app must replace your user profile folder with `%USERPROFILE%`, and must replace the profile folder of any other user the same way. It must mask your Windows user name as `<user>`. | LOG-031 |
| The app must not log the address of Zwift or of any other device on the network, or a controller's serial number. It logs the number of the Zwift session instead. | LOG-032 |

## What is logged

| Rule | ID |
|---|---|
| At startup, the app must log its version, the Windows version, and the .NET runtime. | LOG-040 |
| By default, the app must log when a controller connects or disconnects, with the controller's display name. | LOG-041 |
| By default, the app must log when Zwift connects or disconnects, and each error. | LOG-042 |
| The app must log each button press, each protocol message, and each device removal check only with **Detailed logs** on. | LOG-043 |

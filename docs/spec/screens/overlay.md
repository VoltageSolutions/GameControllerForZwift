---
id: SPEC-SCR-OVL
title: Mini overlay
last-updated: 2026-12-16
---

# Mini overlay

!!! tldr "TL;DR"
    The mini overlay is a small always-on-top window that shows your last button press and, only when something needs you, a short problem in words. It sits over a full-screen Zwift and never takes focus or input from it. You open it from the More menu or the Ride screen, drag it where you like, and it fades when you stop pressing.

In the rules, "must", "should", and "may" have the meaning given in [how to read a spec](../index.md).

```mermaid
flowchart TD
    A["Main window"] -->|"More menu or Ride:<br/>Mini overlay"| O["Mini overlay<br/>(main window minimized)"]
    O -->|"Close"| A
    O -->|"No press for 5 seconds,<br/>and no problem"| F["Faded overlay"]
    F -->|"A press or a problem"| O
```

## The overlay

**What it is for:** a glance from the saddle while Zwift fills the screen. You see that Zwift got your press, and you hear about a connection problem without leaving the game.

**Content:** the last press as an accent key chip with the controller's own short name, such as "RB", beside the function's name, such as "Shift up" (`OverlayLastPressStatus`). Before the first press it says "Nothing yet". Under it, only while something needs you, a status dot in `err` and words: "Controller disconnected" or "Zwift can't see your controller" (`OverlayStatus`). A close button sits at the right (`OverlayCloseButton`).

*Example: the key chip "RB" and "Shift up". When Zwift loses the controller, a line appears under them: a red dot and "Zwift can't see your controller".*

| Rule | ID |
|---|---|
| The overlay must be one small borderless window with no title bar and no taskbar button. It must be 320 wide and at least 120 tall at 100% scaling, taken from the size tokens in [Visual system](../ux/visual-system.md#component-sizes). | SCR-OVL-001 |
| A function name too long for one line must wrap onto a second line, and the overlay must grow taller to fit it, keeping its width and its top edge. A status line that is too long wraps the same way. Text must never be cut off. | SCR-OVL-026 |
| The overlay must show the last press as an accent key chip with the short name of the input, beside the function's name. Before a press it must say "Nothing yet" and show no chip. A press of an input with no function must not change it. | SCR-OVL-002 |
| The overlay must name inputs with the selected controller's own names, the same as the riding view (SCR-RIDE-046, SCR-RIDE-047). | SCR-OVL-003 |
| The overlay must show a status line only while the controller is disconnected or Zwift cannot see the controller, with an `err` dot and words. When both are true it must say the controller is disconnected. With no problem it must show no status line. The words must come from the riding view's problem messages (SCR-RIDE-045). | SCR-OVL-004 |
| The overlay must follow the ride and change nothing about it. It must not start, end, or count a ride, and it must not read or send controller input of its own. | SCR-OVL-005 |
| The overlay must stay in front of other windows, including a borderless full-screen Zwift. | SCR-OVL-006 |
| The overlay must never take focus. It must show without activating, and a click on it must not activate it, so Zwift keeps the keyboard and the pointer. On Windows the window carries the no-activate style (`WS_EX_NOACTIVATE`). | SCR-OVL-007 |

??? note "Edge cases"
    - A borderless full-screen Zwift is a normal window, so the overlay shows over it. A full-screen exclusive mode may hide any window, and the overlay cannot change that.
    - Click-through and resizing are not part of the overlay. A click lands on the overlay, and its size is fixed.

## Opening and closing

| Rule | ID |
|---|---|
| The More menu must list **Mini overlay** after Support this project and before the Debug-only style gallery. It must open the overlay and not a pushed screen. | SCR-OVL-008 |
| The Ride screen must offer **Open mini overlay** on Home and in the riding view. | SCR-OVL-009 |
| While the overlay shows, the main window must be minimized. Opening the overlay while it already shows must do nothing. | SCR-OVL-010 |
| Closing the overlay with its close button must bring the main window back. | SCR-OVL-011 |

## Position

| Rule | ID |
|---|---|
| You must be able to drag the overlay by its body. The app must save its position in `settings.json` when the drag ends, and open the overlay there next time. | SCR-OVL-012 |
| Without a saved position the overlay must open at the top right of the main screen's work area, the screen margin from each edge (`Size.Overlay.Margin`). | SCR-OVL-013 |
| The overlay must always be fully on a visible screen. When the saved position is outside every screen, for example after a screen is unplugged, the app must move it to the nearest position that is. | SCR-OVL-014 |

## Fading

| Rule | ID |
|---|---|
| After 5 seconds with no press and no problem, the overlay must fade to the faded opacity (`Opacity.Overlay.Faded`). | SCR-OVL-015 |
| The overlay must return to full opacity on the next press and when a problem appears. While a problem shows it must not fade. | SCR-OVL-016 |

## Look

| Rule | ID |
|---|---|
| The overlay must follow the app's theme, light or dark. It must be built from tokens and the shared components, with no raw values (UX-S-012). | SCR-OVL-017 |
| The overlay must have no shadow in either theme. It must stand apart from the game by its `surface` color and its rounded corners. | SCR-OVL-018 |

## Accessibility

| Rule | ID |
|---|---|
| The overlay window must have the name "Mini overlay". | SCR-OVL-019 |
| The last press must have a name that says the function and the input, such as "Shift up, Right bumper". | SCR-OVL-020 |
| The status line must be a live region that announces changes politely. | SCR-OVL-021 |
| The close button must have the name "Close mini overlay". | SCR-OVL-022 |

## Accessibility IDs

| ID | Where |
|---|---|
| `OverlayWindow`, `OverlayLastPress`, `OverlayLastPressStatus`, `OverlayStatus`, `OverlayCloseButton` | The overlay |
| `MenuOverlayItem` | The More menu item that opens the overlay |
| `RideOverlayButton`, `RideRidingOverlayButton` | The Ride screen, on Home and in the riding view |

## Quoted strings

| Key | English text | Rule |
|---|---|---|
| `OverlayName` | Mini overlay | SCR-OVL-019 |
| `OverlayCloseName` | Close mini overlay | SCR-OVL-022 |
| `RideNoPress` | Nothing yet | SCR-OVL-002 |
| `RideChipControllerGone` | Controller disconnected | SCR-OVL-004 |
| `RideChipZwiftLost` | Zwift can't see your controller | SCR-OVL-004 |
| `MenuOverlay` | Mini overlay | SCR-OVL-008 |
| `RideOpenOverlay` | Open mini overlay | SCR-OVL-009 |

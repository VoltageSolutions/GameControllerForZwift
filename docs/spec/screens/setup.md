---
id: SPEC-SCR-SETUP
title: Setup screens
last-updated: 2026-12-13
---

# Setup screens

!!! tldr "TL;DR"
    First run opens on a Welcome screen, then walks you through six short screens: connect a controller, choose one if there are several, pair a Bluetooth controller or plug one in if needed, allow the Windows network permission, pair with Zwift, and try a shift. A two-step indicator shows where you are, except on Welcome. First run has no tab bar. The one main action on each screen moves you forward, and you can skip the shift test. The app starts its network side only after you have seen the permission screen. Pairing with Zwift shows live progress where the app can tell.

In the rules, "must", "should", and "may" have the meaning given in [how to read a spec](../index.md).

```mermaid
flowchart TD
    W["Welcome"] --> A
    A["Connect controller"] --> B{"More than one<br/>controller?"}
    B -- Yes --> C["Choose controller"]
    B -- No --> D
    C --> D["Windows network permission<br/>(desktop only)"]
    D --> E["Pair with Zwift"]
    E --> F["Try a shift"]
    F -- "Yes, it shifted" --> G["Ride"]
    F -- "Not yet" --> H["Shift didn't work checks"]
    H --> F
    A -. "Pair a new Bluetooth controller" .-> P["Pair Bluetooth"]
    P --> A
```

## First run as a whole

**What it is for:** say where you are, get you in and out of setup, and keep the network quiet until you know why Windows asks about it.

A two-step indicator sits at the top of every first-run screen except Welcome: **1 Controller** and **2 Zwift**. Connect, Choose, and Pair Bluetooth are step 1. Network permission, Pair with Zwift, and Try a shift (with its checks) are step 2.

| Rule | ID |
|---|---|
| Every first-run screen except Welcome must show a two-step indicator, "1 Controller" and "2 Zwift", with the current step marked. | SCR-SETUP-031 |
| The indicator must tell a screen reader "Setup, step 1 of 2" or "Setup, step 2 of 2". | SCR-SETUP-032 |
| The app must show first run when it has no record that first run finished. Finishing or skipping must record it. | SCR-SETUP-040 |
| Every first-run screen except Welcome must offer Back, which returns to the previous screen. | SCR-SETUP-041 |
| During first run, the app must not start its network side (mDNS advertising and the Direct Connect server) until you press Continue on the network permission screen. After first run, the network side must start at launch. | SCR-SETUP-038 |
| If the app starts minimized or at sign-in before first run is done, first run must wait until you open the window. The window must never open on its own. | SCR-SETUP-039 |

??? note "Edge cases"
    First run does not detect whether Zwift is installed. The app cannot tell that apart from Zwift not running, so Pair with Zwift keeps waiting and offers the Help link.

## Welcome

**What it is for:** say what the app does and what you need, so the first step is not a surprise.

Welcome sits outside the two numbered steps, so it has no step indicator and no Back.

**Content, top to bottom:** the VOLTAGE wordmark, the title "Welcome", one line that says what the app does, a card that lists what you'll need (a game controller, Zwift, and this computer and Zwift on the same network) with "It takes about two minutes." under the list, and the main action **Get started**.

| Rule | ID |
|---|---|
| The first screen of first run must be Welcome. It must have no step indicator and no Back. | SCR-SETUP-046 |
| Welcome must show the VOLTAGE wordmark, with the colors and accessible name of SCR-RIDE-034, and one line that says what the app does. | SCR-SETUP-033 |
| Welcome must list what you'll need: a game controller, Zwift, and this computer and Zwift on the same network. It must say "It takes about two minutes." | SCR-SETUP-047 |
| Its one main action, **Get started** (`SetupGetStartedButton`), must open Connect controller. | SCR-SETUP-048 |

## Connect controller

**What it is for:** show that the app can see your controller before you do anything else.

This screen does something: once it sees a controller, it asks you to press any button, and the controller illustration lights the one you pressed. You are never asked what kind of controller you have.

*Example: you press the left bumper. The illustration lights it, and the app says "Got it. That's the Left bumper." You press A, and it says "Got it. That's the A button." On a PlayStation controller, the same presses give "Got it. That's the L1 button." and "Got it. That's the Cross button."*

**Content, top to bottom:** the indicator, the title, a line under it, the controller illustration, a status line, and the main action **Continue** with a hint beside it while it is disabled. With a controller connected, a small link "Using a different controller?" follows. Without one, a button "Pair a new Bluetooth controller" follows, and under it the line "Or plug it in with a USB cable."

| State | What you see |
|---|---|
| Controller connected, waiting | Title "Let's check your controller". Line: "Your {controller name} is connected. Press any button so we know the app can see it." A neutral controller illustration. Continue is disabled, with the hint "Press a button on your controller first." beside it. The small link "Using a different controller?" opens Pair a new Bluetooth controller. |
| Pressed | The pressed button lights up. Status: "Got it. That's the Left bumper." Every later press lights its button and updates the status. The name follows the pressed controller's family (SCR-BTN-055). Continue is enabled. |
| No controller found | Title "Connect your controller". Line: "Looking for your controller..." The button "Pair a new Bluetooth controller" and the line "Or plug it in with a USB cable." Continue is disabled, with the same hint. |

| Rule | ID |
|---|---|
| With a controller connected, the screen must ask for a press ("Press any button so we know the app can see it.") and light the pressed button on the illustration. | SCR-SETUP-001 |
| The screen must have one main action, Continue, enabled after the first press. | SCR-SETUP-002 |
| The status line must name the latest press, with the button's name in the case the Buttons screen shows it (`SetupPressAnyButtonStatus`). The app must announce it each time it names a different button, and not when you press the same button again. | SCR-SETUP-003 |
| With no controller, the screen must offer "Pair a new Bluetooth controller" (`SetupPairBluetoothButton`) and, under it, say that a wired controller works: "Or plug it in with a USB cable." | SCR-SETUP-004 |
| The screen must not show a controller hint bar. A controller press only finds a button. | SCR-SETUP-005 |
| The screen must not use a drop-down list or a "Refresh list" button to pick a controller. | SCR-SETUP-006 |
| With a controller connected, the title must be "Let's check your controller" and the line under it must be "Your {controller name} is connected. Press any button so we know the app can see it.", with the controller name the Buttons screen shows. With none, the title must be "Connect your controller" and the line must be "Looking for your controller...". | SCR-SETUP-043 |
| With a controller connected, the Bluetooth button and the USB line must give way to one small link, "Using a different controller?" (`SetupDifferentControllerLink`), which opens Pair a new Bluetooth controller. | SCR-SETUP-044 |
| While Continue is disabled, the screen must show "Press a button on your controller first." beside it (`SetupContinueHint`) and set the same text as the button's help text, so a screen reader says why it is disabled. | SCR-SETUP-045 |
| The illustration must draw the live values of the controller, as it does on [Buttons](buttons.md): sticks move with the real sticks and triggers fill as they are pulled. | SCR-SETUP-049 |

## Numbered steps on these screens

| Rule | ID |
|---|---|
| The pairing-mode steps and the four checks must use the NumberedList component, which draws the numbers. The numbers must not be part of their strings. | SCR-SETUP-050 |
| Wherever setup names a button, it must use the controller's own names, as [Buttons](buttons.md#button-names-by-controller) says (SCR-BTN-050, SCR-BTN-051, SCR-BTN-055). The pressed line and the Try a shift instruction must name the button that way, for example "press R1" on a PlayStation controller. | SCR-SETUP-051 |

## Choose controller

**What it is for:** pick one controller when several are connected. It appears only then.

The app uses one controller at a time. A left and right Joy-Con pair counts as one.

| Rule | ID |
|---|---|
| The screen must appear only when more than one controller is connected. | SCR-SETUP-007 |
| It must say "Press any button on the one you want." and pick the controller you press. | SCR-SETUP-008 |
| A left and right Joy-Con used together count as one controller. | SCR-SETUP-009 |

## Pair a new Bluetooth controller

**What it is for:** help you connect a Bluetooth controller that is not yet connected to this computer.

You pick the kind of controller, see the steps to put it in pairing mode, and then the app hands you to the operating system to finish pairing.

| Rule | ID |
|---|---|
| The screen must let you pick the kind of controller, then show its pairing-mode steps, then hand off to the operating system. | SCR-SETUP-010 |
| On Windows the hand-off must open Windows Bluetooth settings. | SCR-SETUP-011 |
| Other platforms must follow [Platforms](../ux/platforms.md). | SCR-SETUP-012 |

## Windows network permission

**What it is for:** prepare you for the Windows firewall prompt, which appears the first time the app uses the network. Desktop only.

Zwift finds the app over your local network, so this permission matters.

**Copy:** "Windows will ask to let this app use your network. Choose Private networks."

| Rule | ID |
|---|---|
| On Windows the screen must appear before the firewall prompt appears. | SCR-SETUP-014 |
| It must say: "Windows will ask to let this app use your network. Choose Private networks." | SCR-SETUP-015 |
| Its main action must be Continue. | SCR-SETUP-016 |
| It must show "Zwift finds the app over your local network." as a second line, and no "Why?" link. | SCR-SETUP-037 |

??? note "Edge cases"
    If you cancel the Windows prompt, the app cannot be found by Zwift. The "Zwift can't find Voltage Gamepad" checks on [Connections](connections.md) say how to fix it in Windows Security.

## Pair with Zwift

**What it is for:** walk you through Zwift's Paired Devices screen so Zwift can see the app as **Voltage Gamepad**.

Zwift needs a short handshake every session. In Zwift's Paired Devices screen you do three steps:

1. Choose **Voltage Gamepad** as the **Power Source** for a moment.
2. Choose **Voltage Gamepad** under **Controls**.
3. Set **Power Source** back to your trainer.

The first time, Zwift also runs a short Zwift Ride tutorial.

**Content:** the three steps with pictures and the name to look for ("Voltage Gamepad"), a note that Zwift can run on this computer or on another device on the same network, a note about the one-time tutorial, a live status line, and the main action **Continue**.

### What the app can tell

The app sees one thing: Zwift opened a connection and finished the handshake (`HandshakeCompleted`, which sets `IsZwiftConnected`). Zwift subscribes to everything at once, whichever slot you picked, so the app cannot tell Power Source from Controls and cannot see you set Power Source back to your trainer. The steps are instructions, and the app never marks one as done.

| State | What you see |
|---|---|
| Waiting | "Waiting for Zwift..." |
| Connected | "Zwift is connected" (`SetupZwiftStatus`). |

| Rule | ID |
|---|---|
| The screen must name **Voltage Gamepad** as the device to pick in Zwift, and give the steps in the order Power Source, Controls, then Power Source back to the trainer. | SCR-SETUP-017 |
| The screen must show live status: "Waiting for Zwift..." until `IsZwiftConnected` becomes true, then "Zwift is connected". | SCR-SETUP-018 |
| The steps must be instructions only. The app must not mark a step done, because it cannot see which steps the rider took (UX-W-006). | SCR-SETUP-019 |
| The screen must show only the connection status, "Waiting for Zwift..." or "Zwift is connected", and nothing that says which step the rider is on. | SCR-SETUP-020 |
| Step 3, Power Source back to your trainer, must stay as the last instruction. | SCR-SETUP-021 |
| The app must announce the connection status as a live region (`SetupZwiftStatus`). | SCR-SETUP-022 |
| The screen must mention the one-time Zwift Ride tutorial. | SCR-SETUP-023 |
| The screen must say that Zwift may run on this computer or on another device on the same network. | SCR-SETUP-024 |
| Continue must be available whether or not Zwift is connected, so no one gets stuck. | SCR-SETUP-034 |
| The screen must offer the link "Zwift can't find Voltage Gamepad?", which opens that topic on [Help and feedback](help.md). | SCR-SETUP-035 |

## Try a shift

**What it is for:** prove it works. You shift in Zwift and the app asks if the gear changed.

**Copy:** "Did your gear change?" with **Yes, it shifted** and **Not yet**.

| State | What you see |
|---|---|
| Asking | "Did your gear change?" Yes, it shifted is the main action. Not yet is a secondary button. |
| Yes | You land on Ride. First run is over and the tabs appear. |
| Not yet | A short checks screen. It leads with what the app knows ("Shift up sent to Zwift, 2 seconds ago") so you can see the controller works. |

The checks screen lists four checks, in likely order:

1. You are pedaling.
2. Zwift has Voltage Gamepad under **Controls**.
3. Zwift has your trainer, not Voltage Gamepad, as **Power Source**.
4. Virtual shifting is on in Zwift.

Its one main action is **Try the shift again**. **Skip for now** stays available.

| Rule | ID |
|---|---|
| The screen must ask "Did your gear change?" with the choices "Yes, it shifted" and "Not yet". | SCR-SETUP-025 |
| "Yes, it shifted" must end first run and open Ride with the tabs visible. | SCR-SETUP-026 |
| "Not yet" must open a checks screen, not a dead end. | SCR-SETUP-027 |
| The checks screen must lead with what the app knows, such as "Shift up sent to Zwift, 2 seconds ago". It must show only values the app actually knows. | SCR-SETUP-028 |
| The checks screen must list the four checks above in that order, with one main action "Try the shift again" and a "Skip for now" option. | SCR-SETUP-029 |
| Try a shift must offer "Skip for now". Skipping from it or from the checks screen must end first run and open Ride. | SCR-SETUP-036 |

## Controller input on these screens

On all setup screens, a controller press only finds or assigns a button. Moving on, going back, choosing, and answering a dialog such as the network permission explanation are done with touch, mouse, or keyboard (see [Controller input](../ux/controller-input.md)).

| Rule | ID |
|---|---|
| A controller press on a setup screen must only find a button. It must not move focus or press Continue. | SCR-SETUP-030 |

## Main actions on these screens

| Rule | ID |
|---|---|
| The main action on every first-run screen must sit at the start of its column, at its own width, like a main action elsewhere in the app. It must not stretch to the column. | SCR-SETUP-042 |

## Accessibility IDs

| ID | Where |
|---|---|
| `SetupPage` | The first-run area |
| `SetupStepIndicator` | The two-step indicator |
| `SetupPageTitle` | The title of every first-run screen |
| `SetupBackButton` | Back |
| `SetupWordmark` | The VOLTAGE wordmark on Welcome |
| `SetupGetStartedButton` | Welcome |
| `SetupPressAnyButtonStatus` | Connect controller |
| `SetupContinueButton` | Connect controller and following screens |
| `SetupConnectBody` | Connect controller |
| `SetupContinueHint` | Connect controller, beside the disabled Continue |
| `SetupPairBluetoothButton` | Connect controller, with no controller |
| `SetupDifferentControllerLink` | Connect controller, with a controller |
| `SetupOpenBluetoothButton` | Pair a new Bluetooth controller |
| `SetupZwiftStatus` | Pair with Zwift and Try a shift |
| `SetupHelpLink` | Pair with Zwift |
| `SetupShiftYesButton` | Try a shift |
| `SetupShiftNoButton` | Try a shift |
| `SetupSkipButton` | Try a shift and its checks |
| `SetupTryAgainButton` | The checks screen |

## Quoted strings

The three Zwift steps use the same strings as [Connections](connections.md).

| Key | English text | Rule |
|---|---|---|
| `SetupStepsName` | Setup, step {0} of 2 | SCR-SETUP-032 |
| `SetupStepController` | Controller | SCR-SETUP-031 |
| `SetupStepZwift` | Zwift | SCR-SETUP-031 |
| `SetupTagline` | Shift and steer in Zwift with the controller you already own. Free, no account, no new hardware. | SCR-SETUP-033 |
| `SetupWelcomeTitle` | Welcome | SCR-SETUP-046 |
| `SetupWelcomeNeeds` | What you'll need | SCR-SETUP-047 |
| `SetupWelcomeNeedController` | A game controller | SCR-SETUP-047 |
| `SetupWelcomeNeedZwift` | Zwift | SCR-SETUP-047 |
| `SetupWelcomeNeedNetwork` | This computer and Zwift on the same network | SCR-SETUP-047 |
| `SetupWelcomeTime` | It takes about two minutes. | SCR-SETUP-047 |
| `SetupGetStarted` | Get started | SCR-SETUP-048 |
| `SetupContinueButton` | Continue | SCR-SETUP-002 |
| `SetupConnectTitle` | Connect your controller | SCR-SETUP-043 |
| `SetupConnectedTitle` | Let's check your controller | SCR-SETUP-043 |
| `SetupConnectedBody` | Your {0} is connected. Press any button so we know the app can see it. | SCR-SETUP-043 |
| `SetupDifferentController` | Using a different controller? | SCR-SETUP-044 |
| `SetupContinueHint` | Press a button on your controller first. | SCR-SETUP-045 |
| `SetupPressedStatus` | Got it. That's the {0}. | SCR-SETUP-003 |
| `SetupLooking` | Looking for your controller... | SCR-SETUP-043 |
| `SetupPairBluetoothButton` | Pair a new Bluetooth controller | SCR-SETUP-004 |
| `SetupUsbHint` | Or plug it in with a USB cable. | SCR-SETUP-004 |
| `SetupChooseTitle` | Which controller should we use? | SCR-SETUP-007 |
| `SetupChoosePrompt` | Press any button on the one you want. | SCR-SETUP-008 |
| `SetupChooseNote` | The app uses one controller at a time. | SCR-SETUP-009 |
| `SetupChosen` | Selected | SCR-SETUP-008 |
| `SetupChooseButton` | Use this controller | SCR-SETUP-008 |
| `SetupPairTitle` | Pair a Bluetooth controller | SCR-SETUP-010 |
| `SetupPairKindLabel` | What kind is it? | SCR-SETUP-010 |
| `SetupKindXbox` | Xbox | SCR-SETUP-010 |
| `SetupKindPlayStation` | PlayStation | SCR-SETUP-010 |
| `SetupKindSwitch` | Switch Pro | SCR-SETUP-010 |
| `SetupKindOther` | Something else | SCR-SETUP-010 |
| `SetupPairXbox1` | Press the Xbox button to turn the controller on. | SCR-SETUP-010 |
| `SetupPairXbox2` | Hold the pair button on the top edge until the Xbox light flashes fast. | SCR-SETUP-010 |
| `SetupPairXbox3` | In Windows, add the Xbox Wireless Controller. | SCR-SETUP-010 |
| `SetupPairPlayStation1` | Turn the controller off. | SCR-SETUP-010 |
| `SetupPairPlayStation2` | Hold Share or Create, then the PS button, until the light bar flashes. | SCR-SETUP-010 |
| `SetupPairPlayStation3` | In Windows, add the Wireless Controller. | SCR-SETUP-010 |
| `SetupPairSwitch1` | Charge the controller and keep it close to the computer. | SCR-SETUP-010 |
| `SetupPairSwitch2` | Hold the small sync button on the top edge until the lights move. | SCR-SETUP-010 |
| `SetupPairSwitch3` | In Windows, add the Pro Controller. | SCR-SETUP-010 |
| `SetupPairOther1` | Turn the controller off. | SCR-SETUP-010 |
| `SetupPairOther2` | Put it in pairing mode. Its manual says how. | SCR-SETUP-010 |
| `SetupPairOther3` | In Windows, add the controller. | SCR-SETUP-010 |
| `SetupOpenBluetooth` | Open Bluetooth settings | SCR-SETUP-011 |
| `SetupNetworkTitle` | Network permission | SCR-SETUP-014 |
| `SetupNetworkBody` | Windows will ask to let this app use your network. Choose Private networks. | SCR-SETUP-015 |
| `SetupNetworkReason` | Zwift finds the app over your local network. | SCR-SETUP-037 |
| `SetupNetworkAsks` | When Windows asks | SCR-SETUP-014 |
| `SetupNetworkPrivate` | Private networks | SCR-SETUP-015 |
| `SetupNetworkPrivateDetail` | Your home Wi-Fi or cable. Choose this. | SCR-SETUP-015 |
| `SetupNetworkPublic` | Public networks | SCR-SETUP-015 |
| `SetupNetworkPublicDetail` | Cafés and airports. Not needed. | SCR-SETUP-015 |
| `SetupZwiftTitle` | Pair with Zwift | SCR-SETUP-017 |
| `SetupZwiftLead` | In Zwift, open Paired Devices and do these three steps. | SCR-SETUP-017 |
| `SetupZwiftWaiting` | Waiting for Zwift... | SCR-SETUP-018 |
| `SetupZwiftConnected` | Zwift is connected | SCR-SETUP-018 |
| `SetupZwiftTutorial` | The first time, Zwift shows a short Zwift Ride tutorial. Follow it with your controller. | SCR-SETUP-023 |
| `SetupZwiftSameNetwork` | Zwift can be on this computer or another device on the same network. | SCR-SETUP-024 |
| `SetupZwiftHelp` | Zwift can't find Voltage Gamepad? | SCR-SETUP-035 |
| `SetupTryTitle` | Try a shift | SCR-SETUP-025 |
| `SetupTryBody` | Start pedaling in Zwift, then press {0}. Your gear should go up by one. | SCR-SETUP-025 |
| `SetupTryBodyUnmapped` | Start pedaling in Zwift, then shift up. Your gear should go up by one. | SCR-SETUP-025 |
| `SetupTryPressed` | You just pressed | SCR-SETUP-025 |
| `SetupTryNothing` | Nothing pressed yet | SCR-SETUP-025 |
| `SetupShiftQuestion` | Did your gear change? | SCR-SETUP-025 |
| `SetupShiftYes` | Yes, it shifted | SCR-SETUP-025 |
| `SetupShiftNo` | Not yet | SCR-SETUP-025 |
| `SetupSkip` | Skip for now | SCR-SETUP-036 |
| `SetupChecksTitle` | Let's find out why | SCR-SETUP-027 |
| `SetupChecksBody` | The fix is usually one of these, in Zwift. | SCR-SETUP-029 |
| `SetupChecksSent` | {0} sent to Zwift, {1} | SCR-SETUP-028 |
| `SetupChecksNothing` | No shift has gone to Zwift yet. | SCR-SETUP-028 |
| `SetupAgoNow` | just now | SCR-SETUP-028 |
| `SetupAgoSecond` | 1 second ago | SCR-SETUP-028 |
| `SetupAgoSeconds` | {0} seconds ago | SCR-SETUP-028 |
| `SetupAgoMinute` | 1 minute ago | SCR-SETUP-028 |
| `SetupAgoMinutes` | {0} minutes ago | SCR-SETUP-028 |
| `SetupCheckPedaling` | You are pedaling. | SCR-SETUP-029 |
| `SetupCheckControls` | Zwift has Voltage Gamepad under Controls. | SCR-SETUP-029 |
| `SetupCheckPowerSource` | Zwift has your trainer, not Voltage Gamepad, as Power Source. | SCR-SETUP-029 |
| `SetupCheckShifting` | Virtual shifting is on in Zwift. | SCR-SETUP-029 |
| `SetupTryAgain` | Try the shift again | SCR-SETUP-029 |

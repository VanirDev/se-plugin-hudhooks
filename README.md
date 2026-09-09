# HUD Hooks

A [Pulsar](https://github.com/SpaceGT/Pulsar) plugin for Space Engineers that lets mods take over
parts of the HUD the Mod API does not expose. A mod claims a token while its own screen is open,
and releases it when the screen closes.

Hooks available so far:

- Hide the in-world crosshair.
- Intercept ESC, so the pause menu does not open on top of the mod's screen.
- Close (and optionally save the state of) the terminal.
- Re-open the terminal where it was saved.

Tokens are tracked per screen, so several mods can hold hooks at the same time without interfering
with each other. The HUD returns to normal once the last token is released.

The plugin does nothing on its own. Install it from the Pulsar plugin list when a mod asks for it.

## Mod message API

- Message id: `2735914000`
- Sent with `MyAPIGateway.Utilities.SendModMessage`

### HUD hooks

- Payload: `VRage.MyTuple<string, bool, bool>`, meaning `(token, open, interceptEscape)`

The token is chosen by the mod and should be unique per screen, for example
`"MyAwesomeMod:CraftingMenu"`. It is compared as an ordinal, case sensitive string. Send
`(token, true, intercept)` to claim, `(token, false, false)` to release. Repeated sends are
harmless.

### Terminal Open/Closes

- Payload: `VRage.MyTuple<string, int>`, meaning `(token, command)`

Commands, sent as `(token, command)`:

- `(token, 0)` — Closes the terminal if it is open. `token` input is ignored.
- `(token, 1)` — Saves the current page and interacted block/group under `token`, then closes it. Does nothing if the terminal is not open.
- `(token, 2)` — Re-opens the terminal at the page and block/group saved under `token`. The saved state can only be used once before being removed. Does nothing if nothing was saved under that token, or the terminal is already open.
- `(token, 3)` — Releases the save state saved under `token`, similar to above, just without re-opening the terminal.

### Mod side usage

Copy [`ModApi/HudHooksApi.cs`](ModApi/HudHooksApi.cs) into your mod, and call any of the static methods contained within.

```csharp
using HudHooks.ModApi;

public override void OnScreenOpened()
{
    HudHooksApi.NotifyOpened("MyAwesomeMod:CraftingMenu", interceptEscape: true);
}

public override void OnScreenClosed()
{
    HudHooksApi.NotifyClosed("MyAwesomeMod:CraftingMenu");
}

public void OnCloseTerminalButtonPress()
{
    HudHooksApi.CloseTerminal();
}

public void OnButtonPressToOpenOtherGUI()
{
    HudHooksApi.SaveAndCloseTerminal("MyAwesomeMod:CraftingMenu");
}

public void OnOtherGUIClose()
{
    HudHooksApi.ReopenTerminal("MyAwesomeMod:CraftingMenu");
}

public void OnOtherGUICloseFast()
{
    HudHooksApi.ReleaseSavedTerminal("MyAwesomeMod:CraftingMenu");
}
```

For `NotifyOpened`/`NotifyClosed` as well as `SaveAndCloseTerminal`/`ReopenTerminal`, always pair the first call with the second. Always wrap the screen lifecycle in `try` / `finally` so an exception cannot leave a token behind. If the plugin is not installed the messages are ignored and the mod still works, just without the hooks.

`CloseTerminal` and `ReleaseSavedTerminal` is safe to call at any point.

Pressing ESC twice within 500 ms opens the pause menu regardless of the intercept, so a mod that fails to release its token cannot lock the player out.

## Patches

- `Sandbox.Game.Gui.MyHudCrosshair.Draw`: prefix returns false while a token is active.
- `Sandbox.Graphics.GUI.MyGuiSandbox.AddScreen`: prefix drops the main menu screen when ESC was
  intercepted, and pops the pause the screen constructor pushed in single player.

## Building

References are resolved by `Mal.Mdk2.References` from a Steam install of Space Engineers. For an
install in an unusual location, add a `HudHooks.mdk.local.ini` next to the csproj:

```ini
[mdk]
binarypath = D:/SteamLibrary/steamapps/common/SpaceEngineers/Bin64
```

Then `dotnet build -c Release`, and copy `bin/Release/HudHooks.dll` into
`%AppData%\Pulsar\Legacy\Local\` to load it from a local profile. Pulsar builds the plugin from
source for players, so the local build is only for development.

## License

MIT, see [LICENSE](LICENSE).

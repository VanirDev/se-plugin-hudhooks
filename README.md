> [!IMPORTANT]
> This plugin has largely been superceded by the new mod api methods for custom hud windows introduced by SE 1.211.x
> 
> I highly recommend you design any mods to utilise those new features for a vanilla-compatible experience.

# HUD Hooks

A [Pulsar](https://github.com/SpaceGT/Pulsar) plugin for Space Engineers that lets mods take over
parts of the HUD the Mod API does not expose. A mod claims a token while its own screen is open,
and releases it when the screen closes.

Hooks available so far:

- Hide the in-world crosshair.
- Intercept ESC, so the pause menu does not open on top of the mod's screen.

Tokens are tracked per screen, so several mods can hold hooks at the same time without interfering
with each other. The HUD returns to normal once the last token is released.

The plugin does nothing on its own. Install it from the Pulsar plugin list when a mod asks for it.

## Mod message API

- Message id: `2735914000`
- Payload: `VRage.MyTuple<string, bool, bool>`, meaning `(token, open, interceptEscape)`
- Sent with `MyAPIGateway.Utilities.SendModMessage`

The token is chosen by the mod and should be unique per screen, for example
`"MyAwesomeMod:CraftingMenu"`. It is compared as an ordinal, case sensitive string. Send
`(token, true, intercept)` to claim, `(token, false, false)` to release. Repeated sends are
harmless.

### Mod side usage

[`ModApi/HudHooksApi.cs`](ModApi/HudHooksApi.cs) wraps the two calls. Copy it into your mod
project, it needs nothing beyond `Sandbox.ModAPI`.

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
```

Pair every open with a close. Wrap the screen lifecycle in `try` / `finally` so an exception
cannot leave a token behind. If the plugin is not installed the messages are ignored and the mod
still works, just without the hooks.

Pressing ESC twice within 500 ms opens the pause menu regardless of the intercept, so a mod that
fails to release its token cannot lock the player out.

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

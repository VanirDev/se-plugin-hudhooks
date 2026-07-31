using HarmonyLib;
using Sandbox;
using Sandbox.Game;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.Graphics.GUI;
using VRage.Input;
using VRage.Utils;

namespace HudHooks.Patches
{
    // Patched instead of MyGuiSandbox.CreateScreen, which is short enough for the JIT to inline,
    // leaving a patch on it dead at the call sites.
    [HarmonyPatch(typeof(MyGuiSandbox), nameof(MyGuiSandbox.AddScreen))]
    public static class MyGuiSandboxAddScreenPatch
    {
        public static bool Prefix(MyGuiScreenBase screen)
        {
            if (screen == null)
                return true;

            var mainMenuType = MyPerGameSettings.GUI.MainMenu;
            if (mainMenuType == null || screen.GetType() != mainMenuType)
                return true;

            if (!HudState.IsAnyInterceptActive)
                return true;

            // Both ways MyGuiScreenGamePlay opens the menu, keyboard and controller.
            var context = MySession.Static?.ControlledEntity?.ControlContext ?? MyStringId.NullOrEmpty;
            if (!MyInput.Static.IsNewKeyPressed(MyKeys.Escape) &&
                !MyControllerHelper.IsControl(context, MyControlsSpace.MAIN_MENU))
                return true;

            if (!HudState.TryConsumeEscape())
                return true;

            // The screen constructor already ran and pushed the pause in single player. The call
            // site passes pauseGame: !IsPaused, so a paused game here is that push and nothing else.
            if (!Sync.MultiplayerActive && MySandboxGame.IsPaused)
                MySandboxGame.PausePop();

            return false;
        }
    }
}

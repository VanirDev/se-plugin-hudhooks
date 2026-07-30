using HarmonyLib;
using Sandbox;
using Sandbox.Game;
using Sandbox.Game.Multiplayer;
using Sandbox.Graphics.GUI;
using VRage.Input;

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
                return false;

            var mainMenuType = MyPerGameSettings.GUI.MainMenu;
            if (mainMenuType == null || screen.GetType() != mainMenuType)
                return true;

            if (!HudState.IsAnyInterceptActive)
                return true;

            if (!MyInput.Static.IsNewKeyPressed(MyKeys.Escape))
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

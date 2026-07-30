using HarmonyLib;
using Sandbox.Game.Gui;

namespace HudHooks.Patches
{
    [HarmonyPatch(typeof(MyHudCrosshair), nameof(MyHudCrosshair.Draw))]
    public static class MyHudCrosshairPatch
    {
        public static bool Prefix()
        {
            return HudState.ShouldDraw;
        }
    }
}

// Copy this file into your mod project to talk to the HudHooks plugin. The plugin is optional:
// when it is not installed the messages are ignored and the mod keeps working.

using System;
using Sandbox.ModAPI;
using VRage;

namespace HudHooks.ModApi
{
    public static class HudHooksApi
    {
        public const long ModMessageId = 2735914000L;

        /// <summary>
        /// Claims the HUD hooks for the given token. Pair every call with <see cref="NotifyClosed"/>.
        /// </summary>
        /// <param name="token">Identifier unique to your screen, for example "MyMod:CraftingMenu".</param>
        /// <param name="interceptEscape">Also swallow ESC, so the pause menu does not open over your screen.</param>
        public static void NotifyOpened(string token, bool interceptEscape = false)
        {
            Send(token, true, interceptEscape);
        }

        /// <summary>
        /// Releases the token. Safe to call when the token was never claimed.
        /// </summary>
        public static void NotifyClosed(string token)
        {
            Send(token, false, false);
        }

        private static void Send(string token, bool open, bool interceptEscape)
        {
            if (string.IsNullOrEmpty(token))
                throw new ArgumentException("token must be non-empty", nameof(token));

            var utilities = MyAPIGateway.Utilities;
            if (utilities == null)
                return;

            utilities.SendModMessage(ModMessageId, new MyTuple<string, bool, bool>(token, open, interceptEscape));
        }
    }
}

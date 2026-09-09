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

        /// <summary>
        /// Closes the terminal menu if it is currently open. Does nothing if it is already closed.
        /// </summary>
        public static void CloseTerminal()
        {
            MyAPIGateway.Utilities.SendModMessage(ModMessageId, new MyTuple<string, int>("", 0));
        }

        /// <summary>
        /// Saves which page and block/group the terminal is currently showing, then closes it.
        /// Note that for groups, a button will call the terminal action for every block, so add a check to ensure this is only called once per group call or the state will be overridden with empty data.
        /// Pair with <see cref="ReopenTerminal"/> using the same token to restore it later. Does nothing if the it is not open.
        /// </summary>
        /// <param name="token">Identifier unique to this save, for example "MyMod:OtherUI".</param>
        public static void SaveAndCloseTerminal(string token)
        {
            MyAPIGateway.Utilities.SendModMessage(ModMessageId, new MyTuple<string, int>(token, 1));
        }

        /// <summary>
        /// Reopens the terminal at the page and block/group saved under <paramref name="token"/> by <see cref="SaveAndCloseTerminal"/>.
        /// Each save can only be reopened once before being removed. Does nothing if nothing was saved under that token, or the it is already open.
        /// </summary>
        public static void ReopenTerminal(string token)
        {
            MyAPIGateway.Utilities.SendModMessage(ModMessageId, new MyTuple<string, int>(token, 2));
        }

        /// <summary>
        /// Removes the saved terminal with token <paramref name="token"/>, similar to <see cref="ReopenTerminal"/>, just without re-opening the terminal.
        /// Does nothing if nothing was saved under that token, or the it is already open.
        /// </summary>
        public static void ReleaseSavedTerminal(string token)
        {
            MyAPIGateway.Utilities.SendModMessage(ModMessageId, new MyTuple<string, int>(token, 3));
        }
    }
}

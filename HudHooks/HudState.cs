using System;
using System.Collections.Generic;
using VRage;
using VRage.Utils;

namespace HudHooks
{
    public static class HudState
    {
        public const long ModMessageId = 2735914000L;

        // A second ESC within this window lets the pause menu through, so a mod that never
        // releases its token cannot lock the player out of the menu.
        private static readonly TimeSpan EscapeFailsafeWindow = TimeSpan.FromMilliseconds(500);

        // A mod closing its screen on ESC releases the token in the same frame the pause menu
        // code reads it, so keep the intercept alive briefly to catch that press.
        private static readonly TimeSpan InterceptGraceWindow = TimeSpan.FromMilliseconds(100);

        private static readonly object SyncRoot = new object();
        private static readonly Dictionary<string, TokenState> Tokens =
            new Dictionary<string, TokenState>(StringComparer.Ordinal);

        private static DateTime _lastInterceptedEscapeUtc = DateTime.MinValue;
        private static DateTime _interceptGraceUntilUtc = DateTime.MinValue;

        private struct TokenState
        {
            public bool InterceptEscape;
        }

        public static bool ShouldDraw
        {
            get
            {
                lock (SyncRoot)
                    return Tokens.Count == 0;
            }
        }

        public static bool IsAnyInterceptActive
        {
            get
            {
                lock (SyncRoot)
                    return HasAnyInterceptUnlocked() || DateTime.UtcNow < _interceptGraceUntilUtc;
            }
        }

        public static bool TryConsumeEscape()
        {
            lock (SyncRoot)
            {
                var now = DateTime.UtcNow;
                if (!HasAnyInterceptUnlocked() && now >= _interceptGraceUntilUtc)
                    return false;

                if (now - _lastInterceptedEscapeUtc < EscapeFailsafeWindow)
                {
                    _lastInterceptedEscapeUtc = DateTime.MinValue;
                    return false;
                }

                _lastInterceptedEscapeUtc = now;
                return true;
            }
        }

        public static void Clear()
        {
            lock (SyncRoot)
            {
                Tokens.Clear();
                _lastInterceptedEscapeUtc = DateTime.MinValue;
                _interceptGraceUntilUtc = DateTime.MinValue;
            }
        }

        public static void OnSessionReady()
        {
            Clear();
        }

        public static void OnModMessage(object payload)
        {
            if (!(payload is MyTuple<string, bool, bool> message))
            {
                MyLog.Default.WriteLineAndConsole(
                    $"{Plugin.Name}: ignoring mod message of type {payload?.GetType().FullName ?? "null"}");
                return;
            }

            var token = message.Item1;
            if (string.IsNullOrEmpty(token))
                return;

            lock (SyncRoot)
            {
                if (message.Item2)
                {
                    Tokens[token] = new TokenState { InterceptEscape = message.Item3 };
                }
                else
                {
                    TokenState removed;
                    if (Tokens.TryGetValue(token, out removed))
                    {
                        Tokens.Remove(token);
                        if (removed.InterceptEscape && !HasAnyInterceptUnlocked())
                            _interceptGraceUntilUtc = DateTime.UtcNow + InterceptGraceWindow;
                    }
                }
            }
        }

        private static bool HasAnyInterceptUnlocked()
        {
            foreach (var kv in Tokens)
                if (kv.Value.InterceptEscape)
                    return true;
            return false;
        }
    }
}

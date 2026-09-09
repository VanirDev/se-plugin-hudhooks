using System;
using System.Reflection;
using HarmonyLib;
using Sandbox.ModAPI;
using VRage.Plugins;
using VRage.Utils;

namespace HudHooks
{
    public class Plugin : IPlugin
    {
        public const string Name = "HudHooks";

        private bool _modMessageHandlerRegistered;
        private bool _sessionReadyHooked;
        private bool _sessionHookFailureLogged;

        public void Init(object gameInstance)
        {
            new Harmony(Name).PatchAll(Assembly.GetExecutingAssembly());
            MyLog.Default.WriteLineAndConsole($"{Name}: patches applied, mod message id {HudState.ModMessageId}");
        }

        public void Update()
        {
            if (!_modMessageHandlerRegistered && MyAPIGateway.Utilities != null)
            {
                try
                {
                    MyAPIGateway.Utilities.RegisterMessageHandler(HudState.ModMessageId, HudState.OnModMessage);
                    MyAPIGateway.Utilities.RegisterMessageHandler(HudState.ModMessageId, TerminalState.OnModMessage);
                    _modMessageHandlerRegistered = true;
                }
                catch (Exception ex)
                {
                    MyLog.Default.WriteLineAndConsole($"{Name}: failed to register mod message handler: {ex}");
                }
            }

            // The session can be non-null while its event accessor still throws, so retry on
            // later frames and keep the failure away from the message handler above.
            if (!_sessionReadyHooked && MyAPIGateway.Session != null)
            {
                try
                {
                    MyAPIGateway.Session.OnSessionReady += HudState.OnSessionReady;
                    MyAPIGateway.Session.OnSessionReady += TerminalState.Clear;
                    _sessionReadyHooked = true;
                }
                catch (Exception ex)
                {
                    if (!_sessionHookFailureLogged)
                    {
                        MyLog.Default.WriteLineAndConsole($"{Name}: OnSessionReady not yet available, will retry: {ex.Message}");
                        _sessionHookFailureLogged = true;
                    }
                }
            }
        }

        public void Dispose()
        {
            if (!_modMessageHandlerRegistered && !_sessionReadyHooked)
                return;

            try
            {
                if (_modMessageHandlerRegistered)
                {
                    MyAPIGateway.Utilities?.UnregisterMessageHandler(HudState.ModMessageId, HudState.OnModMessage);
                    MyAPIGateway.Utilities?.UnregisterMessageHandler(HudState.ModMessageId, TerminalState.OnModMessage);
                }
                if (_sessionReadyHooked && MyAPIGateway.Session != null)
                {
                    MyAPIGateway.Session.OnSessionReady -= HudState.OnSessionReady;
                    MyAPIGateway.Session.OnSessionReady -= TerminalState.Clear;
                }
            }
            catch
            {
                // Best effort, the game is tearing down.
            }

            _modMessageHandlerRegistered = false;
            _sessionReadyHooked = false;
            _sessionHookFailureLogged = false;
            HudState.Clear();
            TerminalState.Clear();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Gui;
using Sandbox.Game.World;
using VRage;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Utils;

namespace HudHooks
{
    public static class TerminalState
    {
        private static readonly FieldInfo TerminalInstanceField = AccessTools.Field(typeof(MyGuiScreenTerminal), "m_instance");
        private static readonly FieldInfo ControlPanelField = AccessTools.Field(typeof(MyGuiScreenTerminal), "m_controllerControlPanel");

        private struct SavedState
        {
            public MyTerminalPageEnum Page;
            public long InteractedEntityId;
            public long[] SelectedBlockIds;
        }

        private static readonly object SyncRoot = new object();
        private static readonly Dictionary<string, SavedState> SavedStates = new Dictionary<string, SavedState>(StringComparer.Ordinal);

        public static void Clear()
        {
            lock (SyncRoot)
            {
                SavedStates.Clear();
            }
        }

        public static void OnModMessage(object payload)
        {
            
            if (!(payload is MyTuple<string, int> message))
                return;

            var token = message.Item1;
            var command = message.Item2;

            switch (command)
            {
                case 0:
                    Close();
                    break;
                case 1:
                    if (!string.IsNullOrEmpty(token))
                        SaveAndClose(token);
                    break;
                case 2:
                    if (!string.IsNullOrEmpty(token))
                        Reopen(token);
                    break;
                case 3:
                    if (!string.IsNullOrEmpty(token))
                    {
                        lock (SyncRoot)
                        {
                            SavedStates.Remove(token);
                        }
                    }
                    break;
                default:
                    MyLog.Default.WriteLineAndConsole($"{Plugin.Name}: unknown terminal command '{command}'");
                    break;
            }
        }

        private static void Close()
        {
            if (MyGuiScreenTerminal.IsOpen)
                MyGuiScreenTerminal.Hide();
        }

        private static void SaveAndClose(string token)
        {
            if (!MyGuiScreenTerminal.IsOpen)
                return;

            var state = new SavedState
            {
                Page = MyGuiScreenTerminal.GetCurrentScreen(),
                InteractedEntityId = MyGuiScreenTerminal.InteractedEntity?.EntityId ?? 0L,
                SelectedBlockIds = GetSelectedControlPanelBlockIds()
            };

            lock (SyncRoot)
                SavedStates[token] = state;

            MyGuiScreenTerminal.Hide();
        }

        private static void Reopen(string token)
        {
            SavedState state;
            lock (SyncRoot)
            {
                if (!SavedStates.TryGetValue(token, out state))
                    return;
                SavedStates.Remove(token);
            }

            if (MyGuiScreenTerminal.IsOpen)
                return;

            var character = MySession.Static?.LocalCharacter;
            if (character == null)
                return;

            var selectedBlocks = ResolveTerminalBlocks(state.SelectedBlockIds);

            MyEntity entity = null;
            if (state.InteractedEntityId != 0L)
                MyEntities.TryGetEntityById(state.InteractedEntityId, out entity);

            MyGuiScreenTerminal.Show(state.Page, character, entity);

            if (selectedBlocks.Length > 0)
                SelectControlPanelBlocks(selectedBlocks);
        }

        private static long[] GetSelectedControlPanelBlockIds()
        {
            try
            {
                var controlPanel = GetControlPanel();
                if (controlPanel == null)
                    return Array.Empty<long>();

                var currentBlocksProperty = AccessTools.Property(controlPanel.GetType(), "CurrentBlocks");
                if (!(currentBlocksProperty?.GetValue(controlPanel) is HashSet<MyTerminalBlock> blocks) ||
                    blocks.Count == 0)
                    return Array.Empty<long>();

                var ids = new long[blocks.Count];
                var i = 0;
                foreach (var block in blocks)
                    ids[i++] = block.EntityId;
                return ids;
            }
            catch (Exception ex)
            {
                MyLog.Default.WriteLineAndConsole($"{Plugin.Name}: failed to read terminal block selection: {ex}");
                return Array.Empty<long>();
            }
        }

        private static void SelectControlPanelBlocks(MyTerminalBlock[] blocks)
        {
            try
            {
                var controlPanel = GetControlPanel();
                if (controlPanel == null)
                    return;

                var selectBlocks = AccessTools.Method(controlPanel.GetType(), "SelectBlocks", new[] { typeof(MyTerminalBlock[]) });
                selectBlocks?.Invoke(controlPanel, new object[] { blocks });
            }
            catch (Exception ex)
            {
                MyLog.Default.WriteLineAndConsole($"{Plugin.Name}: failed to restore terminal block selection: {ex}");
            }
        }

        private static object GetControlPanel()
        {
            var instance = TerminalInstanceField?.GetValue(null);
            return instance == null ? null : ControlPanelField?.GetValue(instance);
        }

        private static MyTerminalBlock[] ResolveTerminalBlocks(long[] ids)
        {
            if (ids == null || ids.Length == 0)
                return Array.Empty<MyTerminalBlock>();

            var blocks = new List<MyTerminalBlock>(ids.Length);
            foreach (var id in ids)
            {
                if (MyEntities.TryGetEntityById<MyTerminalBlock>(id, out var block) && block != null)
                    blocks.Add(block);
            }
            return blocks.ToArray();
        }
    }
}

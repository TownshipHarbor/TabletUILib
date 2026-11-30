using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using System.Runtime.InteropServices;
using Il2Cpp;
using Il2CppAlta.QuickAccessActions;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.Runtime;
using Il2CppInterop.Runtime.Runtime.VersionSpecific.Class;
using Il2CppInterop.Runtime.Runtime.VersionSpecific.MethodInfo;

namespace TabletUILib
{
    public sealed class TabletAction : QuickAccessMenuAction
    {
        public TabletAction(IntPtr pointer) : base(pointer) { }

        public override bool IsValid
        {
            get { return Actions.Valid(this); }
        }

        public override bool IsIgnored
        {
            get { return !Actions.Valid(this); }
        }

        public override bool IsActive
        {
            get { return Actions.Active(this); }
        }

        public override bool HasEffectOnRun
        {
            get { return true; }
        }

        public override void Run(Controller controller)
        {
            Actions.Run(this, controller);
        }
    }

    internal static class Actions
    {
        static readonly Dictionary<IntPtr, BubbleEntry> entries = new Dictionary<IntPtr, BubbleEntry>();
        static bool registered;

        static IntPtr Key(TabletAction a)
        {
            return a.Pointer;
        }

        internal static string Register()
        {
            if (registered) return null;
            try
            {
                ClassInjector.RegisterTypeInIl2Cpp<TabletAction>();
                List<string> notes = new List<string>();
                foreach (string m in new[] { "Run", "get_IsValid", "get_IsActive", "get_IsIgnored", "get_HasEffectOnRun" })
                {
                    string s = Slots.Own<TabletAction>(m);
                    if (s.StartsWith("no ", StringComparison.Ordinal)) return s;
                    notes.Add(s);
                }
                registered = true;
                MelonLogger.Msg("wheel buttons ready: " + string.Join("; ", notes));
                return null;
            }
            catch (Exception e)
            {
                return e.GetType().Name + ": " + e.Message;
            }
        }

        internal static TabletAction Make(BubbleEntry entry)
        {
            ScriptableObject so = ScriptableObject.CreateInstance(Il2CppType.Of<TabletAction>());
            TabletAction a = so == null ? null : so.TryCast<TabletAction>();
            if (a == null) throw new InvalidOperationException("CreateInstance did not make a wheel button");
            entries[Key(a)] = entry;
            return a;
        }

        static bool InGame
        {
            get
            {
                if (Player.Current == null) return false;
                GameMode mode = GameModeManager.CurrentMode;
                return mode != null && mode.TryCast<JoinServerGameModeBase>() != null;
            }
        }

        internal static void Forget(TabletAction a)
        {
            if (a != null) entries.Remove(Key(a));
        }

        static bool Find(TabletAction a, out BubbleEntry entry)
        {
            entry = null;
            return a != null && entries.TryGetValue(Key(a), out entry) && entry != null;
        }

        internal static bool Valid(TabletAction a)
        {
            try
            {
                BubbleEntry e;
                if (!InGame || !Find(a, out e)) return false;
                string needs = e.Needs ?? (e.Owner != null ? e.Owner.NeedsMod : null);
                if (needs != null && !ServerMods.Has(needs)) return false;
                if (e.Server != null) return ServerMods.Can(e.Id);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        internal static bool Active(TabletAction a)
        {
            try
            {
                BubbleEntry e;
                if (!Find(a, out e)) return false;
                if (e.Home != null) return TabletUI.IsShowing(e.Home);
                if (e.ServerGet != null) return ServerMods.State(e.Id);
                return e.Active != null && e.Active();
            }
            catch (Exception)
            {
                return false;
            }
        }

        internal static void Run(TabletAction a, Controller controller)
        {
            try
            {
                BubbleEntry e;
                if (!Find(a, out e) || !Valid(a)) return;
                if (e.Home != null) TabletUI.Toggle(controller, e.Home);
                else if (e.Server != null) ServerMods.Call(e.Id);
                else if (e.Run != null) e.Run();
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("wheel button broke: " + ex.Message);
            }
        }
    }

    internal static class Slots
    {
        internal static unsafe string Own<T>(string method)
        {
            string type = typeof(T).Name;
            INativeClassStruct c = UnityVersionHandler.Wrap((Il2CppClass*)Il2CppClassPointerStore<T>.NativeClassPtr);
            Il2CppMethodInfo* ours = null;
            for (int i = 0; i < c.MethodCount && ours == null; i++)
                if (c.Methods[i] != null && NameOf(c.Methods[i]) == method) ours = c.Methods[i];
            if (ours == null) return "no " + method + " in " + type + "'s IL2CPP methods";
            VirtualInvokeData* vt = (VirtualInvokeData*)c.VTable;
            for (int i = 0; i < c.VtableCount; i++)
            {
                Il2CppMethodInfo* m = vt[i].method;
                if (m == null || NameOf(m) != method) continue;
                if (m == ours) return method + " bound";
                vt[i].method = ours;
                vt[i].methodPtr = UnityVersionHandler.Wrap(ours).MethodPointer;
                return method + " slot " + i + " re-pointed";
            }
            return "no " + method + " slot in " + type + "'s vtable";
        }

        static unsafe string NameOf(Il2CppMethodInfo* m)
        {
            return Marshal.PtrToStringAnsi(IL2CPP.il2cpp_method_get_name((IntPtr)m));
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Il2Cpp;
using Il2CppAlta.QuickAccessActions;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader.Utils;

namespace TabletUILib
{
    internal static class TabletWheel
    {
        sealed class Made
        {
            internal QuickAccessMenuController Wheel;
            internal List<UnityEngine.Object> Things = new List<UnityEngine.Object>();
        }

        static readonly List<TabletBubble> bubbles = new List<TabletBubble>();
        static readonly List<Made> made = new List<Made>();
        static readonly HashSet<int> done = new HashSet<int>();
        static TabletBubble apps;
        static Transform holder;
        static bool off;
        internal static TabletBubble Wheel = new TabletBubble("wheel", null);
        static bool proven;
        static TextRenderer labelSource;

        internal static TabletBubble Apps
        {
            get
            {
                if (apps == null) apps = Add("TabletUILib", "APPS");
                return apps;
            }
        }

        internal static TabletBubble Add(string name, string icon)
        {
            TabletBubble bubble = new TabletBubble(name, icon);
            bubbles.Add(bubble);
            return bubble;
        }

        static string GuardPath
        {
            get { return Path.Combine(Path.Combine(MelonEnvironment.UserDataDirectory, "TabletUILib"), "wheel.try"); }
        }

        static QuickAccessMenuAction[] Menus(QuickAccessMenuController wheel)
        {
            Il2CppReferenceArray<QuickAccessMenuAction> arr = wheel.quickAccessMenus;
            if (arr == null) return null;
            QuickAccessMenuAction[] list = new QuickAccessMenuAction[arr.Length];
            for (int i = 0; i < list.Length; i++) list[i] = arr[i];
            return list;
        }

        static Il2CppReferenceArray<QuickAccessMenuAction> NativeArray(IList<QuickAccessMenuAction> items)
        {
            Il2CppSystem.Array made = Il2CppSystem.Array.CreateInstance(Il2CppType.Of<QuickAccessMenuAction>(), items.Count);
            Il2CppReferenceArray<QuickAccessMenuAction> arr = new Il2CppReferenceArray<QuickAccessMenuAction>(made.Pointer);
            for (int i = 0; i < items.Count; i++) arr[i] = items[i];
            return arr;
        }

        static void SetMenus(QuickAccessMenuController wheel, IList<QuickAccessMenuAction> items)
        {
            wheel.quickAccessMenus = NativeArray(items);
        }

        static void RestoreMenus(QuickAccessMenuController wheel, QuickAccessMenuAction[] items)
        {
            SetMenus(wheel, items);
        }

        static void SetNested(NestingMenuAction nest, IList<QuickAccessMenuAction> items)
        {
            nest.nestedActions = NativeArray(items);
            if (nest.spawnedBubbles == null) nest.spawnedBubbles = new Il2CppSystem.Collections.Generic.List<QuickAccessMenuBubble>();
        }

        static NestingMenuAction AsNest(QuickAccessMenuAction a)
        {
            return a == null ? null : a.TryCast<NestingMenuAction>();
        }

        static GameObject PrefabOf(QuickAccessMenuAction a)
        {
            return a.prefab;
        }

        static void Name(QuickAccessMenuAction a, string name, GameObject prefab)
        {
            a.prefab = prefab;
            a.displayName = name;
        }

        static T Clone<T>(T original) where T : UnityEngine.Object
        {
            UnityEngine.Object copy = UnityEngine.Object.Instantiate((UnityEngine.Object)original);
            return copy == null ? null : copy.TryCast<T>();
        }

        static void NoteLabelSource(QuickAccessMenuController wheel)
        {
            if (labelSource == null) labelSource = wheel.CenteredTitleDisplay;
        }

        static bool Label(Transform parent, string label)
        {
            if (labelSource == null) return false;
            try
            {
                GameObject obj = Clone(labelSource.gameObject);
                obj.transform.SetParent(parent, false);
                obj.name = "TabletUILib label";
                obj.SetActive(true);
                obj.transform.localPosition = Vector3.zero;
                obj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                TextRenderer text = obj.GetComponent<TextRenderer>();
                text.Text = label;
                text.SetColor(Color.white);
                foreach (Renderer r in obj.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                return true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning("couldnt copy the wheel title for a label: " + e.Message);
                return false;
            }
        }

        static Transform Holder()
        {
            if (holder == null)
            {
                GameObject go = new GameObject("TabletUILib wheel icons");
                go.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(go);
                holder = go.transform;
            }
            return holder;
        }

        static GameObject MakeIcon(GameObject template, string label, Texture2D image, Made into)
        {
            if (template == null) return null;
            GameObject icon = Clone(template);
            icon.transform.SetParent(Holder(), false);
            into.Things.Add(icon);
            foreach (Renderer r in icon.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            if (image != null && Icons.Add(icon.transform, image)) return icon;
            if (Label(icon.transform, label)) return icon;
            foreach (Renderer r in icon.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            return icon;
        }

        static void Setup(QuickAccessMenuAction action, QuickAccessMenuAction template, string name, string label, Texture2D image, Made into)
        {
            action.name = "TabletUILib " + name;
            action.hideFlags = HideFlags.DontUnloadUnusedAsset;
            GameObject prefab = PrefabOf(template);
            GameObject icon = MakeIcon(prefab, string.IsNullOrEmpty(label) ? "?" : label, image, into);
            Name(action, name, icon != null ? icon : prefab);
            into.Things.Add(action);
        }

        static QuickAccessMenuAction MakeButton(QuickAccessMenuAction template, BubbleEntry entry, Made into)
        {
            TabletAction action = Actions.Make(entry);
            Setup(action, template, entry.Name, entry.Icon, entry.Picture, into);
            return action;
        }

        static NestingMenuAction MakeBubble(NestingMenuAction nest, QuickAccessMenuAction template, TabletBubble bubble, Made into)
        {
            NestingMenuAction root = Clone(nest);
            if (root == null) throw new InvalidOperationException("couldnt copy a submenu");
            Setup(root, template, bubble.Name, bubble.Icon, bubble.Picture, into);
            List<QuickAccessMenuAction> kids = new List<QuickAccessMenuAction>();
            foreach (BubbleEntry e in bubble.Entries) kids.Add(MakeEntry(nest, template, e, into));
            SetNested(root, kids);
            return root;
        }

        static QuickAccessMenuAction MakeEntry(NestingMenuAction nest, QuickAccessMenuAction template, BubbleEntry entry, Made into)
        {
            if (entry.Sub != null) return MakeBubble(nest, template, entry.Sub, into);
            return MakeButton(template, entry, into);
        }

        static bool Named(IEnumerable<QuickAccessMenuAction> list, string name)
        {
            foreach (QuickAccessMenuAction m in list)
                if (m != null && m.DisplayName == name) return true;
            return false;
        }

        static void Prune()
        {
            for (int i = made.Count - 1; i >= 0; i--)
            {
                if (made[i].Wheel != null) continue;
                foreach (UnityEngine.Object o in made[i].Things)
                {
                    TabletAction a = o as TabletAction;
                    if (a != null) Actions.Forget(a);
                    if (o != null) UnityEngine.Object.Destroy(o);
                }
                made.RemoveAt(i);
            }
        }

        static bool Guard()
        {
            if (proven) return true;
            string guard = GuardPath;
            if (File.Exists(guard))
            {
                off = true;
                MelonLogger.Error("the mod bubbles stopped the game last time (UserData/TabletUILib/wheel.try is still there), so they stay off. Delete that file to try again.");
                return false;
            }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(guard));
                File.WriteAllText(guard, "TabletUILib was adding its wheel bubbles.\n");
                return true;
            }
            catch (Exception e)
            {
                off = true;
                MelonLogger.Warning("the wheel safety marker could not be written, so the mod bubbles stay off this run: " + e.Message);
                return false;
            }
        }

        static void Unguard(bool worked)
        {
            if (proven) return;
            if (worked) proven = true;
            else off = true;
            try { File.Delete(GuardPath); }
            catch (Exception e) { MelonLogger.Warning("UserData/TabletUILib/wheel.try could not be deleted, so the next start keeps the mod bubbles off: " + e.Message); }
        }

        static void AddBubbles(QuickAccessMenuController wheel)
        {
            Prune();
            if (off || wheel == null || (bubbles.Count == 0 && Wheel.Entries.Count == 0)) return;
            int key = wheel.GetInstanceID();
            if (done.Contains(key)) return;
            Controller hand = wheel.Controller;
            PlayerController pc = hand == null ? null : hand.PlayerController;
            if (pc == null || !pc.IsLocalPlayer) return;
            QuickAccessMenuAction[] before = Menus(wheel);
            if (before == null || before.Length == 0) return;
            done.Add(key);
            NoteLabelSource(wheel);

            QuickAccessMenuAction template = before.FirstOrDefault(m => m != null);
            NestingMenuAction nest = null;
            foreach (QuickAccessMenuAction m in before)
            {
                nest = AsNest(m);
                if (nest != null) break;
            }
            if (nest == null)
            {
                MelonLogger.Warning("no submenu to copy so there are no mod bubbles");
                return;
            }

            List<TabletBubble> addBubbles = new List<TabletBubble>();
            List<string> names = new List<string>();
            foreach (TabletBubble b in bubbles)
            {
                if (b.Entries.Count == 0 || Named(before, b.Name) || names.Contains(b.Name)) continue;
                addBubbles.Add(b);
                names.Add(b.Name);
            }
            List<BubbleEntry> addEntries = new List<BubbleEntry>();
            foreach (BubbleEntry e in Wheel.Entries)
            {
                if (Named(before, e.Name) || names.Contains(e.Name)) continue;
                addEntries.Add(e);
                names.Add(e.Name);
            }
            if (names.Count == 0) return;
            if (!Guard()) return;

            Made into = new Made { Wheel = wheel };
            try
            {
                string why = Actions.Register();
                if (why != null) throw new InvalidOperationException(why);
                List<QuickAccessMenuAction> added = new List<QuickAccessMenuAction>();
                foreach (TabletBubble b in addBubbles) added.Add(MakeBubble(nest, template, b, into));
                foreach (BubbleEntry e in addEntries) added.Add(MakeEntry(nest, template, e, into));
                List<QuickAccessMenuAction> all = new List<QuickAccessMenuAction>(before);
                all.AddRange(added);
                SetMenus(wheel, all);
                made.Add(into);
                foreach (QuickAccessMenuAction a in added) a.InitializeForPlayer(pc.NetworkPlayer, false);
            }
            catch (Exception e)
            {
                try { RestoreMenus(wheel, before); }
                catch (Exception) { }
                made.Remove(into);
                foreach (UnityEngine.Object o in into.Things)
                {
                    TabletAction a = o as TabletAction;
                    if (a != null) Actions.Forget(a);
                    if (o != null) UnityEngine.Object.Destroy(o);
                }
                Unguard(false);
                MelonLogger.Warning("couldnt add the mod bubbles: " + e);
                return;
            }
            Unguard(true);
            foreach (string n in names) MelonLogger.Msg("added " + n + " to the wheel");
        }

        static void AfterInit(QuickAccessMenuController __instance)
        {
            try
            {
                AddBubbles(__instance);
            }
            catch (Exception e)
            {
                MelonLogger.Warning("couldnt add the mod bubbles: " + e.Message);
            }
        }

        internal static void Patch(HarmonyLib.Harmony harmony)
        {
            try
            {
                harmony.Patch(AccessTools.Method(typeof(QuickAccessMenuController), "InitializeControllerExtension"),
                    postfix: new HarmonyMethod(typeof(TabletWheel), nameof(AfterInit)));
            }
            catch (Exception e)
            {
                MelonLogger.Error("couldnt hook the wheel, there are no mod bubbles: " + e.Message);
            }
        }
    }
}

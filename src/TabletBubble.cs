using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using MelonLoader;
using UnityEngine;
using Il2Cpp;

namespace TabletUILib
{
    public class TabletBubble
    {
        internal string Name;
        internal string Icon;
        internal Texture2D Picture;
        internal List<BubbleEntry> Entries = new List<BubbleEntry>();
        internal string Needs;
        internal TabletBubble Parent;

        internal string Path
        {
            get { return Parent != null ? Parent.Path + "/" + Name : Name; }
        }

        internal string NeedsMod
        {
            get { return Needs ?? (Parent != null ? Parent.NeedsMod : null); }
        }

        internal IEnumerable<BubbleEntry> All
        {
            get { return Entries.SelectMany(e => e.Sub != null ? e.Sub.All : new[] { e }); }
        }

        internal TabletBubble(string name, string icon)
        {
            Name = name;
            Icon = string.IsNullOrEmpty(icon) ? "MOD" : icon;
        }

        internal static string ModOf(Assembly asm)
        {
            MelonAssembly loaded = MelonAssembly.LoadedAssemblies.FirstOrDefault(a => a.Assembly == asm);
            MelonBase melon = loaded != null ? loaded.LoadedMelons.FirstOrDefault() : null;
            if (melon == null) throw new InvalidOperationException("couldnt tell which mod this is, pass the mod name in");
            return melon.Info.Name;
        }

        public TabletBubble NeedsServer(string mod)
        {
            if (string.IsNullOrEmpty(mod)) throw new ArgumentNullException("mod");
            Needs = mod;
            return this;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public TabletBubble NeedsServer()
        {
            return NeedsServer(ModOf(Assembly.GetCallingAssembly()));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public TabletBubble Image(string resource, string entry = null)
        {
            if (string.IsNullOrEmpty(resource)) throw new ArgumentNullException("resource");
            BubbleEntry target = null;
            if (entry != null)
            {
                target = Entries.FirstOrDefault(e => e.Name == entry);
                if (target == null) throw new ArgumentException("no " + entry + " in " + Name + " yet, add it before giving it an image", "entry");
            }
            Texture2D tex = null;
            try { tex = Icons.Load(Assembly.GetCallingAssembly(), resource); }
            catch (Exception e) { MelonLogger.Warning("couldnt load " + resource + ", using the text label: " + e.Message); }
            if (tex == null) return this;
            if (target == null) Picture = tex;
            else if (target.Sub != null) target.Sub.Picture = tex;
            else target.Picture = tex;
            return this;
        }

        public TabletBubble Bubble(string name, string icon, Action<TabletBubble> fill)
        {
            if (fill == null) throw new ArgumentNullException("fill");
            TabletBubble sub = new TabletBubble(name, icon) { Parent = this };
            fill(sub);
            Entries.Add(new BubbleEntry { Name = name, Icon = sub.Icon, Sub = sub, Owner = this });
            return this;
        }

        public TabletBubble App(string name, string icon, Func<Page> home)
        {
            if (home == null) throw new ArgumentNullException("home");
            Entries.Add(new BubbleEntry { Name = name, Icon = icon, Home = home, Owner = this });
            return this;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public TabletBubble ServerApp(string name, string icon, Func<Page> home, string mod = null)
        {
            if (home == null) throw new ArgumentNullException("home");
            Entries.Add(new BubbleEntry { Name = name, Icon = icon, Home = home, Needs = mod ?? ModOf(Assembly.GetCallingAssembly()), Owner = this });
            return this;
        }

        public TabletBubble Action(string name, string icon, Action run)
        {
            if (run == null) throw new ArgumentNullException("run");
            Entries.Add(new BubbleEntry { Name = name, Icon = icon, Run = run, Owner = this });
            return this;
        }

        public TabletBubble ServerAction(string name, string icon, Action<Player> run, string role = null)
        {
            if (run == null) throw new ArgumentNullException("run");
            Entries.Add(new BubbleEntry { Name = name, Icon = icon, Server = run, Role = role, Owner = this });
            return this;
        }

        public TabletBubble Toggle(string name, string icon, Func<bool> get, Action<bool> set)
        {
            if (get == null || set == null) throw new ArgumentNullException(get == null ? "get" : "set");
            Entries.Add(new BubbleEntry { Name = name, Icon = icon, Run = () => set(!get()), Active = get, Owner = this });
            return this;
        }

        public TabletBubble Toggle(string name, string icon, MelonPreferences_Entry<bool> entry)
        {
            return Toggle(name, icon, () => entry.Value, v =>
            {
                entry.Value = v;
                try { MelonPreferences.Save(); }
                catch (Exception e) { MelonLogger.Warning("couldnt save " + entry.Identifier + ": " + e.Message); }
            });
        }

        public TabletBubble ServerToggle(string name, string icon, Func<Player, bool> get, Action<Player, bool> set, string role = null)
        {
            if (get == null || set == null) throw new ArgumentNullException(get == null ? "get" : "set");
            Entries.Add(new BubbleEntry { Name = name, Icon = icon, Server = p => set(p, !get(p)), ServerGet = get, Role = role, Owner = this });
            return this;
        }
    }
}

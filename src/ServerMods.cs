using System;
using System.Collections.Generic;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Il2Cpp;
using Il2CppAlta.Global;
using Il2CppAlta.Networking;
using Il2CppAlta.Networking.Servers;
using AltaStream = Il2CppAlta.Serialization.Stream;

namespace TabletUILib
{
    public static class ServerMods
    {
        const int Ask = 180;
        const int Reply = 181;
        const int Press = 182;
        const int States = 183;
        const int MaxList = 4096;

        static readonly object gate = new object();
        static HashSet<string> mods = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static HashSet<string> actions = new HashSet<string>();
        static readonly Dictionary<string, bool> states = new Dictionary<string, bool>();
        static readonly Dictionary<string, BubbleEntry> calls = new Dictionary<string, BubbleEntry>();
        static Connection server;
        static ConnectionChannel channel;
        static bool channelFound;
        static bool known;
        static int tries;
        static float nextAsk;
        static int wide;
        static SerializeConnectionMethod onReply;
        static SerializeConnectionMethod onStates;
        static SerializeConnectionMethod sending;
        static ConnectionEventHandler onGone;

        public static bool Known
        {
            get { lock (gate) return known; }
        }

        public static bool Has(string mod)
        {
            lock (gate) return known && mod != null && mods.Contains(mod);
        }

        public static bool Can(string id)
        {
            lock (gate) return known && id != null && actions.Contains(id);
        }

        public static bool State(string id)
        {
            lock (gate)
            {
                bool value;
                return id != null && states.TryGetValue(id, out value) && value;
            }
        }

        public static void On(string id, Action<Player> run, string role = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException("id");
            if (run == null) throw new ArgumentNullException("run");
            calls[id] = new BubbleEntry { Id = id, Server = run, Role = role };
        }

        public static void Toggle(string id, Func<Player, bool> get, Action<Player, bool> set, string role = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException("id");
            if (get == null || set == null) throw new ArgumentNullException(get == null ? "get" : "set");
            calls[id] = new BubbleEntry { Id = id, Server = p => set(p, !get(p)), ServerGet = get, Role = role };
        }

        public static void Call(string id)
        {
            Connection c = server;
            if (c == null || !Can(id)) return;
            string sent = id;
            if (Send(c, Press, (x, s) => s.SerializeString(ref sent, AltaStream.StringEncoding.UTF8)))
                MelonLogger.Msg("pressed server button " + id);
        }

        internal static void Start(HarmonyLib.Harmony harmony)
        {
            try
            {
                harmony.Patch(AccessTools.Method(typeof(ConnectToServerUtility), "SetupConnectionToServer", new[] { typeof(Connection) }),
                    postfix: new HarmonyMethod(typeof(ServerMods), nameof(AfterConnect)));
            }
            catch (Exception e)
            {
                MelonLogger.Error("couldnt hook the server connection, server buttons are off: " + e.Message);
            }
        }

        static void AfterConnect(Connection connection)
        {
            try { Attach(connection); }
            catch (Exception e) { MelonLogger.Warning("couldnt listen to the server: " + e.Message); }
        }

        static bool Same(Connection a, Connection b)
        {
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return ReferenceEquals(a, b);
            return a.Pointer == b.Pointer;
        }

        static void Attach(Connection c)
        {
            Forget();
            if (c == null) return;
            server = c;
            if (onReply == null) onReply = (Action<Connection, AltaStream>)OnReply;
            if (onStates == null) onStates = (Action<Connection, AltaStream>)OnStates;
            if (onGone == null) onGone = (Action<Connection>)OnGone;
            c.SetHandler((MessageType)Reply, onReply);
            c.SetHandler((MessageType)States, onStates);
            c.add_Disconnected(onGone);
        }

        static void OnGone(Connection c)
        {
            if (Same(c, server)) Forget();
        }

        static void Forget()
        {
            server = null;
            tries = 0;
            nextAsk = 0f;
            lock (gate)
            {
                known = false;
                mods = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                actions = new HashSet<string>();
                states.Clear();
            }
        }

        internal static void Tick()
        {
            Connection c = server;
            if (c == null || tries >= 5 || Time.unscaledTime < nextAsk || Known) return;
            try
            {
                if (c.IsDisposed || !c.IsApproved || Player.Current == null) return;
            }
            catch (Exception)
            {
                return;
            }
            if (!WideTypes()) return;
            tries++;
            nextAsk = Time.unscaledTime + 3f;
            Send(c, Ask, (x, s) => { });
        }

        static bool WideTypes()
        {
            if (wide == 0)
            {
                string detail;
                wide = Wide.Check(out detail) ? 1 : -1;
                if (wide < 0) MelonLogger.Warning("server buttons are off: " + detail);
            }
            return wide > 0;
        }

        static bool Send(Connection c, int type, Action<Connection, AltaStream> write)
        {
            try
            {
                if (c.IsDisposed) return false;
                FindChannel();
                sending = write;
                return c.Send(channel, (MessageType)type, sending);
            }
            catch (Exception e)
            {
                MelonLogger.Warning("couldnt send to the server: " + e.Message);
                return false;
            }
        }

        static void FindChannel()
        {
            if (channelFound) return;
            channelFound = true;
            try
            {
                ConnectionChannel best = null;
                foreach (ConnectionChannel ch in GlobalSettings<NetworkingSettings>.Instance.Channels)
                {
                    if (ch == null || !ch.IsReliable) continue;
                    if (best == null || ch.MaximumSendInterval < best.MaximumSendInterval) best = ch;
                }
                channel = best;
            }
            catch (Exception e)
            {
                MelonLogger.Warning("no reliable channel found, using the default one: " + e.Message);
            }
        }

        static List<string> Read(AltaStream s)
        {
            int count = 0;
            s.SerializeInteger(ref count);
            if (count < 0 || count > MaxList) throw new InvalidOperationException("list of " + count);
            List<string> list = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                string item = "";
                s.SerializeString(ref item, AltaStream.StringEncoding.UTF8);
                list.Add(item ?? "");
            }
            return list;
        }

        static void OnReply(Connection c, AltaStream s)
        {
            try
            {
                List<string> names = Read(s);
                List<string> ids = Read(s);
                lock (gate)
                {
                    mods = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
                    actions = new HashSet<string>(ids);
                    known = true;
                }
                MelonLogger.Msg("server has " + names.Count + " mods and " + ids.Count + " server buttons");
            }
            catch (Exception e)
            {
                MelonLogger.Warning("couldnt read what the server has: " + e.Message);
            }
        }

        static void OnStates(Connection c, AltaStream s)
        {
            try
            {
                int count = 0;
                s.SerializeInteger(ref count);
                if (count < 0 || count > MaxList) return;
                for (int i = 0; i < count; i++)
                {
                    string key = "";
                    int on = 0;
                    s.SerializeString(ref key, AltaStream.StringEncoding.UTF8);
                    s.SerializeInteger(ref on);
                    if (key == null) continue;
                    lock (gate) states[key] = on != 0;
                }
            }
            catch (Exception e)
            {
                MelonLogger.Warning("couldnt read the server button states: " + e.Message);
            }
        }
    }
}

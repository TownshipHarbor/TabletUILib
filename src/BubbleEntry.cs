using System;
using UnityEngine;
using Il2Cpp;

namespace TabletUILib
{
    internal class BubbleEntry
    {
        public string Name;
        public string Icon;
        public Texture2D Picture;
        public Func<Page> Home;
        public Action Run;
        public Func<bool> Active;
        public TabletBubble Owner;
        public TabletBubble Sub;
        public Action<Player> Server;
        public Func<Player, bool> ServerGet;
        public string Role;
        public string Needs;
        string id;

        public string Id
        {
            get { return id ?? (Owner.Path + "/" + Name); }
            set { id = value; }
        }
    }
}

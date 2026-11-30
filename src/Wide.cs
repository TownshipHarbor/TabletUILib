using System;
using System.Collections.Generic;

namespace TabletUILib
{
    internal static class Wide
    {
        const long AnchorExport = 0x15F46AC;
        const long ReadSite = 0x1D8768C;
        const long WriteSite = 0x19C9DDC;
        const uint Bits8 = 0x52800102, Bits5 = 0x528000A2, SlotCall = 0xA95C8D09;
        static readonly List<long[]> Mapped = new List<long[]>();

        internal static bool Check(out string detail)
        {
            try
            {
                IntPtr lib, anchor;
                if (!System.Runtime.InteropServices.NativeLibrary.TryLoad("libil2cpp.so", typeof(Wide).Assembly, null, out lib)
                    || !System.Runtime.InteropServices.NativeLibrary.TryGetExport(lib, "il2cpp_object_get_virtual_method", out anchor))
                {
                    detail = "libil2cpp.so was not found";
                    return false;
                }
                long b = (long)anchor - AnchorExport;
                if (!Ranges((long)anchor))
                {
                    detail = "the game's memory map was not found";
                    return false;
                }
                foreach (long at in new long[] { b + ReadSite, b + WriteSite })
                    if (!Readable(at) || !Readable(at + 4))
                    {
                        detail = "this is not the game build TabletUILib knows (main-1.7.2.1.42203)";
                        return false;
                    }
                uint read = Word(b + ReadSite), write = Word(b + WriteSite);
                if (Word(b + ReadSite + 4) != SlotCall || Word(b + WriteSite + 4) != SlotCall
                    || (read != Bits8 && read != Bits5) || (write != Bits8 && write != Bits5))
                {
                    detail = "this is not the game build TabletUILib knows (main-1.7.2.1.42203)";
                    return false;
                }
                if (read != Bits8 || write != Bits8)
                {
                    detail = read == write ? "this game is not patched for 8-bit message types (the Quest bridge build has it)"
                        : "only the " + (read == Bits8 ? "reading" : "writing") + " side is patched for 8-bit message types";
                    return false;
                }
                detail = "";
                return true;
            }
            catch (Exception e)
            {
                detail = "the check failed: " + e.GetType().Name + ": " + e.Message;
                return false;
            }
        }

        static uint Word(long at)
        {
            return (uint)System.Runtime.InteropServices.Marshal.ReadInt32((IntPtr)at);
        }

        static bool Ranges(long anchor)
        {
            Mapped.Clear();
            string owner = null;
            List<string[]> lines = new List<string[]>();
            foreach (string raw in System.IO.File.ReadAllLines("/proc/self/maps"))
            {
                string[] f = raw.Split(new char[] { ' ' }, 6, StringSplitOptions.RemoveEmptyEntries);
                if (f.Length < 6) continue;
                int dash = f[0].IndexOf('-');
                if (dash <= 0) continue;
                long lo = Convert.ToInt64(f[0].Substring(0, dash), 16), hi = Convert.ToInt64(f[0].Substring(dash + 1), 16);
                string path = f[5].Trim();
                lines.Add(new string[] { lo.ToString(), hi.ToString(), f[1], path });
                if (anchor >= lo && anchor < hi) owner = path;
            }
            if (string.IsNullOrEmpty(owner)) return false;
            foreach (string[] l in lines)
                if (l[3] == owner && l[2].Length > 0 && l[2][0] == 'r') Mapped.Add(new long[] { long.Parse(l[0]), long.Parse(l[1]) });
            return Mapped.Count > 0;
        }

        static bool Readable(long at)
        {
            foreach (long[] r in Mapped)
                if (at >= r[0] && at + 4 <= r[1]) return true;
            return false;
        }
    }
}

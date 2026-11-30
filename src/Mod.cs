using System;
using MelonLoader;
using TabletUILib;

[assembly: MelonInfo(typeof(TabletUIMod), "TabletUILib", TabletUIMod.Version, "Smoothie, ported by Shadow")]
[assembly: MelonGame("Alta", "Att_Quest")]

namespace TabletUILib
{
    public class TabletUIMod : MelonMod
    {
        public const string Version = "1.2.0";

        public override void OnInitializeMelon()
        {
            TabletUI.Patch(HarmonyInstance);
            TabletWheel.Patch(HarmonyInstance);
            ServerMods.Start(HarmonyInstance);
            MelonLogger.Msg("tabletuilib " + Version + " loaded");
        }

        public override void OnLateInitializeMelon()
        {
            foreach (MelonBase m in MelonBase.RegisteredMelons)
            {
                if (m != this && m.Info != null && m.Info.Name == "TabletUILib")
                    MelonLogger.Warning("another TabletUILib (" + m.Info.Version + ") is loaded too, keep only one in Mods");
            }
        }

        public override void OnUpdate()
        {
            try
            {
                TabletUI.Tick();
                ServerMods.Tick();
            }
            catch (Exception e)
            {
                MelonLogger.Error(e);
            }
        }
    }
}

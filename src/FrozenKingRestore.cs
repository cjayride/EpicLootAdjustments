using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace Cjayride.EpicLootAdjustments
{
    /// <summary>
    /// Creature Level Control deletes vanilla Frozen King from DN_Bossroom. Put him back.
    /// </summary>
    internal static class FrozenKingRestore
    {
        internal static ConfigEntry<bool> Enable;
        static Harmony _harmony;

        internal static void Bind(ConfigFile config, Harmony harmony)
        {
            _harmony = harmony;
            Enable = config.Bind(
                "Vanilla Frozen King",
                "Keep Frozen King in Deep North boss room",
                true,
                "Creature Level Control removes the vanilla Frozen King from DN_Bossroom. When true, that strip is undone so the last Deep North dungeon boss can spawn.");
        }

        internal static void UnpatchCllc()
        {
            if (Enable == null || !Enable.Value || _harmony == null)
            {
                return;
            }

            MethodInfo setup = AccessTools.Method(typeof(ZoneSystem), "SetupLocations");
            if (setup == null)
            {
                Plugin.Log.LogWarning("Frozen King: ZoneSystem.SetupLocations not found.");
                return;
            }

            _harmony.Unpatch(setup, HarmonyPatchType.Postfix, "org.bepinex.plugins.creaturelevelcontrol");
            Plugin.Log.LogInfo("Frozen King: stopped Creature Level Control from stripping DN_Bossroom.");
        }
    }
}

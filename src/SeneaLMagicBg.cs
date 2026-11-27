using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.EpicLootAdjustments
{
    // SeneaL UI prefixes EpicLoot.API.ApplyMagicItemBackground so its inventory
    // grid does not draw Epic Loot's magic-item backdrop on top of SeneaL slots.
    // That prefix is still valid on Epic Loot 0.16 (same signature), but SeneaL's
    // vanilla-check table was hashed against 0.15.1 and reports a fault.
    // Take over the prefix so SeneaL no longer owns the stale table entry.
    public static class SeneaLMagicBg
    {
        const string SeneaLHarmonyId = "seneaL.valheim.ui";
        const string ExpectedHash = "8195d54f5464336e";

        static Harmony _harmony;
        static bool _adopted;
        static FieldInfo _seneaLActive;

        public static void TryPatch(Harmony harmony)
        {
            _harmony = harmony;
            Type api = AccessTools.TypeByName("EpicLoot.API");
            MethodInfo apply = api == null ? null : AccessTools.Method(api, "ApplyMagicItemBackground");
            if (apply == null)
            {
                return;
            }

            Type hooks = AccessTools.TypeByName("SeneaLUI.Mods.EnchantHooks");
            if (hooks == null)
            {
                return;
            }

            Type plugin = AccessTools.TypeByName("SeneaLUI.Plugin");
            _seneaLActive = plugin == null ? null : AccessTools.Field(plugin, "Active");

            MethodInfo probe = AccessTools.Method(hooks, "Probe");
            if (probe != null)
            {
                harmony.Patch(probe, postfix: new HarmonyMethod(typeof(SeneaLMagicBg), nameof(AfterSeneaLProbe)));
            }

            Type check = AccessTools.TypeByName("SeneaLUI.Core.VanillaCheck");
            MethodInfo run = check == null ? null : AccessTools.Method(check, "Run");
            MethodInfo hash = check == null ? null : AccessTools.Method(check, "Hash");
            if (run != null)
            {
                harmony.Patch(run, prefix: new HarmonyMethod(typeof(SeneaLMagicBg), nameof(BeforeVanillaRun)));
            }

            if (hash != null)
            {
                harmony.Patch(hash, prefix: new HarmonyMethod(typeof(SeneaLMagicBg), nameof(UseExpectedHash)));
            }

            Type faults = AccessTools.TypeByName("SeneaLUI.Core.Faults");
            MethodInfo report = faults == null ? null : AccessTools.Method(faults, "Report");
            if (report != null)
            {
                harmony.Patch(report, prefix: new HarmonyMethod(typeof(SeneaLMagicBg), nameof(SkipStaleReport)));
            }

            Adopt();
            Plugin.Log.LogInfo("SeneaL magic-item background skip is owned by EpicLootAdjustments (Epic Loot 0.16).");
        }

        public static void AfterSeneaLProbe()
        {
            Adopt();
        }

        public static void BeforeVanillaRun()
        {
            Adopt();
        }

        static void Adopt()
        {
            if (_harmony == null)
            {
                return;
            }

            Type api = AccessTools.TypeByName("EpicLoot.API");
            MethodInfo apply = api == null ? null : AccessTools.Method(api, "ApplyMagicItemBackground");
            if (apply == null)
            {
                return;
            }

            try
            {
                _harmony.Unpatch(apply, HarmonyPatchType.Prefix, SeneaLHarmonyId);
            }
            catch (Exception)
            {
            }

            if (_adopted)
            {
                return;
            }

            _harmony.Patch(apply, prefix: new HarmonyMethod(typeof(SeneaLMagicBg), nameof(NoMagicBackground)));
            _adopted = true;
        }

        // Same skip as SeneaLUI.Mods.EnchantHooks.NoMagicBackground.
        public static bool NoMagicBackground(GameObject slotRoot, bool inventoryGrid, ref bool __result)
        {
            if (!SeneaLUiOn() || !inventoryGrid || slotRoot == null || slotRoot.GetComponent<InventoryElement>() == null)
            {
                return true;
            }

            __result = true;
            return false;
        }

        static bool SeneaLUiOn()
        {
            if (_seneaLActive == null)
            {
                return true;
            }

            try
            {
                return (bool)_seneaLActive.GetValue(null);
            }
            catch (Exception)
            {
                return true;
            }
        }

        public static bool UseExpectedHash(MethodBase m, ref string __result)
        {
            if (m == null || m.Name != "ApplyMagicItemBackground")
            {
                return true;
            }

            __result = ExpectedHash;
            return false;
        }

        public static bool SkipStaleReport(string where, string text, string detail)
        {
            string blob = (where ?? "") + " " + (text ?? "") + " " + (detail ?? "");
            return blob.IndexOf("ApplyMagicItemBackground", StringComparison.Ordinal) < 0;
        }
    }
}

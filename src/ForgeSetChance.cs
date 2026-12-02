using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace Cjayride.EpicLootAdjustments
{
    /// <summary>
    /// Higher legendary-set roll chance when enchanting at the forge; mob drops keep EpicLoot's Set Item Drop Chance.
    /// </summary>
    static class ForgeSetChance
    {
        static ConfigEntry<bool> Enabled;
        static ConfigEntry<float> ForgeChance;

        [ThreadStatic]
        static int _forgeDepth;

        [ThreadStatic]
        static float? _savedSetChance;

        static MemberInfo _setChanceMember;
        static MethodInfo _rollUnique;

        public static void Bind(ConfigFile config)
        {
            Enabled = config.Bind(
                "Balance",
                "ForgeSetItemChanceEnabled",
                true,
                "When true, enchanting at the forge uses Forge Set Item Chance for rolling a legendary set piece instead of Epic Loot's global Set Item Drop Chance.");
            ForgeChance = config.Bind(
                "Balance",
                "Forge Set Item Chance",
                0.25f,
                "Chance (0–1) that a Legendary+ enchant at the forge becomes a set piece when one fits the item. Drops and identify scrolls still use RandyKnapp's Set Item Drop Chance.");
        }

        public static void TryPatch(Harmony harmony)
        {
            Type roller = AccessTools.TypeByName("EpicLoot.LootRoller");
            _rollUnique = roller == null ? null : AccessTools.Method(roller, "RollUniqueInfo");
            Type elConfig = AccessTools.TypeByName("EpicLoot.Config.ELConfig");
            _setChanceMember = elConfig == null ? null : (MemberInfo)AccessTools.Field(elConfig, "SetItemDropChance")
                ?? AccessTools.Property(elConfig, "SetItemDropChance");

            Type enchantUi = AccessTools.TypeByName("EpicLoot.CraftingV2.EnchantingUIController");
            MethodInfo enchant = enchantUi == null
                ? null
                : AccessTools.Method(enchantUi, "EnchantItemAndReturnSuccessDialog");

            if (_rollUnique == null || _setChanceMember == null || enchant == null)
            {
                Plugin.Log.LogWarning("Forge set chance: Epic Loot methods not found; feature off.");
                return;
            }

            harmony.Patch(
                enchant,
                prefix: new HarmonyMethod(typeof(ForgeSetChance), nameof(BeginForgeEnchant)),
                finalizer: new HarmonyMethod(typeof(ForgeSetChance), nameof(EndForgeEnchant)));
            harmony.Patch(
                _rollUnique,
                prefix: new HarmonyMethod(typeof(ForgeSetChance), nameof(BeforeRollUnique)),
                finalizer: new HarmonyMethod(typeof(ForgeSetChance), nameof(AfterRollUnique)));
            Plugin.Log.LogInfo("Forge set chance: " + (ForgeChance.Value * 100f) + "% at forge (drops unchanged).");
        }

        static void BeginForgeEnchant()
        {
            _forgeDepth++;
        }

        static Exception EndForgeEnchant(Exception __exception)
        {
            if (_forgeDepth > 0)
            {
                _forgeDepth--;
            }

            return __exception;
        }

        static void BeforeRollUnique()
        {
            if (!Enabled.Value || _forgeDepth <= 0 || _setChanceMember == null)
            {
                return;
            }

            object entry = GetMemberValue(_setChanceMember);
            if (entry == null)
            {
                return;
            }

            PropertyInfo valueProp = entry.GetType().GetProperty("Value");
            if (valueProp == null)
            {
                return;
            }

            _savedSetChance = valueProp.GetValue(entry) is float f ? f : (float?)null;
            valueProp.SetValue(entry, ForgeChance.Value);
        }

        static Exception AfterRollUnique(Exception __exception)
        {
            if (!_savedSetChance.HasValue || _setChanceMember == null)
            {
                return __exception;
            }

            try
            {
                object entry = GetMemberValue(_setChanceMember);
                if (entry != null)
                {
                    PropertyInfo valueProp = entry.GetType().GetProperty("Value");
                    valueProp?.SetValue(entry, _savedSetChance.Value);
                }
            }
            finally
            {
                _savedSetChance = null;
            }

            return __exception;
        }

        static object GetMemberValue(MemberInfo member)
        {
            if (member is FieldInfo field)
            {
                return field.GetValue(null);
            }

            return (member as PropertyInfo)?.GetValue(null);
        }
    }
}
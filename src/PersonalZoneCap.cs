using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Cjayride.EpicLootAdjustments
{
    // Ashlands / Deep North magic gear is capped at Plains (pre-Mistlands) until
    // this player personally has the Queen key. Materials and non-gear are unchanged.
    static class PersonalZoneCap
    {
        static ConfigEntry<bool> Enabled;
        static ConfigEntry<bool> CapAshlands;
        static ConfigEntry<bool> CapDeepNorth;
        static ConfigEntry<string> RequiredKey;
        static ConfigEntry<int> CapTier;

        public static void Bind(ConfigFile config)
        {
            Enabled = config.Bind(
                "Personal Zone Cap",
                "Enabled",
                true,
                "In gated late biomes, magic gear drops are capped at CapTier until this player has RequiredKey (personal unique key, not the world global).");
            CapAshlands = config.Bind(
                "Personal Zone Cap",
                "Cap Ashlands",
                true,
                "Apply the personal cap to drops in Ashlands.");
            CapDeepNorth = config.Bind(
                "Personal Zone Cap",
                "Cap Deep North",
                true,
                "Apply the personal cap to drops in Deep North.");
            RequiredKey = config.Bind(
                "Personal Zone Cap",
                "Required unique key",
                "defeated_queen",
                "Personal Player.HaveUniqueKey. Vanilla Queen is defeated_queen.");
            CapTier = config.Bind(
                "Personal Zone Cap",
                "Cap tier",
                LootMappings.PlainsTier,
                new ConfigDescription(
                    "Max gear biome tier while gated. 5 is Plains (pre-Mistlands). Meadows=1 … Deep North=8.",
                    new AcceptableValueRange<int>(1, 8)));
        }

        public static int Clamp(int maxTier, Vector3 position, Player player)
        {
            if (Enabled == null || !Enabled.Value || maxTier <= 0)
            {
                return maxTier;
            }

            if (!ZoneContext.TryZone(position, out int biomeTier, out string biome))
            {
                return maxTier;
            }

            string key = biome == null ? "" : biome.Replace(" ", "").Replace("_", "");
            bool ash = key.Equals("ashlands", StringComparison.OrdinalIgnoreCase);
            bool deep = key.Equals("deepnorth", StringComparison.OrdinalIgnoreCase);
            if (ash && !CapAshlands.Value)
            {
                return maxTier;
            }

            if (deep && !CapDeepNorth.Value)
            {
                return maxTier;
            }

            if (!ash && !deep)
            {
                return maxTier;
            }

            if (HasKey(player))
            {
                return maxTier;
            }

            int cap = CapTier.Value;
            if (cap < 1)
            {
                cap = LootMappings.PlainsTier;
            }

            return maxTier > cap ? cap : maxTier;
        }

        public static Player PlayerForDrop(Character creature, Vector3 position)
        {
            if (creature != null)
            {
                try
                {
                    HitData last = creature.m_lastHit;
                    Character attacker = last != null ? last.GetAttacker() : null;
                    if (attacker is Player killer)
                    {
                        return killer;
                    }
                }
                catch (Exception)
                {
                }
            }

            Player local = Player.m_localPlayer;
            if (local != null)
            {
                return local;
            }

            try
            {
                return Player.GetClosestPlayer(position, 80f);
            }
            catch (Exception)
            {
                return null;
            }
        }

        static bool HasKey(Player player)
        {
            if (player == null || RequiredKey == null || string.IsNullOrEmpty(RequiredKey.Value))
            {
                return false;
            }

            try
            {
                return player.HaveUniqueKey(RequiredKey.Value);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}

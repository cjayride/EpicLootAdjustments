using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.EpicLootAdjustments
{
    // Keeps HUD stars and CLLC star scaling/tint. Turns off extra star-level
    // particle/light children on the model (vanilla LevelEffects enable-objects).
    public static class StarFx
    {
        public static ConfigEntry<bool> StripStarParticles;

        public static void Bind(ConfigFile config)
        {
            StripStarParticles = config.Bind(
                "Creature Stars",
                "StripStarParticles",
                false,
                "Keep star count on the HUD and CLLC size/tint. Disable extra glow/particle children vanilla turns on for starred creatures. Combat and loot stars are unchanged.");
        }
    }

    [HarmonyPatch(typeof(LevelEffects), nameof(LevelEffects.SetupLevelVisualization))]
    [HarmonyPriority(Priority.Last)]
    static class StarFxLevelPatch
    {
        static void Postfix(LevelEffects __instance)
        {
            if (StarFx.StripStarParticles == null || !StarFx.StripStarParticles.Value || __instance == null)
            {
                return;
            }

            List<LevelEffects.LevelSetup> setups = __instance.m_levelSetups;
            if (setups == null)
            {
                return;
            }

            for (int i = 0; i < setups.Count; i++)
            {
                GameObject extra = setups[i].m_enableObject;
                if (extra == null)
                {
                    continue;
                }

                Strip(extra);
            }
        }

        static void Strip(GameObject root)
        {
            ParticleBufferClearAndFill(root);
        }

        static readonly List<ParticleSystem> Particles = new List<ParticleSystem>();
        static readonly List<Light> Lights = new List<Light>();

        static void ParticleBufferClearAndFill(GameObject root)
        {
            Particles.Clear();
            root.GetComponentsInChildren(true, Particles);
            for (int i = 0; i < Particles.Count; i++)
            {
                ParticleSystem system = Particles[i];
                if (system == null)
                {
                    continue;
                }

                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var emission = system.emission;
                emission.enabled = false;
                system.gameObject.SetActive(false);
            }

            Lights.Clear();
            root.GetComponentsInChildren(true, Lights);
            for (int i = 0; i < Lights.Count; i++)
            {
                if (Lights[i] != null)
                {
                    Lights[i].enabled = false;
                }
            }
        }
    }
}

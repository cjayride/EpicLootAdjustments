using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.EpicLootAdjustments
{
    // CLLC elemental infusions stay on (damage, name, color). This only thins the
    // cloned "infusion flames" particle prefab that wraps every infused creature.
    public static class CllcInfusionFx
    {
        static readonly List<ParticleSystem> ParticleBuffer = new List<ParticleSystem>();
        static readonly List<Light> LightBuffer = new List<Light>();
        static readonly string[] SmokeHints = { "smoke", "mist", "fog", "dust", "steam", "puff", "cloud" };

        public static ConfigEntry<bool> ReduceVisuals;
        public static ConfigEntry<bool> DisableFlames;

        public static void Bind(ConfigFile config)
        {
            ReduceVisuals = config.Bind(
                "Creature Infusions",
                "ReduceInfusionVisuals",
                true,
                "Thin Creature Level & Control infusion flame particles (kill smoke, cap particle counts, skip Chaos recolor). Infusion combat effects are unchanged.");
            DisableFlames = config.Bind(
                "Creature Infusions",
                "DisableInfusionFlames",
                false,
                "Remove the infusion flame object entirely. Infusion damage and name tags still apply. Stronger FPS win than ReduceInfusionVisuals.");
        }

        public static void TryPatch(Harmony harmony)
        {
            Type cllc = AccessTools.TypeByName("CreatureLevelControl.CreatureLevelControl");
            if (cllc == null)
            {
                Plugin.Log.LogInfo("Creature Level & Control is not loaded. Infusion visuals are unchanged.");
                return;
            }

            MethodInfo attach = AccessTools.Method(cllc, "AttachInfusionFlames", new[] { typeof(Character) });
            if (attach == null)
            {
                Plugin.Log.LogWarning("CLLC AttachInfusionFlames was not found. Infusion visuals are unchanged.");
                return;
            }

            harmony.Patch(attach, postfix: new HarmonyMethod(typeof(CllcInfusionFx), nameof(AfterAttach)));

            Type chaos = AccessTools.Inner(cllc, "ChaosInfusion");
            MethodInfo update = chaos != null ? AccessTools.Method(chaos, "Update") : null;
            if (update != null)
            {
                harmony.Patch(update, prefix: new HarmonyMethod(typeof(CllcInfusionFx), nameof(SkipChaosRecolor)));
            }

            Plugin.Log.LogInfo("CLLC infusion flame visuals will be reduced.");
        }

        public static void AfterAttach(Character character)
        {
            if (character == null)
            {
                return;
            }

            Transform flames = character.transform.Find("infusion flames");
            if (flames == null)
            {
                return;
            }

            if (DisableFlames != null && DisableFlames.Value)
            {
                UnityEngine.Object.Destroy(flames.gameObject);
                return;
            }

            if (ReduceVisuals == null || !ReduceVisuals.Value)
            {
                return;
            }

            Trim(flames.gameObject);
        }

        public static bool SkipChaosRecolor()
        {
            if (DisableFlames != null && DisableFlames.Value)
            {
                return false;
            }

            return ReduceVisuals == null || !ReduceVisuals.Value;
        }

        static void Trim(GameObject root)
        {
            ParticleBuffer.Clear();
            root.GetComponentsInChildren(true, ParticleBuffer);
            for (int i = 0; i < ParticleBuffer.Count; i++)
            {
                ParticleSystem system = ParticleBuffer[i];
                if (system == null)
                {
                    continue;
                }

                string name = system.gameObject.name ?? "";
                if (ContainsAny(name, SmokeHints))
                {
                    system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var emission = system.emission;
                    emission.enabled = false;
                    system.gameObject.SetActive(false);
                    continue;
                }

                var main = system.main;
                if (main.maxParticles > 12)
                {
                    main.maxParticles = 12;
                }

                var emit = system.emission;
                if (emit.rateOverTime.constant > 4f)
                {
                    emit.rateOverTime = 4f;
                }

                var trails = system.trails;
                trails.enabled = false;

                var lights = system.lights;
                lights.enabled = false;
            }

            LightBuffer.Clear();
            root.GetComponentsInChildren(true, LightBuffer);
            for (int i = 0; i < LightBuffer.Count; i++)
            {
                if (LightBuffer[i] != null)
                {
                    LightBuffer[i].enabled = false;
                }
            }
        }

        static bool ContainsAny(string name, string[] parts)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                if (name.IndexOf(parts[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

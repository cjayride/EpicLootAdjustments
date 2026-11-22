using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.EpicLootAdjustments
{
    // Thins Epic Loot magic-item drop beams. Beams still spawn so loot is visible.
    public static class LootBeamFx
    {
        static readonly List<ParticleSystem> ParticleBuffer = new List<ParticleSystem>();
        static readonly List<Light> LightBuffer = new List<Light>();
        static readonly HashSet<int> Touched = new HashSet<int>();
        const int TouchedCap = 4096;
        static FieldInfo BeamField;

        public static ConfigEntry<bool> ReduceBeams;

        public static void Bind(ConfigFile config)
        {
            ReduceBeams = config.Bind(
                "Loot Beams",
                "ReduceLootBeams",
                false,
                "Thin Epic Loot magic-item drop beams (fewer particles, dimmer lights, shorter column). Beams still show so enchanted drops are visible. Off restores stock Epic Loot beams.");
        }

        public static void TryPatch(Harmony harmony)
        {
            Type type = AccessTools.TypeByName("EpicLoot.LootBeams.LootBeam");
            if (type == null)
            {
                Plugin.Log.LogInfo("EpicLoot LootBeam was not found. Drop beams are unchanged.");
                return;
            }

            MethodInfo update = AccessTools.Method(type, "Update");
            if (update == null)
            {
                Plugin.Log.LogWarning("EpicLoot LootBeam.Update was not found. Drop beams are unchanged.");
                return;
            }

            BeamField = AccessTools.Field(type, "_beam");
            harmony.Patch(update, postfix: new HarmonyMethod(typeof(LootBeamFx), nameof(AfterUpdate)));
            Plugin.Log.LogInfo("EpicLoot loot beams will be reduced.");
        }

        public static void AfterUpdate(object __instance)
        {
            if (ReduceBeams == null || !ReduceBeams.Value || __instance == null || BeamField == null)
            {
                return;
            }

            var beam = BeamField.GetValue(__instance) as GameObject;
            if (beam == null)
            {
                return;
            }

            int id = beam.GetInstanceID();
            if (Touched.Contains(id))
            {
                return;
            }

            if (Touched.Count >= TouchedCap)
            {
                Touched.Clear();
            }

            Touched.Add(id);
            Trim(beam);
        }

        static void Trim(GameObject root)
        {
            Vector3 scale = root.transform.localScale;
            root.transform.localScale = new Vector3(scale.x * 0.45f, scale.y * 0.55f, scale.z * 0.45f);

            ParticleBuffer.Clear();
            root.GetComponentsInChildren(true, ParticleBuffer);
            for (int i = 0; i < ParticleBuffer.Count; i++)
            {
                ParticleSystem system = ParticleBuffer[i];
                if (system == null)
                {
                    continue;
                }

                var main = system.main;
                if (main.maxParticles > 16)
                {
                    main.maxParticles = 16;
                }

                var emit = system.emission;
                if (emit.rateOverTime.constant > 6f)
                {
                    emit.rateOverTime = 6f;
                }

                var lights = system.lights;
                lights.enabled = false;
            }

            LightBuffer.Clear();
            root.GetComponentsInChildren(true, LightBuffer);
            for (int i = 0; i < LightBuffer.Count; i++)
            {
                Light light = LightBuffer[i];
                if (light == null)
                {
                    continue;
                }

                light.intensity *= 0.2f;
                if (light.range > 2f)
                {
                    light.range = 2f;
                }
            }
        }
    }
}

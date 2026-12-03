using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;

namespace Cjayride.EpicLootAdjustments
{
    /// <summary>
    /// CLLC 5.0.x writes boss affixes in setAffixBossZDO without null-checking ZNetView/ZDO,
    /// which spams NullReferenceException (and can leave checkCreaturesAfterSpawn uncleared).
    /// </summary>
    internal static class CllcBossAffixZdoGuard
    {
        static FieldInfo _spawnQueue;

        internal static void TryPatch(Harmony harmony)
        {
            Type api = AccessTools.TypeByName("CreatureLevelControl.API");
            Type affix = AccessTools.TypeByName("CreatureLevelControl.BossAffix");
            if (api == null || affix == null)
            {
                return;
            }

            MethodInfo zdoWrite = AccessTools.Method(api, "setAffixBossZDO", new[] { typeof(Character), affix });
            if (zdoWrite == null)
            {
                Plugin.Log.LogWarning("CLLC setAffixBossZDO was not found; boss affix ZDO guard skipped.");
                return;
            }

            harmony.Patch(zdoWrite, prefix: new HarmonyMethod(typeof(CllcBossAffixZdoGuard), nameof(SetAffixZdoPrefix)));

            Type cllc = AccessTools.TypeByName("CreatureLevelControl.CreatureLevelControl");
            if (cllc != null)
            {
                _spawnQueue = AccessTools.Field(cllc, "checkCreaturesAfterSpawn");
                Type spawnPatch = AccessTools.Inner(cllc, "PatchSpawnLevelSpawnSystem");
                MethodInfo spawnPostfix = spawnPatch != null ? AccessTools.Method(spawnPatch, "Postfix") : null;
                if (spawnPostfix != null)
                {
                    harmony.Patch(spawnPostfix, finalizer: new HarmonyMethod(typeof(CllcBossAffixZdoGuard), nameof(SpawnPostfixFinalizer)));
                }
            }

            Plugin.Log.LogInfo("CLLC boss affix ZDO guard applied.");
        }

        static bool SetAffixZdoPrefix(Character character)
        {
            if (character == null)
            {
                return false;
            }

            ZNetView nview = character.m_nview;
            if (nview == null)
            {
                nview = character.GetComponent<ZNetView>();
            }

            if (nview == null || !nview.IsValid())
            {
                return false;
            }

            return nview.GetZDO() != null;
        }

        static Exception SpawnPostfixFinalizer(Exception __exception)
        {
            if (__exception != null)
            {
                ClearSpawnQueue();
            }

            return __exception;
        }

        static void ClearSpawnQueue()
        {
            if (_spawnQueue == null)
            {
                return;
            }

            if (_spawnQueue.GetValue(null) is IList list)
            {
                list.Clear();
            }
        }
    }
}
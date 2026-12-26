using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Tableaus;

namespace PortraitPoseFix;

public sealed class SubModule : MBSubModuleBase
{
    const string Owner = "local.bannerlord.portraitpose";
    private static readonly HashSet<string> seen = new();
    private Harmony harmony;

    private static readonly MethodInfo OriginalGetActionSetMethod =
        AccessTools.Method(typeof(MBGlobals), nameof(MBGlobals.GetActionSetWithSuffix),
            new[] { typeof(Monster), typeof(bool), typeof(string) });
    private static readonly MethodInfo ReplacementSelectPreviewSetMethod =
        AccessTools.Method(typeof(SubModule), nameof(SelectPreviewSet),
            new[] { typeof(Monster), typeof(bool), typeof(string) });
    private static readonly string LogFilePath = InitLogFilePath();

    private static string InitLogFilePath()
    {
        try
        {
            var dir = Path.GetDirectoryName(typeof(SubModule).Assembly.Location);
            return string.IsNullOrEmpty(dir) ? null : Path.Combine(dir, "PortraitPoseFix.log");
        }
        catch
        {
            return null;
        }
    }

    protected override void OnSubModuleLoad()
    {
        base.OnSubModuleLoad();
        harmony = new Harmony(Owner);
        try
        {
            if (OriginalGetActionSetMethod == null || OriginalGetActionSetMethod.ReturnType != typeof(MBActionSet)
                || ReplacementSelectPreviewSetMethod == null || ReplacementSelectPreviewSetMethod.ReturnType != typeof(MBActionSet))
            {
                Log("patch skipped: GetActionSetWithSuffix signature mismatch");
                return;
            }
            foreach (string name in new[]{"InitializeAgentVisuals", "RefreshCharacterTableau"})
            {
                var target = AccessTools.DeclaredMethod(typeof(CharacterTableau), name);
                if (target == null) throw new InvalidOperationException("Missing CharacterTableau." + name);
                harmony.Patch(target,
                    transpiler: new HarmonyMethod(typeof(SubModule), nameof(UsePreviewSelector)));
            }
            Log("installed on both character preview paths");
        }
        catch(Exception e)
        {
            harmony.UnpatchAll(Owner);
            Log("patch unavailable: "+e);
        }
    }

    protected override void OnSubModuleUnloaded()
    {
        // Intentionally avoid Harmony.UnpatchAll on exit to prevent 0xC0000005 teardown crash
        seen.Clear();
        base.OnSubModuleUnloaded();
    }

    internal static IEnumerable<CodeInstruction> UsePreviewSelector(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        if (OriginalGetActionSetMethod == null || ReplacementSelectPreviewSetMethod == null)
            throw new InvalidOperationException("Missing GetActionSetWithSuffix reflection target");
        var calls = code.Where(i => i.Calls(OriginalGetActionSetMethod)).ToList();
        if(calls.Count != 1) throw new InvalidOperationException("Unexpected preview method layout");
        calls[0].operand = ReplacementSelectPreviewSetMethod;
        return code;
    }

    internal static MBActionSet SelectPreviewSet(Monster monster, bool female, string suffix)
    {
        string stock = ActionSetCode.GenerateActionSetNameWithSuffix(monster, female, suffix);
        if(stock == "as_human_warrior" || stock == "as_human_female_warrior")
        {
            string id = female ? "as_ppf_female" : "as_ppf_male";
            var result = MBActionSet.GetActionSet(id);
            if(result.IsValid && result.GetName() == id && result.GetSkeletonName() == "human_skeleton"
                && MBActionSet.CheckActionAnimationClipExists(result, in ActionIndexCache.act_inventory_idle_start))
            {
                Once(id,"preview switched from "+stock+" to "+id);
                return result;
            }
            Once("missing"+id,"private pose unavailable: "+id+"; using "+stock);
        }
        return MBGlobals.GetActionSetWithSuffix(monster, female, suffix);
    }

    private static void Once(string id, string message)
    {
        lock(seen) if(seen.Add(id)) Log(message);
    }

    private static void Log(string message)
    {
        try
        {
            if (string.IsNullOrEmpty(LogFilePath)) return;
            File.AppendAllText(LogFilePath, DateTime.Now.ToString("s")+" "+message+Environment.NewLine);
        }
        catch(IOException) {}
        catch(UnauthorizedAccessException) {}
    }
}

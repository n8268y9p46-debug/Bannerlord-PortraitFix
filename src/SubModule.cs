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

    protected override void OnSubModuleLoad()
    {
        base.OnSubModuleLoad();
        harmony = new Harmony(Owner);
        try
        {
            foreach (string name in new[]{"InitializeAgentVisuals", "RefreshCharacterTableau"})
                harmony.Patch(AccessTools.DeclaredMethod(typeof(CharacterTableau), name),
                    transpiler: new HarmonyMethod(typeof(SubModule), nameof(UsePreviewSelector)));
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
        harmony?.UnpatchAll(Owner);
        seen.Clear();
        base.OnSubModuleUnloaded();
    }

    internal static IEnumerable<CodeInstruction> UsePreviewSelector(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        var original = AccessTools.Method(typeof(MBGlobals), nameof(MBGlobals.GetActionSetWithSuffix));
        var calls = code.Where(i => i.Calls(original)).ToList();
        if(calls.Count != 1) throw new InvalidOperationException("Unexpected preview method layout");
        calls[0].operand = AccessTools.Method(typeof(SubModule), nameof(SelectPreviewSet));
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
            var dir = Path.GetDirectoryName(typeof(SubModule).Assembly.Location);
            File.AppendAllText(Path.Combine(dir,"PortraitPoseFix.log"), DateTime.Now.ToString("s")+" "+message+Environment.NewLine);
        }
        catch(IOException) {}
        catch(UnauthorizedAccessException) {}
    }
}

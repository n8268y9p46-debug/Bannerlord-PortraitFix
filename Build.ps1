param([string]$Game="<GameRoot>",[string]$Toolchain="<ModWorkshopDir>\toolchain")
$ErrorActionPreference="Stop"
$mod="$PSScriptRoot\PortraitPoseFix"
[xml]$native=Get-Content "$Game\Modules\Native\ModuleData\action_sets.xml" -Raw
[xml]$out="<action_sets/>"
foreach($pair in @(@("as_human_warrior","as_ppf_male"),@("as_human_female_warrior","as_ppf_female"))){
    $original=$native.SelectSingleNode("//action_set[@id='$($pair[0])']")
    if (!$original -or !$original.action.Count){throw "Missing $($pair[0])"}
    $node=$out.ImportNode($original,$true)
    $node.SetAttribute("id",$pair[1])
    if($node.HasAttribute("base_set")) {
        if($node.GetAttribute("base_set") -ne "as_human_warrior"){throw "Unexpected parent"}
        $node.SetAttribute("base_set","as_ppf_male")
    }
    [void]$out.DocumentElement.AppendChild($node)
}
$out.Save("$mod\ModuleData\action_sets.xml")
$b="bin\Win64_Shipping_Client"
$fx="$Toolchain\microsoft.netframework.referenceassemblies.net472\build\.NETFramework\v4.7.2"
$references=@("$fx\mscorlib.dll","$fx\System.dll","$fx\System.Core.dll","$fx\Facades\netstandard.dll","$Game\Modules\Native\$b\TaleWorlds.MountAndBlade.View.dll","$Game\Modules\Bannerlord.Harmony\$b\0Harmony.dll")
$references+=@("Core","Library","Engine","DotNet","MountAndBlade","ObjectSystem","SaveSystem","Localization"|ForEach-Object {"$Game\$b\TaleWorlds.$_.dll"})
$refs=@($references|ForEach-Object{"/reference:$_"})
& "$Toolchain\microsoft.net.compilers.toolset\tasks\net472\csc.exe" /nologo /noconfig /nostdlib /target:library /deterministic /optimize+ "/out:$mod\$b\PortraitPoseFix.dll" @refs "$PSScriptRoot\src\SubModule.cs"
if($LASTEXITCODE){throw "Compilation failed"}

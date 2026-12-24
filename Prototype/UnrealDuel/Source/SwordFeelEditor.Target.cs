using UnrealBuildTool;

public class SwordFeelEditorTarget : TargetRules
{
	public SwordFeelEditorTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Editor;
		DefaultBuildSettings = BuildSettingsVersion.Latest;
		IncludeOrderVersion = EngineIncludeOrderVersion.Latest;
		ExtraModuleNames.Add("SwordFeel");
	}
}

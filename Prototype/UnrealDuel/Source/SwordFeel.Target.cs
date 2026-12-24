using UnrealBuildTool;

public class SwordFeelTarget : TargetRules
{
	public SwordFeelTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Game;
		DefaultBuildSettings = BuildSettingsVersion.Latest;
		IncludeOrderVersion = EngineIncludeOrderVersion.Latest;
		ExtraModuleNames.Add("SwordFeel");
	}
}

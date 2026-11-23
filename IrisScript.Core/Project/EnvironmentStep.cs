namespace IrisScript.Project;

/// <summary>A step of loading a project's environment, whose log lines and diagnostics the environment keeps to replay.</summary>
internal enum EnvironmentStep
{
	/// <summary>The check of the constants file path and the read of the constants file.</summary>
	ConstantsRead,

	/// <summary>The parse of the NG command definitions of the constants file.</summary>
	Commands,

	/// <summary>The check of the engine folder path, which a compile does as part of its option checks.</summary>
	EngineCheck,

	/// <summary>The load of <c>Objects.h</c>.</summary>
	ObjectsH,

	/// <summary>The check of the plugin folder path, which a compile does as part of its option checks.</summary>
	PluginCheck,

	/// <summary>The discovery and the read of the plugin scripts.</summary>
	Plugins,
}

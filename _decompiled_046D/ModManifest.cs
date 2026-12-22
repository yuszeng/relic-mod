using System;
using System.Collections.Generic;
using System.Linq;

public class ModManifest
{
	public string ID = "";

	public string Name = "";

	public string Author = "";

	public string ModVersion = "";

	public string Description = "";

	public List<string> GameVersions = new List<string>();

	public List<string> Prerequisites = new List<string>();

	public List<string> Assemblies = new List<string>();

	public List<string> Capabilities = new List<string>();

	public List<string> DefaultAssemblies = new List<string>();

	public List<ModBuild> Builds = new List<ModBuild>();

	public ModBuild ActiveBuild;

	public string ActiveBuildKey
	{
		get
		{
			if (ActiveBuild == null)
			{
				return "";
			}
			return ActiveBuild.MinGameVersion;
		}
	}

	public ModBuild SelectBuild(string gameVersion)
	{
		ModBuild modBuild = null;
		foreach (ModBuild build in Builds)
		{
			if (ModGameVersion.Compare(gameVersion, build.MinGameVersion) >= 0 && (modBuild == null || ModGameVersion.Compare(build.MinGameVersion, modBuild.MinGameVersion) > 0))
			{
				modBuild = build;
			}
		}
		return modBuild;
	}

	public List<string> DeclaredAssemblies()
	{
		return ((DefaultAssemblies.Count > 0) ? DefaultAssemblies : Assemblies).Concat(Builds.SelectMany((ModBuild b) => b.Assemblies)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
	}
}

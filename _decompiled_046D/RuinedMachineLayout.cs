using System;
using System.Collections.Generic;

[Serializable]
public class RuinedMachineLayout
{
	public string id = "";

	public int size;

	public string section = "";

	public int weight = 1;

	public bool enabled = true;

	public int intro;

	public string note = "";

	public List<RuinedMachineLayoutEntry> items = new List<RuinedMachineLayoutEntry>();

	[NonSerialized]
	public string path;

	[NonSerialized]
	public int buildCheck;
}

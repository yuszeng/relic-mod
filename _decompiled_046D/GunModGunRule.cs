using System;

[Serializable]
public class GunModGunRule
{
	public string gun;

	public bool listedOnly;

	[NonSerialized]
	public string source;
}

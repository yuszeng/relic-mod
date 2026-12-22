using System;
using System.Collections.Generic;

public class ModEnableCheck
{
	public LoadedMod Mod;

	public ModFingerprint Fingerprint;

	public ModScanResult Scan;

	public ModListVerdict Verdict;

	public List<string> Undeclared = new List<string>();

	public List<string> PromptCapabilities = new List<string>();

	public string Refusal;

	public bool NeedsPrompt;

	[Obsolete("The verified-only requirement for Workshop mods was withdrawn on 2026-11-09; this is always empty.")]
	public List<string> NeedsVerification = new List<string>();
}

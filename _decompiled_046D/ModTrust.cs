using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public static class ModTrust
{
	[Serializable]
	public class StoppedEntry
	{
		public string id;

		public string hash;

		public string reason;

		public string at;
	}

	[Serializable]
	private class Store
	{
		public List<ModTrustRecord> records = new List<ModTrustRecord>();

		public List<StoppedEntry> stopped = new List<StoppedEntry>();
	}

	[Serializable]
	private class RecordList
	{
		public List<ModTrustRecord> records = new List<ModTrustRecord>();
	}

	[Serializable]
	private class MachineSection
	{
		public string machine;

		public string json;

		public string mac;

		public string savedAt;
	}

	[Serializable]
	private class StoreFile
	{
		public List<MachineSection> machines = new List<MachineSection>();

		public List<StoppedEntry> stopped = new List<StoppedEntry>();
	}

	public const string ES3_KEY = "modTrust";

	public const string STORE_ES3_KEY = "modTrustStore";

	private const int MAX_OTHER_MACHINES = 7;

	private static Store store = new Store();

	private static readonly List<MachineSection> otherMachines = new List<MachineSection>();

	private static bool loaded;

	public const string MAC_ES3_KEY = "modTrustMac";

	public static IReadOnlyList<ModTrustRecord> Records
	{
		get
		{
			EnsureLoaded();
			return store.records;
		}
	}

	public static bool TamperedOnLoad { get; private set; }

	public static IReadOnlyList<StoppedEntry> Stopped
	{
		get
		{
			EnsureLoaded();
			return store.stopped;
		}
	}

	public static void EnsureLoaded()
	{
		if (loaded)
		{
			return;
		}
		loaded = true;
		try
		{
			string text = MachineId();
			bool flag = false;
			bool flag2 = false;
			if (ES3.KeyExists("modTrustStore"))
			{
				StoreFile storeFile = JsonUtility.FromJson<StoreFile>(ES3.Load<string>("modTrustStore"));
				if (storeFile != null)
				{
					if (storeFile.stopped != null)
					{
						store.stopped = storeFile.stopped;
					}
					foreach (MachineSection item in storeFile.machines ?? new List<MachineSection>())
					{
						if (item == null || string.IsNullOrEmpty(item.machine))
						{
							continue;
						}
						if (item.machine != text)
						{
							otherMachines.Add(item);
						}
						else
						{
							if (flag)
							{
								continue;
							}
							flag = true;
							if (string.Equals(item.mac, ComputeMac(text + "\n" + item.json), StringComparison.Ordinal))
							{
								RecordList recordList = JsonUtility.FromJson<RecordList>(item.json);
								if (recordList != null && recordList.records != null)
								{
									store.records = recordList.records;
								}
							}
							else
							{
								TamperedOnLoad = true;
								Debug.LogError($"[ModTrust] The trust store does not match its signature; this computer's approvals discarded, {store.stopped.Count} stop(s) kept. Every active mod needs Review and enable.");
								flag2 = true;
							}
						}
					}
				}
			}
			if (!flag && AdoptLegacyStore())
			{
				flag2 = true;
			}
			if (flag2)
			{
				Save();
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("[ModTrust] Could not read the trust store, starting empty: " + ex.Message);
			store = new Store();
		}
	}

	private static bool AdoptLegacyStore()
	{
		if (!ES3.KeyExists("modTrust"))
		{
			return false;
		}
		string text = ES3.Load<string>("modTrust");
		Store store = JsonUtility.FromJson<Store>(text);
		if (store == null)
		{
			return false;
		}
		bool result = false;
		foreach (StoppedEntry stop in store.stopped ?? new List<StoppedEntry>())
		{
			if (stop != null && !string.IsNullOrEmpty(stop.hash) && !ModTrust.store.stopped.Exists((StoppedEntry s) => s.hash == stop.hash))
			{
				ModTrust.store.stopped.Add(stop);
				result = true;
			}
		}
		string text2 = (ES3.KeyExists("modTrustMac") ? ES3.Load<string>("modTrustMac") : null);
		if ((text2 == null || string.Equals(text2, ComputeMac(text), StringComparison.Ordinal)) && store.records != null && store.records.Count > 0)
		{
			ModTrust.store.records = store.records;
			result = true;
		}
		return result;
	}

	private static void Save()
	{
		EnsureLoaded();
		string text = MachineId();
		string text2 = JsonUtility.ToJson(new RecordList
		{
			records = store.records
		});
		StoreFile storeFile = new StoreFile
		{
			stopped = store.stopped
		};
		storeFile.machines.Add(new MachineSection
		{
			machine = text,
			json = text2,
			mac = ComputeMac(text + "\n" + text2),
			savedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
		});
		storeFile.machines.AddRange(otherMachines.OrderByDescending((MachineSection m) => m.savedAt ?? "", StringComparer.Ordinal).Take(7));
		ES3.Save("modTrustStore", JsonUtility.ToJson(storeFile));
	}

	private static string ComputeMac(string text)
	{
		string s = "dse-mod-trust-1|" + SafeDeviceId() + "|" + Application.persistentDataPath + "|" + Application.productName;
		using SHA256 sHA = SHA256.Create();
		using HMACSHA256 hMACSHA = new HMACSHA256(sHA.ComputeHash(Encoding.UTF8.GetBytes(s)));
		return ModFingerprint.ToHexPublic(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(text)));
	}

	private static string MachineId()
	{
		string s = "dse-mod-trust-machine-1|" + SafeDeviceId() + "|" + Application.persistentDataPath + "|" + Application.productName;
		return ModFingerprint.HashBytes(Encoding.UTF8.GetBytes(s)).Substring(0, 32);
	}

	private static string SafeDeviceId()
	{
		try
		{
			return SystemInfo.deviceUniqueIdentifier ?? "";
		}
		catch
		{
			return "";
		}
	}

	public static ModTrustRecord Get(string id)
	{
		EnsureLoaded();
		return store.records.Find((ModTrustRecord r) => r.id == id);
	}

	[ModRestricted("loader-target", "writes an approval, which only the player's click does")]
	public static ModTrustRecord Approve(LoadedMod mod, ModFingerprint fingerprint, IEnumerable<string> detected)
	{
		ModLoader.RequireNoMod("write a trust record");
		EnsureLoaded();
		ModTrustRecord modTrustRecord = Get(mod.Manifest.ID);
		string text = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
		if (modTrustRecord != null && modTrustRecord.detected != null && mod.Manifest.Builds.Count > 0 && modTrustRecord.combinedHash == fingerprint.Combined && modTrustRecord.source == mod.Source.ToString() && modTrustRecord.workshopId == mod.WorkshopId.ToString(CultureInfo.InvariantCulture))
		{
			detected = modTrustRecord.detected.Concat(detected).Distinct().ToList();
		}
		ModTrustRecord record = new ModTrustRecord
		{
			id = mod.Manifest.ID,
			source = mod.Source.ToString(),
			workshopId = mod.WorkshopId.ToString(CultureInfo.InvariantCulture),
			manifestHash = fingerprint.ManifestHash,
			files = fingerprint.FileEntries(),
			combinedHash = fingerprint.Combined,
			folderHash = fingerprint.FolderHash,
			declared = ModCapability.Order(mod.Manifest.Capabilities).ToList(),
			detected = ModCapability.Order(detected).ToList(),
			gameVersion = "1.0.1.5",
			approvedAt = text,
			updatedAt = text,
			developerMode = (modTrustRecord?.developerMode ?? false),
			scannerVersion = 5,
			build = mod.Manifest.ActiveBuildKey
		};
		store.records.RemoveAll((ModTrustRecord r) => r.id == record.id);
		store.records.Add(record);
		Save();
		return record;
	}

	[ModRestricted("loader-target", "rewrites an approval")]
	public static void Refresh(ModTrustRecord record, ModFingerprint fingerprint, IEnumerable<string> detected)
	{
		ModLoader.RequireNoMod("rewrite a trust record");
		record.manifestHash = fingerprint.ManifestHash;
		record.files = fingerprint.FileEntries();
		record.combinedHash = fingerprint.Combined;
		record.folderHash = fingerprint.FolderHash;
		if (detected != null)
		{
			record.detected = ModCapability.Order(detected).ToList();
		}
		record.updatedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
		record.scannerVersion = 5;
		Save();
	}

	[ModRestricted("loader-target", "rewrites an approval")]
	public static void StoreFolderHash(ModTrustRecord record, ModFingerprint fingerprint)
	{
		ModLoader.RequireNoMod("rewrite a trust record");
		if (record != null && fingerprint.FolderHash != null && !(record.folderHash == fingerprint.FolderHash))
		{
			record.folderHash = fingerprint.FolderHash;
			Save();
		}
	}

	[ModRestricted("loader-target", "records a stop, which only the game's tripwire does")]
	public static void MarkStopped(string id, string hash, string reason)
	{
		ModLoader.RequireNoMod("record a stop");
		EnsureLoaded();
		if (!string.IsNullOrEmpty(hash) && !store.stopped.Exists((StoppedEntry s) => s.hash == hash))
		{
			store.stopped.Add(new StoppedEntry
			{
				id = id,
				hash = hash,
				reason = reason,
				at = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
			});
			Save();
		}
	}

	public static bool IsStopped(string hash, out StoppedEntry entry)
	{
		EnsureLoaded();
		entry = (string.IsNullOrEmpty(hash) ? null : store.stopped.Find((StoppedEntry s) => s.hash == hash));
		return entry != null;
	}

	[ModRestricted("loader-target", "revokes an approval, which only the player or the game does")]
	public static bool Revoke(string id)
	{
		ModLoader.RequireNoMod("revoke a trust record");
		EnsureLoaded();
		int num = store.records.RemoveAll((ModTrustRecord r) => r.id == id);
		if (num > 0)
		{
			Save();
		}
		return num > 0;
	}

	[ModRestricted("loader-target", "turns developer mode on, which only the player does")]
	public static bool SetDeveloperMode(string id, bool on)
	{
		ModLoader.RequireNoMod("change developer mode");
		ModTrustRecord modTrustRecord = Get(id);
		if (modTrustRecord == null)
		{
			return false;
		}
		modTrustRecord.developerMode = on;
		Save();
		return true;
	}

	public static ModTrustState CompareFiles(ModTrustRecord record, ModFingerprint fingerprint, ModSource source, ulong workshopId)
	{
		if (record == null)
		{
			return ModTrustState.Unknown;
		}
		if (record.source != source.ToString())
		{
			return ModTrustState.Changed;
		}
		if (record.workshopId != workshopId.ToString(CultureInfo.InvariantCulture))
		{
			return ModTrustState.Changed;
		}
		if (record.combinedHash != fingerprint.Combined)
		{
			return ModTrustState.Updated;
		}
		if (record.folderHash != null && fingerprint.FolderHash != null && record.folderHash != fingerprint.FolderHash)
		{
			return ModTrustState.Updated;
		}
		return ModTrustState.Match;
	}

	public static bool CapabilitiesWithin(ModTrustRecord record, IEnumerable<string> detected)
	{
		return ModCapability.Undeclared(detected, record.detected).Count == 0;
	}
}

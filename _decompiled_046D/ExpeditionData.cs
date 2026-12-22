using System.Collections.Generic;

public class ExpeditionData
{
	public bool isExpeditionUnlocked;

	public List<Hireling> hirelings = new List<Hireling>();

	public List<ExpeditionRun> runs = new List<ExpeditionRun>();

	public int recruitCounter;
}

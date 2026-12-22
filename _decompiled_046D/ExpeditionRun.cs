using System.Collections.Generic;

public class ExpeditionRun
{
	public string hirelingId;

	public string locationId;

	public int daysPlanned;

	public int daysDone;

	public int startDay;

	public ExpeditionPayment payment;

	public int feePaid;

	public int playerSharePercent;

	public ExpeditionOutcome outcome;

	public List<string> spottedPoiIds = new List<string>();

	public List<ExpeditionLogEntry> log = new List<ExpeditionLogEntry>();
}

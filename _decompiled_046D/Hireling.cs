using System.Collections.Generic;

public class Hireling
{
	public string id;

	public string templateId;

	public string nameKey;

	public string displayName;

	public string spriteId = "default";

	public string faction;

	public int health;

	public int maxHealth;

	public List<string> traitIds = new List<string>();

	public int feePerDay;

	public int playerSharePercent;

	public HirelingStatus status;
}

using System;
using System.Collections.Generic;
using UnityEngine;

public static class ReactorUpgradeGraph
{
	public enum Effect
	{
		Decay,
		Charge,
		JunkLoss,
		PowerOutput,
		Generation
	}

	public class Node
	{
		public string id;

		public Effect effect;

		public int maxLevel = 1;

		public int amountPerLevel = 1;

		public string[] connectedFrom = new string[0];

		public Vector2Int cell;

		public Func<string> name;

		public string iconAtlas;

		public string iconSprite;
	}

	private const string ATLAS_MATERIAL = "Items/items_material";

	private const string ATLAS_TOOL = "Items/items_tool";

	private const string SPRITE_SCRAP_METAL = "scrap_metal";

	private const string SPRITE_JUNK = "scrap_metal_2";

	private const string SPRITE_POWERBLOC = "powerblock_on";

	public const string POINTS_INT = "REACTOR_UPGRADE_POINTS_INT";

	public const string LEGACY_CONVERTED_TAG = "REACTOR_LEGACY_CONVERTED_TAG";

	private const string LEVEL_TAG_PREFIX = "REACTOR_NODE_";

	private const string LEVEL_TAG_SUFFIX = "_INT";

	public static readonly List<Node> Nodes = new List<Node>
	{
		new Node
		{
			id = "integrity_1",
			effect = Effect.Decay,
			maxLevel = 5,
			cell = new Vector2Int(0, 1),
			name = () => IntegrityName("I"),
			iconAtlas = "Items/items_material",
			iconSprite = "scrap_metal"
		},
		new Node
		{
			id = "integrity_2",
			effect = Effect.Decay,
			maxLevel = 5,
			cell = new Vector2Int(1, 1),
			connectedFrom = new string[1] { "integrity_1" },
			name = () => IntegrityName("II"),
			iconAtlas = "Items/items_material",
			iconSprite = "scrap_metal"
		},
		new Node
		{
			id = "integrity_3",
			effect = Effect.Decay,
			maxLevel = 5,
			cell = new Vector2Int(2, 1),
			connectedFrom = new string[1] { "integrity_2" },
			name = () => IntegrityName("III"),
			iconAtlas = "Items/items_material",
			iconSprite = "scrap_metal"
		},
		new Node
		{
			id = "integrity_4",
			effect = Effect.Decay,
			maxLevel = 3,
			cell = new Vector2Int(3, 1),
			connectedFrom = new string[1] { "integrity_3" },
			name = () => IntegrityName("IV"),
			iconAtlas = "Items/items_material",
			iconSprite = "scrap_metal"
		},
		new Node
		{
			id = "charge_1",
			effect = Effect.Charge,
			cell = new Vector2Int(0, 2),
			connectedFrom = new string[1] { "integrity_1" },
			name = () => ChargeName("I"),
			iconAtlas = "Items/items_tool",
			iconSprite = "battery20"
		},
		new Node
		{
			id = "charge_2",
			effect = Effect.Charge,
			cell = new Vector2Int(1, 2),
			connectedFrom = new string[1] { "integrity_2" },
			name = () => ChargeName("II"),
			iconAtlas = "Items/items_tool",
			iconSprite = "battery60"
		},
		new Node
		{
			id = "charge_3",
			effect = Effect.Charge,
			cell = new Vector2Int(2, 2),
			connectedFrom = new string[1] { "integrity_3" },
			name = () => ChargeName("III"),
			iconAtlas = "Items/items_tool",
			iconSprite = "battery100"
		},
		new Node
		{
			id = "generation_1",
			effect = Effect.Generation,
			maxLevel = 3,
			amountPerLevel = 5,
			cell = new Vector2Int(0, 3),
			connectedFrom = new string[1] { "charge_1" },
			name = () => GenerationName("I"),
			iconAtlas = "Items/items_tool2",
			iconSprite = "current_converter"
		},
		new Node
		{
			id = "generation_2",
			effect = Effect.Generation,
			maxLevel = 3,
			amountPerLevel = 10,
			cell = new Vector2Int(1, 3),
			connectedFrom = new string[1] { "charge_2" },
			name = () => GenerationName("II"),
			iconAtlas = "Items/items_tool2",
			iconSprite = "current_converter"
		},
		new Node
		{
			id = "generation_3",
			effect = Effect.Generation,
			maxLevel = 3,
			amountPerLevel = 20,
			cell = new Vector2Int(2, 3),
			connectedFrom = new string[1] { "charge_3" },
			name = () => GenerationName("III"),
			iconAtlas = "Items/items_tool2",
			iconSprite = "current_converter"
		},
		new Node
		{
			id = "junk_repair",
			effect = Effect.JunkLoss,
			maxLevel = 5,
			cell = new Vector2Int(0, 0),
			connectedFrom = new string[1] { "integrity_1" },
			iconAtlas = "Items/items_material",
			iconSprite = "scrap_metal_2",
			name = () => LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_junk", "Junk Repair")
		},
		new Node
		{
			id = "power_output",
			effect = Effect.PowerOutput,
			cell = new Vector2Int(3, 2),
			connectedFrom = new string[1] { "integrity_4" },
			iconAtlas = "Items/items_tool",
			iconSprite = "powerblock_on",
			name = () => LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_power", "Industrial Power")
		}
	};

	private static string IntegrityName(string rank)
	{
		return LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_integrity", "Integrity {0}", rank);
	}

	private static string ChargeName(string rank)
	{
		return LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_charge", "Charge {0}", rank);
	}

	private static string GenerationName(string rank)
	{
		return LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_generation", "Generation {0}", rank);
	}

	public static string Describe(Node node)
	{
		return node.effect switch
		{
			Effect.Charge => LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_charge_desc", "Charges adjacent batteries and machines by {0} more each night.", node.amountPerLevel), 
			Effect.JunkLoss => LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_junk_desc", "Each level lowers the maximum integrity lost per junk repair by {0}.", node.amountPerLevel), 
			Effect.PowerOutput => PowerOutputText(), 
			Effect.Generation => LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_generation_desc", "Each level raises the stored charge gain per night by {0} kJ.", node.amountPerLevel), 
			_ => LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_integrity_desc", "Each level lowers the integrity loss per night by {0}.", node.amountPerLevel), 
		};
	}

	public static string PowerOutputText()
	{
		return LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_node_power_desc", "The Recharger and PowerBloc charge {0}% quicker.", 100);
	}

	public static Sprite GetIcon(Node node)
	{
		if (string.IsNullOrEmpty(node.iconAtlas) || string.IsNullOrEmpty(node.iconSprite))
		{
			return null;
		}
		return RenderHandler.LoadFromAtlas(node.iconAtlas, node.iconSprite);
	}

	public static Node Find(string id)
	{
		foreach (Node node in Nodes)
		{
			if (node.id == id)
			{
				return node;
			}
		}
		return null;
	}

	private static string LevelTag(Node node)
	{
		return "REACTOR_NODE_" + node.id + "_INT";
	}

	public static int GetPoints(GameItem reactor)
	{
		return reactor.ReadTagInt("REACTOR_UPGRADE_POINTS_INT");
	}

	public static int GetLevel(GameItem reactor, Node node)
	{
		return Mathf.Clamp(reactor.ReadTagInt(LevelTag(node)), 0, node.maxLevel);
	}

	public static bool IsFull(GameItem reactor, Node node)
	{
		return GetLevel(reactor, node) >= node.maxLevel;
	}

	private static void SetPoints(GameItem reactor, int points)
	{
		reactor.ModifyTag("REACTOR_UPGRADE_POINTS_INT", delegate(TagState state)
		{
			state.Enable().SetInt(Mathf.Max(0, points));
		});
	}

	private static void SetLevel(GameItem reactor, Node node, int level)
	{
		reactor.ModifyTag(LevelTag(node), delegate(TagState state)
		{
			state.Enable().SetInt(Mathf.Clamp(level, 0, node.maxLevel));
		});
	}

	public static bool IsAvailable(GameItem reactor, Node node)
	{
		if (node.connectedFrom == null || node.connectedFrom.Length == 0)
		{
			return true;
		}
		string[] connectedFrom = node.connectedFrom;
		for (int i = 0; i < connectedFrom.Length; i++)
		{
			Node node2 = Find(connectedFrom[i]);
			if (node2 != null && IsFull(reactor, node2))
			{
				return true;
			}
		}
		return false;
	}

	public static bool CanSpend(GameItem reactor, Node node)
	{
		if (GetPoints(reactor) > 0 && IsAvailable(reactor, node))
		{
			return !IsFull(reactor, node);
		}
		return false;
	}

	public static bool Spend(GameItem reactor, Node node)
	{
		if (!CanSpend(reactor, node))
		{
			return false;
		}
		SetLevel(reactor, node, GetLevel(reactor, node) + 1);
		SetPoints(reactor, GetPoints(reactor) - 1);
		return true;
	}

	public static void AddPoint(GameItem reactor)
	{
		SetPoints(reactor, GetPoints(reactor) + 1);
	}

	public static int GetEffectTotal(GameItem reactor, Effect effect)
	{
		int num = 0;
		foreach (Node node in Nodes)
		{
			if (node.effect == effect)
			{
				num += GetLevel(reactor, node) * node.amountPerLevel;
			}
		}
		return num;
	}

	public static int GetTotalLevels()
	{
		int num = 0;
		foreach (Node node in Nodes)
		{
			num += node.maxLevel;
		}
		return num;
	}

	public static int GetAssignedLevels(GameItem reactor)
	{
		int num = 0;
		foreach (Node node in Nodes)
		{
			num += GetLevel(reactor, node);
		}
		return num;
	}

	public static bool HasRoomForPoint(GameItem reactor)
	{
		return GetAssignedLevels(reactor) + GetPoints(reactor) < GetTotalLevels();
	}

	public static void ConvertLegacy(GameItem reactor)
	{
		if (reactor.IsTag("REACTOR_LEGACY_CONVERTED_TAG"))
		{
			return;
		}
		int num = reactor.ReadTagInt("REACTOR_UPGRADES_INT");
		if (num > 0)
		{
			int wanted = Mathf.Min(4, 1 + num / 5) - 1;
			int num2 = num - Fill(reactor, Effect.Decay, num);
			Fill(reactor, Effect.Charge, wanted);
			if (num2 > 0)
			{
				SetPoints(reactor, GetPoints(reactor) + num2);
			}
			reactor.EnableTag("REACTOR_LEGACY_CONVERTED_TAG");
		}
	}

	private static int Fill(GameItem reactor, Effect effect, int wanted)
	{
		int i = GetEffectTotal(reactor, effect);
		foreach (Node node in Nodes)
		{
			if (node.effect != effect)
			{
				continue;
			}
			int num = GetLevel(reactor, node);
			for (; i < wanted; i += node.amountPerLevel)
			{
				if (num >= node.maxLevel)
				{
					break;
				}
				num++;
			}
			SetLevel(reactor, node, num);
		}
		return i;
	}
}

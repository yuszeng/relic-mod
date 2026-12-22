using System;
using UnityEngine;

[Serializable]
public class GunModPlacement
{
	public string gun;

	public string mod;

	public bool blocked;

	public string sprite;

	public string atlas;

	public string spriteMod;

	public int x;

	public int y;

	public int orientation;

	public bool flip;

	public int layer;

	public int cellsW;

	public int cellsH;

	public int cellsX;

	public int cellsY;

	[NonSerialized]
	public string source;

	[NonSerialized]
	internal Sprite resolved;

	[NonSerialized]
	internal bool resolveTried;

	public bool HasSprite => !string.IsNullOrEmpty(sprite);

	public bool HasFootprint
	{
		get
		{
			if (cellsW > 0)
			{
				return cellsH > 0;
			}
			return false;
		}
	}

	public GunModPlacement Clone()
	{
		GunModPlacement obj = (GunModPlacement)MemberwiseClone();
		obj.resolved = null;
		obj.resolveTried = false;
		return obj;
	}

	public void CopyPlacementFrom(GunModPlacement other)
	{
		sprite = other.sprite;
		atlas = other.atlas;
		spriteMod = other.spriteMod;
		x = other.x;
		y = other.y;
		orientation = other.orientation;
		flip = other.flip;
		layer = other.layer;
		cellsW = other.cellsW;
		cellsH = other.cellsH;
		cellsX = other.cellsX;
		cellsY = other.cellsY;
		resolved = null;
		resolveTried = false;
	}
}

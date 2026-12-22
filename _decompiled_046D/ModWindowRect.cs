public struct ModWindowRect
{
	public int X;

	public int Y;

	public int Width;

	public int Height;

	public int Right => X + Width;

	public int Bottom => Y + Height;

	public ModWindowRect(int x, int y, int width, int height)
	{
		X = x;
		Y = y;
		Width = width;
		Height = height;
	}

	public override string ToString()
	{
		return $"{Width}x{Height} at {X},{Y}";
	}
}

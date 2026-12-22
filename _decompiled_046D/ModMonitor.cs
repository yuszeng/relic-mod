public struct ModMonitor
{
	public string Name;

	public int X;

	public int Y;

	public int Width;

	public int Height;

	public int WorkX;

	public int WorkY;

	public int WorkWidth;

	public int WorkHeight;

	public bool IsPrimary;

	public override string ToString()
	{
		return string.Format("{0} {1}x{2} at {3},{4} (work {5}x{6} at {7},{8}){9}", Name, Width, Height, X, Y, WorkWidth, WorkHeight, WorkX, WorkY, IsPrimary ? " primary" : "");
	}
}

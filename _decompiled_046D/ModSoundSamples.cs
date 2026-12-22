public class ModSoundSamples
{
	public float[] Samples;

	public int Channels;

	public int Frequency;

	public int Frames
	{
		get
		{
			if (Channels <= 0 || Samples == null)
			{
				return 0;
			}
			return Samples.Length / Channels;
		}
	}

	public float Length
	{
		get
		{
			if (Frequency <= 0)
			{
				return 0f;
			}
			return (float)Frames / (float)Frequency;
		}
	}
}

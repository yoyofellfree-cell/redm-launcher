namespace RedZLauncher;

internal class Strategy
{
	public string Name;

	public string Args;

	public bool NotRecommended;

	public override string ToString()
	{
		if (!NotRecommended)
		{
			return Name;
		}
		return Name + "  (не рекомендуется)";
	}
}

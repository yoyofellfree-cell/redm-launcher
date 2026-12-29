using System.Collections.Generic;
using System.Linq;

namespace RedZLauncher;

internal class StrategyResult
{
	public Strategy Strategy;

	public List<CheckResult> Checks = new List<CheckResult>();

	public int RoundsRun;

	public string Error;

	public string Name
	{
		get
		{
			if (Strategy != null)
			{
				return Strategy.Name;
			}
			return "Без обхода";
		}
	}

	public bool AllPassed
	{
		get
		{
			if (Error == null && Checks.Count > 0)
			{
				return Checks.All((CheckResult c) => c.Ok);
			}
			return false;
		}
	}

	public long AvgMs
	{
		get
		{
			List<CheckResult> list = Checks.Where((CheckResult c) => c.Ok && !c.Skipped).ToList();
			if (list.Count != 0)
			{
				return (long)list.Average((CheckResult c) => c.Ms);
			}
			return long.MaxValue;
		}
	}

	public bool GameOk
	{
		get
		{
			if (Error == null && Ratio(TestGroup.Server) >= 1.0)
			{
				return Ratio(TestGroup.RedM) >= 1.0;
			}
			return false;
		}
	}

	public int Tier
	{
		get
		{
			if (!GameOk)
			{
				return 0;
			}
			if (Works(TestGroup.Discord) && Works(TestGroup.YouTube))
			{
				return 3;
			}
			if (Works(TestGroup.Discord))
			{
				return 2;
			}
			return 1;
		}
	}

	public string TierText
	{
		get
		{
			if (!GameOk)
			{
				return "сервер работает нестабильно";
			}
			return "сервер ✓  Discord " + (Works(TestGroup.Discord) ? "✓" : "✗") + "  YouTube " + (Works(TestGroup.YouTube) ? "✓" : "✗");
		}
	}

	public string Summary
	{
		get
		{
			if (Error != null)
			{
				return "ошибка: " + Error;
			}
			List<string> list = new List<string>();
			if (Total(TestGroup.Server) > 0)
			{
				list.Add("сервер " + Passed(TestGroup.Server) + "/" + Total(TestGroup.Server));
			}
			if (Total(TestGroup.RedM) > 0)
			{
				list.Add("RedM " + Passed(TestGroup.RedM) + "/" + Total(TestGroup.RedM));
			}
			if (Total(TestGroup.Rockstar) > 0)
			{
				list.Add("Rockstar " + Passed(TestGroup.Rockstar) + "/" + Total(TestGroup.Rockstar));
			}
			if (Total(TestGroup.Discord) > 0)
			{
				list.Add("Discord " + Passed(TestGroup.Discord) + "/" + Total(TestGroup.Discord));
			}
			if (Total(TestGroup.YouTube) > 0)
			{
				list.Add("YouTube " + Passed(TestGroup.YouTube) + "/" + Total(TestGroup.YouTube));
			}
			string text = string.Join(" · ", list);
			if (AvgMs != long.MaxValue)
			{
				object obj = text;
				text = string.Concat(obj, " · ~", AvgMs, " мс");
			}
			if (RoundsRun > 1)
			{
				text = text + " · прогонов: " + RoundsRun;
			}
			return text;
		}
	}

	public int Passed(TestGroup g)
	{
		return Enumerable.Count(Checks, (CheckResult c) => c.Target.Group == g && c.Ok && !c.Skipped);
	}

	public int Total(TestGroup g)
	{
		return Enumerable.Count(Checks, (CheckResult c) => c.Target.Group == g && !c.Skipped);
	}

	public double Ratio(TestGroup g)
	{
		int num = Total(g);
		if (num != 0)
		{
			return (double)Passed(g) / (double)num;
		}
		return 1.0;
	}

	public bool Works(TestGroup g)
	{
		if (Total(g) > 0)
		{
			return Ratio(g) >= 0.85;
		}
		return false;
	}

	public static int Compare(StrategyResult a, StrategyResult b)
	{
		int num = b.Tier.CompareTo(a.Tier);
		if (num != 0)
		{
			return num;
		}
		TestGroup[] array = new TestGroup[5]
		{
			TestGroup.Server,
			TestGroup.RedM,
			TestGroup.Rockstar,
			TestGroup.Discord,
			TestGroup.YouTube
		};
		foreach (TestGroup g in array)
		{
			int num2 = b.Ratio(g).CompareTo(a.Ratio(g));
			if (num2 != 0)
			{
				return num2;
			}
		}
		int num3 = b.RoundsRun.CompareTo(a.RoundsRun);
		if (num3 != 0)
		{
			return num3;
		}
		return a.AvgMs.CompareTo(b.AvgMs);
	}
}

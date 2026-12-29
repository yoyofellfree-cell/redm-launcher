using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace RedZLauncher;

internal static class RedMCache
{
	public static readonly string[] ConnectionDirs = new string[3] { "cache\\servers", "cache\\subprocess", "server-cache" };

	public static readonly string[] FullDirs = new string[4] { "cache", "server-cache", "server-cache-priv", "nui-storage" };

	public static string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RedM", "RedM.app", "data");

	public static bool IsRedMRunning()
	{
		return Process.GetProcesses().Any((Process p) => p.ProcessName.StartsWith("RedM", StringComparison.OrdinalIgnoreCase) || p.ProcessName.StartsWith("CitizenFX", StringComparison.OrdinalIgnoreCase));
	}

	public static long Size(IEnumerable<string> dirs)
	{
		long num = 0L;
		foreach (string dir in dirs)
		{
			string path = Path.Combine(DataDir, dir);
			if (!Directory.Exists(path))
			{
				continue;
			}
			try
			{
				foreach (FileInfo item in new DirectoryInfo(path).EnumerateFiles("*", SearchOption.AllDirectories))
				{
					try
					{
						num += item.Length;
					}
					catch
					{
					}
				}
			}
			catch
			{
			}
		}
		return num;
	}

	public static int Delete(IEnumerable<string> dirs)
	{
		int num = 0;
		foreach (string dir in dirs)
		{
			string text = Path.Combine(DataDir, dir);
			if (Directory.Exists(text))
			{
				try
				{
					Directory.Delete(text, recursive: true);
				}
				catch
				{
					num += DeleteLoose(text);
				}
			}
		}
		return num;
	}

	private static int DeleteLoose(string dir)
	{
		int num = 0;
		foreach (string item in SafeFiles(dir))
		{
			try
			{
				File.SetAttributes(item, FileAttributes.Normal);
				File.Delete(item);
			}
			catch
			{
				num++;
			}
		}
		try
		{
			Directory.Delete(dir, recursive: true);
		}
		catch
		{
		}
		return num;
	}

	private static IEnumerable<string> SafeFiles(string dir)
	{
		try
		{
			return Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
		}
		catch
		{
			return new string[0];
		}
	}

	public static string FormatSize(long b)
	{
		if (b < 1024)
		{
			return b + " Б";
		}
		if (b < 1048576)
		{
			return ((double)b / 1024.0).ToString("0.0") + " КБ";
		}
		if (b < 1073741824)
		{
			return ((double)b / 1024.0 / 1024.0).ToString("0.0") + " МБ";
		}
		return ((double)b / 1024.0 / 1024.0 / 1024.0).ToString("0.00") + " ГБ";
	}
}

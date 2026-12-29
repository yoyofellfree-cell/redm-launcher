using System;
using System.Collections.Generic;

namespace RedZLauncher;

internal class LauncherConfig
{
	public string ServerName = "RedZ RolePlay";

	public string Address = "";

	public string Connect = "";

	public string Discord = "";

	public bool AutoUpdateZapret = true;

	public int TimeoutMs = 6000;

	public int ProbeSize = 131072;

	public int Rounds = 3;

	public List<TestTarget> RedMTargets = new List<TestTarget>();

	public List<TestTarget> RockstarTargets = new List<TestTarget>();

	public List<TestTarget> DiscordTargets = new List<TestTarget>();

	public List<TestTarget> YouTubeTargets = new List<TestTarget>();

	public List<KeyValuePair<string, string>> Social = new List<KeyValuePair<string, string>>();

	public List<KeyValuePair<string, string>> Guides = new List<KeyValuePair<string, string>>();

	public string GuidesChannel = "";

	private static readonly string[,] DefaultRedM = new string[5, 2]
	{
		{ "Cfx: авторизация", "https://lambda.fivem.net/" },
		{ "Cfx: политики", "https://policy-live.fivem.net/" },
		{ "Cfx: ключи", "https://keymaster.fivem.net/" },
		{ "Cfx: контент", "https://content.cfx.re/" },
		{ "RedM: обновления", "https://runtime.fivem.net/" }
	};

	private static readonly string[,] DefaultRockstar = new string[4, 2]
	{
		{ "Rockstar: вход", "https://signin.rockstargames.com/" },
		{ "Rockstar: ROS", "https://prod.ros.rockstargames.com/" },
		{ "Rockstar: облако", "https://prod.cloud.rockstargames.com/" },
		{ "Rockstar: Social Club", "https://socialclub.rockstargames.com/" }
	};

	private static readonly string[,] DefaultDiscord = new string[4, 2]
	{
		{ "Discord: сайт", "https://discord.com/" },
		{ "Discord: шлюз", "https://gateway.discord.gg/" },
		{ "Discord: CDN", "https://cdn.discordapp.com/" },
		{ "Discord: обновления", "https://updates.discord.com/" }
	};

	private static readonly string[,] DefaultYouTube = new string[3, 2]
	{
		{ "YouTube: сайт", "https://www.youtube.com/" },
		{ "YouTube: превью", "https://i.ytimg.com/vi/dQw4w9WgXcQ/hqdefault.jpg" },
		{ "YouTube: видео", "https://redirector.googlevideo.com/report_mapping" }
	};

	public string ConnectTarget
	{
		get
		{
			if (Connect.Length <= 0)
			{
				return Address;
			}
			return Connect;
		}
	}

	public bool HasAddress
	{
		get
		{
			if (Address.Length > 0)
			{
				return !Address.StartsWith("0.0.0.0");
			}
			return false;
		}
	}

	public static LauncherConfig Load(string path)
	{
		IniFile iniFile = new IniFile(path);
		LauncherConfig launcherConfig = new LauncherConfig();
		launcherConfig.ServerName = iniFile.Get("server", "name", launcherConfig.ServerName);
		launcherConfig.Address = iniFile.Get("server", "address", "").Replace("http://", "").TrimEnd('/');
		launcherConfig.Connect = iniFile.Get("server", "connect", "");
		launcherConfig.Discord = iniFile.Get("server", "discord", "");
		launcherConfig.AutoUpdateZapret = iniFile.Get("zapret", "auto_update", "1") != "0";
		if (int.TryParse(iniFile.Get("tests", "timeout_ms", ""), out var result) && result >= 1000)
		{
			launcherConfig.TimeoutMs = result;
		}
		if (int.TryParse(iniFile.Get("tests", "probe_size", ""), out result) && result >= 0)
		{
			launcherConfig.ProbeSize = result;
		}
		if (int.TryParse(iniFile.Get("tests", "rounds", ""), out result) && result >= 1 && result <= 10)
		{
			launcherConfig.Rounds = result;
		}
		launcherConfig.RedMTargets = LoadGroup(iniFile, "redm", DefaultRedM, TestGroup.RedM);
		launcherConfig.RockstarTargets = LoadGroup(iniFile, "rockstar", DefaultRockstar, TestGroup.Rockstar);
		launcherConfig.DiscordTargets = LoadGroup(iniFile, "discord", DefaultDiscord, TestGroup.Discord);
		launcherConfig.YouTubeTargets = LoadGroup(iniFile, "youtube", DefaultYouTube, TestGroup.YouTube);
		foreach (KeyValuePair<string, string> item in iniFile.Section("social"))
		{
			if (item.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase))
			{
				launcherConfig.Social.Add(item);
			}
		}
		if (launcherConfig.Discord.Length > 0 && !launcherConfig.Social.Exists((KeyValuePair<string, string> kv) => kv.Key.Equals("Discord", StringComparison.OrdinalIgnoreCase)))
		{
			launcherConfig.Social.Add(new KeyValuePair<string, string>("Discord", launcherConfig.Discord));
		}
		launcherConfig.GuidesChannel = iniFile.Get("guides", "channel", "");
		foreach (KeyValuePair<string, string> item2 in iniFile.Section("guides"))
		{
			if (!item2.Key.Equals("channel", StringComparison.OrdinalIgnoreCase) && item2.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase))
			{
				launcherConfig.Guides.Add(item2);
			}
		}
		return launcherConfig;
	}

	private static List<TestTarget> LoadGroup(IniFile ini, string section, string[,] defaults, TestGroup group)
	{
		List<TestTarget> list = new List<TestTarget>();
		if (ini.HasSection(section))
		{
			foreach (KeyValuePair<string, string> item in ini.Section(section))
			{
				if (item.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase))
				{
					list.Add(new TestTarget
					{
						Name = item.Key,
						Url = item.Value,
						Group = group
					});
				}
			}
		}
		else
		{
			for (int i = 0; i < defaults.GetLength(0); i++)
			{
				list.Add(new TestTarget
				{
					Name = defaults[i, 0],
					Url = defaults[i, 1],
					Group = group
				});
			}
		}
		return list;
	}

	public List<TestTarget> BuildTargets()
	{
		List<TestTarget> list = new List<TestTarget>();
		if (HasAddress)
		{
			string text = "http://" + Address;
			list.Add(new TestTarget
			{
				Name = "Сервер: info.json",
				Url = text + "/info.json",
				Group = TestGroup.Server,
				ReadAll = true,
				MinBytes = 1
			});
			list.Add(new TestTarget
			{
				Name = "Сервер: players.json",
				Url = text + "/players.json",
				Group = TestGroup.Server,
				ReadAll = true,
				MinBytes = 1
			});
			list.Add(new TestTarget
			{
				Name = "Сервер: игровой UDP",
				Url = Address,
				Group = TestGroup.Server,
				Udp = true
			});
			if (ProbeSize > 0)
			{
				list.Add(new TestTarget
				{
					Name = "Сервер: загрузка " + ProbeSize / 1024 + " КБ",
					Url = text + "/redz-launcher-probe/blob?size=" + ProbeSize,
					Group = TestGroup.Server,
					MinBytes = ProbeSize,
					OptionalOn404 = true
				});
			}
		}
		if (Connect.IndexOf("cfx.re/join/", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			list.Add(new TestTarget
			{
				Name = "Cfx: ссылка " + Connect,
				Url = "https://" + Connect.Replace("https://", "").Replace("http://", ""),
				Group = TestGroup.RedM,
				RequireHeader = "x-citizenfx-url"
			});
		}
		list.AddRange(RedMTargets);
		list.AddRange(RockstarTargets);
		list.AddRange(DiscordTargets);
		list.AddRange(YouTubeTargets);
		return list;
	}
}

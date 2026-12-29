using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RedZLauncher;

internal class IniFile
{
	public readonly string Path;

	private readonly List<KeyValuePair<string, List<KeyValuePair<string, string>>>> sections = new List<KeyValuePair<string, List<KeyValuePair<string, string>>>>();

	public IniFile(string path)
	{
		Path = path;
		if (!File.Exists(path))
		{
			return;
		}
		List<KeyValuePair<string, string>> section = GetSection("", create: true);
		string[] array = File.ReadAllLines(path, Encoding.UTF8);
		foreach (string text in array)
		{
			string text2 = text.Trim();
			if (text2.Length == 0 || text2[0] == ';' || text2[0] == '#')
			{
				continue;
			}
			if (text2[0] == '[' && text2.EndsWith("]"))
			{
				section = GetSection(text2.Substring(1, text2.Length - 2).Trim(), create: true);
				continue;
			}
			int num = text2.IndexOf('=');
			if (num > 0)
			{
				section.Add(new KeyValuePair<string, string>(text2.Substring(0, num).Trim(), text2.Substring(num + 1).Trim()));
			}
		}
	}

	private List<KeyValuePair<string, string>> GetSection(string name, bool create)
	{
		foreach (KeyValuePair<string, List<KeyValuePair<string, string>>> section in sections)
		{
			if (string.Equals(section.Key, name, StringComparison.OrdinalIgnoreCase))
			{
				return section.Value;
			}
		}
		if (!create)
		{
			return null;
		}
		List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
		sections.Add(new KeyValuePair<string, List<KeyValuePair<string, string>>>(name, list));
		return list;
	}

	public List<KeyValuePair<string, string>> Section(string name)
	{
		return GetSection(name, create: false) ?? new List<KeyValuePair<string, string>>();
	}

	public bool HasSection(string name)
	{
		return GetSection(name, create: false) != null;
	}

	public string Get(string section, string key, string def)
	{
		foreach (KeyValuePair<string, string> item in Section(section))
		{
			if (string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase))
			{
				return item.Value;
			}
		}
		return def;
	}

	public void Set(string section, string key, string value)
	{
		List<KeyValuePair<string, string>> section2 = GetSection(section, create: true);
		for (int i = 0; i < section2.Count; i++)
		{
			if (string.Equals(section2[i].Key, key, StringComparison.OrdinalIgnoreCase))
			{
				section2[i] = new KeyValuePair<string, string>(section2[i].Key, value);
				return;
			}
		}
		section2.Add(new KeyValuePair<string, string>(key, value));
	}

	public void Save()
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (KeyValuePair<string, List<KeyValuePair<string, string>>> section in sections)
		{
			if (section.Key.Length == 0 && section.Value.Count == 0)
			{
				continue;
			}
			if (section.Key.Length > 0)
			{
				stringBuilder.Append('[').Append(section.Key).Append("]\r\n");
			}
			foreach (KeyValuePair<string, string> item in section.Value)
			{
				stringBuilder.Append(item.Key).Append('=').Append(item.Value)
					.Append("\r\n");
			}
			stringBuilder.Append("\r\n");
		}
		File.WriteAllText(Path, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
	}
}

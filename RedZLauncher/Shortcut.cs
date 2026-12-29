using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace RedZLauncher;

internal static class Shortcut
{
	public static string Name = "RedZ RolePlay";

	private static string DesktopLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk");

	private static string StartMenuLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk");

	public static bool DesktopExists => File.Exists(DesktopLink);

	public static void Create()
	{
		Write(DesktopLink);
		Write(StartMenuLink);
	}

	public static void FixMoved()
	{
		string[] array = new string[2] { DesktopLink, StartMenuLink };
		foreach (string path in array)
		{
			if (!File.Exists(path))
			{
				continue;
			}
			try
			{
				string a = ReadTarget(path);
				if (!string.Equals(a, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
				{
					Write(path);
				}
			}
			catch
			{
			}
		}
	}

	private static void Write(string path)
	{
		object o = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
		object o2 = Invoke(o, "CreateShortcut", path);
		Set(o2, "TargetPath", Application.ExecutablePath);
		Set(o2, "WorkingDirectory", Path.GetDirectoryName(Application.ExecutablePath));
		Set(o2, "IconLocation", Application.ExecutablePath + ",0");
		Set(o2, "Description", "Лаунчер сервера " + Name);
		Invoke(o2, "Save", new object[0]);
	}

	private static string ReadTarget(string path)
	{
		object o = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
		object obj = Invoke(o, "CreateShortcut", path);
		return (string)obj.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, obj, null);
	}

	private static object Invoke(object o, string method, params object[] args)
	{
		return o.GetType().InvokeMember(method, BindingFlags.InvokeMethod, null, o, args);
	}

	private static void Set(object o, string prop, object value)
	{
		o.GetType().InvokeMember(prop, BindingFlags.SetProperty, null, o, new object[1] { value });
	}
}

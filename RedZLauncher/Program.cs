using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace RedZLauncher;

internal static class Program
{
	[STAThread]
	private static void Main(string[] args)
	{
		bool flag = args.Contains("--elevated");
		string startAction = (from a in args
			where a.StartsWith("--then=")
			select a.Substring(7)).FirstOrDefault() ?? "";
		bool createdNew;
		using Mutex mutex = new Mutex(initiallyOwned: true, "RedZLauncher_SingleInstance", out createdNew);
		if (!createdNew && flag)
		{
			try
			{
				createdNew = mutex.WaitOne(10000);
			}
			catch (AbandonedMutexException)
			{
				createdNew = true;
			}
		}
		if (!createdNew)
		{
			MessageBox.Show("Лаунчер уже запущен (проверьте значок в трее).", "RedZ Launcher");
			return;
		}
		Tester.InitNetwork();
		Sfx.Init();
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		Application.Run(new MainForm(startAction, flag));
	}
}

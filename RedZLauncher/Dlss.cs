using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace RedZLauncher;

internal static class Dlss
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private class WinTrustFileInfo
	{
		public uint cbStruct = (uint)Marshal.SizeOf(typeof(WinTrustFileInfo));

		public string pcwszFilePath;

		public IntPtr hFile = IntPtr.Zero;

		public IntPtr pgKnownSubject = IntPtr.Zero;
	}

	[StructLayout(LayoutKind.Sequential)]
	private class WinTrustData
	{
		public uint cbStruct = (uint)Marshal.SizeOf(typeof(WinTrustData));

		public IntPtr pPolicyCallbackData = IntPtr.Zero;

		public IntPtr pSIPClientData = IntPtr.Zero;

		public uint dwUIChoice = 2u;

		public uint fdwRevocationChecks;

		public uint dwUnionChoice = 1u;

		public IntPtr pFile;

		public uint dwStateAction;

		public IntPtr hWVTStateData = IntPtr.Zero;

		public IntPtr pwszURLReference = IntPtr.Zero;

		public uint dwProvFlags = 4096u;

		public uint dwUIContext;

		public IntPtr pSignatureSettings = IntPtr.Zero;
	}

	private const string Url = "https://raw.githubusercontent.com/NVIDIA/DLSS/main/lib/Windows_x86_64/rel/nvngx_dlss.dll";

	private const string FileName = "nvngx_dlss.dll";

	private static readonly TimeSpan RecheckAfter = TimeSpan.FromDays(7.0);

	public static string TargetPath => Path.Combine(RedMCache.DataDir, "cache", "subprocess", "nvngx_dlss.dll");

	private static string CachePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RedZLauncher", "dlss", "nvngx_dlss.dll");

	public static Version CachedVersion => FileVersionOf(CachePath);

	public static Version InstalledVersion => FileVersionOf(TargetPath);

	public static bool HasNvidiaGpu()
	{
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}");
			if (registryKey == null)
			{
				return false;
			}
			foreach (string item in from n in registryKey.GetSubKeyNames()
				where Regex.IsMatch(n, "^\\d{4}$")
				select n)
			{
				using RegistryKey registryKey2 = registryKey.OpenSubKey(item);
				string text = ((registryKey2 == null) ? null : (registryKey2.GetValue("ProviderName") as string));
				if (text != null && text.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	public static Version FileVersionOf(string path)
	{
		try
		{
			if (!File.Exists(path))
			{
				return null;
			}
			FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(path);
			return new Version(versionInfo.FileMajorPart, versionInfo.FileMinorPart, versionInfo.FileBuildPart, versionInfo.FilePrivatePart);
		}
		catch
		{
			return null;
		}
	}

	public static Version Download(Action<string> log)
	{
		Version cachedVersion = CachedVersion;
		if (cachedVersion != null && DateTime.Now - File.GetLastWriteTime(CachePath) < RecheckAfter)
		{
			return cachedVersion;
		}
		string text = CachePath + ".download";
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(CachePath));
			if (cachedVersion == null)
			{
				log("Скачиваю DLSS от NVIDIA (~60 МБ)…");
			}
			using (WebClient webClient = new WebClient())
			{
				webClient.Headers[HttpRequestHeader.UserAgent] = "RedZLauncher/1.0";
				webClient.DownloadFile("https://raw.githubusercontent.com/NVIDIA/DLSS/main/lib/Windows_x86_64/rel/nvngx_dlss.dll", text);
			}
			if (!IsSignedByNvidia(text))
			{
				throw new Exception("файл не подписан NVIDIA — не используем");
			}
			Version version = FileVersionOf(text);
			if (cachedVersion == null || (version != null && version > cachedVersion))
			{
				File.Copy(text, CachePath, overwrite: true);
				log(string.Concat("DLSS ", version, " загружен."));
			}
			else
			{
				File.SetLastWriteTime(CachePath, DateTime.Now);
			}
			return CachedVersion;
		}
		catch (Exception ex)
		{
			if (cachedVersion == null && TakeFromGameFolder(log))
			{
				return CachedVersion;
			}
			if (cachedVersion == null)
			{
				log("Не удалось скачать DLSS: " + ex.Message);
			}
			return cachedVersion;
		}
		finally
		{
			try
			{
				File.Delete(text);
			}
			catch
			{
			}
		}
	}

	private static bool TakeFromGameFolder(Action<string> log)
	{
		string text = GameFolder();
		if (text == null)
		{
			return false;
		}
		string text2 = Path.Combine(text, "nvngx_dlss.dll");
		Version version = FileVersionOf(text2);
		if (version == null || version.Major < 3 || !IsSignedByNvidia(text2))
		{
			return false;
		}
		Directory.CreateDirectory(Path.GetDirectoryName(CachePath));
		File.Copy(text2, CachePath, overwrite: true);
		log(string.Concat("DLSS ", version, " взят из папки RDR2."));
		return true;
	}

	private static string GameFolder()
	{
		try
		{
			string path = Path.Combine(Path.GetDirectoryName(RedMCache.DataDir), "CitizenFX.ini");
			if (!File.Exists(path))
			{
				return null;
			}
			string[] array = File.ReadAllLines(path);
			foreach (string text in array)
			{
				if (text.StartsWith("IVPath=", StringComparison.OrdinalIgnoreCase))
				{
					return text.Substring(7).Trim();
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public static bool Install(Action<string> log)
	{
		Version cachedVersion = CachedVersion;
		if (cachedVersion == null || RedMCache.IsRedMRunning())
		{
			return false;
		}
		Version installedVersion = InstalledVersion;
		if (installedVersion != null && installedVersion == cachedVersion)
		{
			return true;
		}
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(TargetPath));
			File.Copy(CachePath, TargetPath, overwrite: true);
			log(string.Concat("DLSS ", cachedVersion, " установлен в RedM."));
			return true;
		}
		catch (Exception ex)
		{
			log("Не удалось установить DLSS: " + ex.Message);
			return false;
		}
	}

	public static void Remove(Action<string> log)
	{
		try
		{
			if (File.Exists(TargetPath))
			{
				File.Delete(TargetPath);
				log("DLSS убран из RedM — игра вернётся к встроенному сглаживанию.");
			}
		}
		catch (Exception ex)
		{
			log("Не удалось убрать DLSS (закройте RedM): " + ex.Message);
		}
	}

	private static bool IsSignedByNvidia(string path)
	{
		try
		{
			X509Certificate x509Certificate = X509Certificate.CreateFromSignedFile(path);
			if (x509Certificate.Subject.IndexOf("O=NVIDIA Corporation", StringComparison.OrdinalIgnoreCase) < 0)
			{
				return false;
			}
		}
		catch
		{
			return false;
		}
		return VerifyTrust(path);
	}

	[DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
	private static extern int WinVerifyTrust(IntPtr hwnd, [In] ref Guid action, WinTrustData data);

	private static bool VerifyTrust(string path)
	{
		WinTrustFileInfo winTrustFileInfo = new WinTrustFileInfo();
		winTrustFileInfo.pcwszFilePath = path;
		WinTrustFileInfo structure = winTrustFileInfo;
		IntPtr intPtr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WinTrustFileInfo)));
		try
		{
			Marshal.StructureToPtr(structure, intPtr, fDeleteOld: false);
			WinTrustData winTrustData = new WinTrustData();
			winTrustData.pFile = intPtr;
			WinTrustData data = winTrustData;
			Guid action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
			return WinVerifyTrust(IntPtr.Zero, ref action, data) == 0;
		}
		finally
		{
			Marshal.DestroyStructure(intPtr, typeof(WinTrustFileInfo));
			Marshal.FreeHGlobal(intPtr);
		}
	}
}

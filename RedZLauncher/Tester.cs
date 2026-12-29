using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Cache;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace RedZLauncher;

internal static class Tester
{
	public static void InitNetwork()
	{
		ServicePointManager.DefaultConnectionLimit = 128;
		ServicePointManager.Expect100Continue = false;
		try
		{
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13;
		}
		catch (NotSupportedException)
		{
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
		}
	}

	public static List<CheckResult> RunAll(List<TestTarget> targets, int timeoutMs)
	{
		string group = Guid.NewGuid().ToString("N");
		CheckResult[] results = new CheckResult[targets.Count];
		List<Thread> list = new List<Thread>();
		for (int i = 0; i < targets.Count; i++)
		{
			int idx = i;
			Thread thread = new Thread(() =>
			{
				results[idx] = (targets[idx].Udp ? CheckUdp(targets[idx], timeoutMs) : Check(targets[idx], timeoutMs, group));
			});
			thread.IsBackground = true;
			Thread thread2 = thread;
			thread2.Start();
			list.Add(thread2);
		}
		foreach (Thread item in list)
		{
			item.Join(timeoutMs * 3 + 2000);
		}
		for (int num = 0; num < results.Length; num++)
		{
			if (results[num] == null)
			{
				results[num] = new CheckResult
				{
					Target = targets[num],
					Ok = false,
					Ms = timeoutMs,
					Detail = "нет ответа"
				};
			}
		}
		return results.ToList();
	}

	public static CheckResult Check(TestTarget t, int timeoutMs, string group)
	{
		CheckResult checkResult = new CheckResult();
		checkResult.Target = t;
		CheckResult checkResult2 = checkResult;
		Stopwatch stopwatch = Stopwatch.StartNew();
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(t.Url);
			httpWebRequest.Method = "GET";
			httpWebRequest.Timeout = timeoutMs;
			httpWebRequest.ReadWriteTimeout = timeoutMs;
			httpWebRequest.KeepAlive = false;
			httpWebRequest.AllowAutoRedirect = false;
			httpWebRequest.ConnectionGroupName = group;
			httpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) RedZLauncher/1.0";
			httpWebRequest.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
			HttpWebResponse httpWebResponse;
			try
			{
				httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			}
			catch (WebException ex)
			{
				if (ex.Response == null)
				{
					throw;
				}
				httpWebResponse = (HttpWebResponse)ex.Response;
			}
			using (httpWebResponse)
			{
				int statusCode = (int)httpWebResponse.StatusCode;
				if (statusCode == 404 && t.OptionalOn404)
				{
					checkResult2.Skipped = true;
					checkResult2.Ok = true;
					checkResult2.Detail = "пробник не установлен на сервере";
					return checkResult2;
				}
				if (t.RequireHeader != null && string.IsNullOrEmpty(httpWebResponse.Headers[t.RequireHeader]))
				{
					checkResult2.Ms = stopwatch.ElapsedMilliseconds;
					checkResult2.Detail = "ответ без " + t.RequireHeader + " (HTTP " + statusCode + ")";
					return checkResult2;
				}
				long contentLength = httpWebResponse.ContentLength;
				long limit = (t.ReadAll ? 8388608 : ((t.MinBytes > 0) ? t.MinBytes : 65536));
				long num = ReadBody(httpWebResponse, limit, timeoutMs * 2, stopwatch, out var eof);
				checkResult2.Ms = stopwatch.ElapsedMilliseconds;
				if (t.ReadAll && (!eof || (contentLength > 0 && num < contentLength)))
				{
					checkResult2.Detail = "оборвалось на " + num / 1024 + " КБ" + ((contentLength > 0) ? (" из " + contentLength / 1024) : "");
					return checkResult2;
				}
				if (t.MinBytes > 0 && num < t.MinBytes)
				{
					checkResult2.Detail = "оборвалось на " + num / 1024 + " КБ";
					return checkResult2;
				}
				checkResult2.Ok = true;
				checkResult2.Detail = "HTTP " + statusCode + ((num >= 1024) ? (", " + num / 1024 + " КБ") : "");
			}
		}
		catch (WebException ex2)
		{
			checkResult2.Detail = Describe(ex2);
		}
		catch (IOException ex3)
		{
			checkResult2.Detail = "обрыв: " + ex3.Message;
		}
		catch (Exception ex4)
		{
			checkResult2.Detail = ex4.Message;
		}
		checkResult2.Ms = stopwatch.ElapsedMilliseconds;
		return checkResult2;
	}

	public static CheckResult CheckUdp(TestTarget t, int timeoutMs)
	{
		CheckResult checkResult = new CheckResult();
		checkResult.Target = t;
		CheckResult checkResult2 = checkResult;
		Stopwatch stopwatch = Stopwatch.StartNew();
		try
		{
			int num = t.Url.LastIndexOf(':');
			string hostname = ((num > 0) ? t.Url.Substring(0, num) : t.Url);
			int port = ((num > 0) ? int.Parse(t.Url.Substring(num + 1)) : 30120);
			byte[] bytes = Encoding.ASCII.GetBytes("????getinfo redz");
			for (int i = 0; i < 4; i++)
			{
				bytes[i] = byte.MaxValue;
			}
			using UdpClient udpClient = new UdpClient();
			udpClient.Client.ReceiveTimeout = 1000;
			udpClient.Connect(hostname, port);
			while (stopwatch.ElapsedMilliseconds < timeoutMs)
			{
				udpClient.Send(bytes, bytes.Length);
				try
				{
					IPEndPoint remoteEP = null;
					byte[] array = udpClient.Receive(ref remoteEP);
					string text = Encoding.ASCII.GetString(array, 4, Math.Max(0, array.Length - 4));
					if (array.Length > 4 && array[0] == byte.MaxValue && text.StartsWith("infoResponse"))
					{
						checkResult2.Ok = true;
						checkResult2.Ms = stopwatch.ElapsedMilliseconds;
						checkResult2.Detail = "ответ получен";
						return checkResult2;
					}
				}
				catch (SocketException ex)
				{
					if (ex.SocketErrorCode == SocketError.ConnectionReset)
					{
						checkResult2.Detail = "порт закрыт";
						checkResult2.Ms = stopwatch.ElapsedMilliseconds;
						return checkResult2;
					}
				}
			}
			checkResult2.Detail = "таймаут";
		}
		catch (Exception ex2)
		{
			checkResult2.Detail = ex2.Message;
		}
		checkResult2.Ms = stopwatch.ElapsedMilliseconds;
		return checkResult2;
	}

	private static long ReadBody(HttpWebResponse resp, long limit, int deadlineMs, Stopwatch sw, out bool eof)
	{
		long num = 0L;
		eof = false;
		byte[] array = new byte[16384];
		using (Stream stream = resp.GetResponseStream())
		{
			int num2;
			for (; num < limit; num += num2)
			{
				if (sw.ElapsedMilliseconds > deadlineMs)
				{
					return num;
				}
				num2 = stream.Read(array, 0, array.Length);
				if (num2 <= 0)
				{
					eof = true;
					break;
				}
			}
		}
		return num;
	}

	private static string Describe(WebException ex)
	{
		switch (ex.Status)
		{
		case WebExceptionStatus.Timeout:
			return "таймаут";
		case WebExceptionStatus.ConnectFailure:
			return "нет соединения";
		case WebExceptionStatus.NameResolutionFailure:
			return "DNS не нашёл адрес";
		case WebExceptionStatus.TrustFailure:
		case WebExceptionStatus.SecureChannelFailure:
			return "TLS не прошёл";
		case WebExceptionStatus.ReceiveFailure:
		case WebExceptionStatus.ConnectionClosed:
			return "соединение сброшено";
		default:
			return ex.Status.ToString();
		}
	}
}

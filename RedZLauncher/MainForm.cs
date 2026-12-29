using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RedZLauncher;

internal class MainForm : WidgetHost
{
	private const int W = 980;

	private const int H = 640;

	private const string NoBypass = "Без обхода";

	private const int LogoIn = 800;

	private const int LogoHold = 1500;

	private const int MoveEnd = 2400;

	private const int UiIn = 2100;

	private const int UiEnd = 2800;

	private static readonly RectangleF LogoFinal = new RectangleF(32f, 50f, 112f, 132f);

	private readonly string baseDir = AppDomain.CurrentDomain.BaseDirectory;

	private readonly LauncherConfig config;

	private readonly IniFile settings;

	private ZapretManager zapret;

	private List<Strategy> strategies = new List<Strategy>();

	private Strategy selected;

	private bool autoBypass = true;

	private bool dlssEnabled = true;

	private readonly bool hasNvidia = Dlss.HasNvidiaGpu();

	private string serverLine = "ПРОВЕРКА СЕРВЕРА…";

	private bool serverOnline;

	private bool testing;

	private float progressValue;

	private int guideIndex;

	private readonly Dictionary<string, Image> thumbs = new Dictionary<string, Image>();

	private LogWidget log;

	private ProgressWidget progress;

	private ButtonWidget btnPlay;

	private ButtonWidget btnToggle;

	private ButtonWidget btnTest;

	private ButtonWidget btnStrategy;

	private ButtonWidget btnCacheConn;

	private ButtonWidget btnCacheFull;

	private NotifyIcon tray;

	private System.Windows.Forms.Timer statusTimer;

	private Bitmap bgCache;

	private readonly Stopwatch splash = new Stopwatch();

	private long splashSkip;

	private bool whooshPlayed;

	private volatile bool busy;

	private volatile bool cancelTest;

	private bool reallyExit;

	private static readonly Font FTitle = Theme.HeadlineFont(38f);

	private static readonly Font FSmall = Theme.DisplayFont(14f);

	private static readonly Font FBody = Theme.Body(13f);

	private static readonly Font FStatus = Theme.BodyBold(13f);

	private readonly string startAction;

	private readonly bool restarted;

	private volatile bool updateRetryPending;

	private bool foreignWinws;

	private string dlssStatus = "";

	private long dlssStatusAt = -10000L;

	private bool SplashActive => SplashTime < 2800;

	private long SplashTime => splash.ElapsedMilliseconds + splashSkip;

	protected override bool Animating
	{
		get
		{
			if (!SplashActive && !testing)
			{
				return !serverOnline;
			}
			return true;
		}
	}

	private static bool IsAdmin
	{
		get
		{
			using WindowsIdentity ntIdentity = WindowsIdentity.GetCurrent();
			return new WindowsPrincipal(ntIdentity).IsInRole(WindowsBuiltInRole.Administrator);
		}
	}

	public MainForm(string startAction, bool restarted)
		: base(980, 640)
	{
		this.startAction = startAction ?? "";
		this.restarted = restarted;
		if (restarted)
		{
			splashSkip = 2800L;
		}
		config = LauncherConfig.Load(Path.Combine(baseDir, "launcher.ini"));
		settings = new IniFile(Path.Combine(baseDir, "settings.ini"));
		autoBypass = settings.Get("settings", "auto", "1") == "1";
		Sfx.Enabled = settings.Get("settings", "sound", "1") == "1";
		dlssEnabled = settings.Get("settings", "dlss", "1") == "1";
		Text = config.ServerName;
		StartPosition = FormStartPosition.CenterScreen;
		try
		{
			Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch
		{
		}
		UiAlpha = 0f;
		BuildUi();
		Shown += (object param0, EventArgs param1) =>
		{
			splash.Start();
			Init();
		};
		KeyPreview = true;
		KeyDown += (object s, KeyEventArgs e) =>
		{
			if (SplashActive && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return || e.KeyCode == Keys.Escape))
			{
				SkipSplash();
			}
		};
		FormClosing += OnClosing;
	}

	private void BuildUi()
	{
		Widgets.Add(new ButtonWidget(860f, 0f, 40f, 40f, "", BtnStyle.Icon, ToggleSound)
		{
			Glyph = Glyphs.Speaker(() => Sfx.Enabled)
		});
		Widgets.Add(new ButtonWidget(900f, 0f, 40f, 40f, "", BtnStyle.Icon, () =>
		{
			WindowState = FormWindowState.Minimized;
		})
		{
			Glyph = Glyphs.Minimize
		});
		Widgets.Add(new ButtonWidget(940f, 0f, 40f, 40f, "", BtnStyle.Icon, () =>
		{
			Close();
		})
		{
			Glyph = Glyphs.Close
		});
		btnPlay = new ButtonWidget(32f, 198f, 492f, 66f, "ИГРАТЬ", BtnStyle.Primary, Play)
		{
			Sound = false,
			Font = Theme.HeadlineFont(30f)
		};
		Widgets.Add(btnPlay);
		float num = 282f;
		Widgets.Add(new CardWidget(32f, num, 492f, 178f, "ОБХОД БЛОКИРОВОК")
		{
			LineInset = 190f
		});
		Widgets.Add(new LabelWidget(300f, num + 12f, 208f, 20f, ZapretStatusText, FStatus, Theme.White)
		{
			Align = StringAlignment.Far,
			Color = () => (zapret == null || (!zapret.IsRunning && !foreignWinws)) ? Theme.Faint : Theme.White
		});
		btnStrategy = new ButtonWidget(48f, num + 42f, 460f, 38f, "", BtnStyle.Outline, ShowStrategyMenu)
		{
			Text = () => "Стратегия:  " + ((selected == null) ? "Без обхода" : selected.Name) + "   ▾",
			Font = Theme.Body(14f),
			Align = StringAlignment.Near
		};
		Widgets.Add(btnStrategy);
		btnToggle = new ButtonWidget(48f, num + 90f, 170f, 38f, "", BtnStyle.Outline, ToggleZapret)
		{
			Text = () => (zapret == null || (!zapret.IsRunning && !foreignWinws)) ? "ВКЛЮЧИТЬ" : "ВЫКЛЮЧИТЬ"
		};
		Widgets.Add(btnToggle);
		btnTest = new ButtonWidget(226f, num + 90f, 282f, 38f, "", BtnStyle.Outline, OnTestClick)
		{
			Text = () => (!testing) ? "ПОДОБРАТЬ СТРАТЕГИЮ" : "ОСТАНОВИТЬ ТЕСТ"
		};
		Widgets.Add(btnTest);
		Widgets.Add(new ButtonWidget(368f, num + 138f, 140f, 26f, "УДАЛИТЬ С ПК", BtnStyle.Ghost, RemoveZapret)
		{
			Align = StringAlignment.Far,
			Font = Theme.DisplayFont(14f)
		});
		Widgets.Add(new CheckWidget(48f, num + 138f, 316f, 26f, "Включать обход при нажатии «Играть»", () => autoBypass, () =>
		{
			autoBypass = !autoBypass;
			SaveSettings();
		}));
		progress = new ProgressWidget(33f, num + 174f, 490f, 3f, () => progressValue)
		{
			Visible = false
		};
		Widgets.Add(progress);
		num = 476f;
		Widgets.Add(new CardWidget(32f, num, 492f, 110f, "REDM"));
		btnCacheConn = new ButtonWidget(48f, num + 42f, 226f, 38f, "КЕШ ПОДКЛЮЧЕНИЯ", BtnStyle.Outline, () =>
		{
			ClearCache(full: false);
		});
		btnCacheFull = new ButtonWidget(282f, num + 42f, 226f, 38f, "ПОЛНАЯ ОЧИСТКА", BtnStyle.Outline, () =>
		{
			ClearCache(full: true);
		});
		Widgets.Add(btnCacheConn);
		Widgets.Add(btnCacheFull);
		CheckWidget checkWidget = new CheckWidget(48f, num + 82f, 300f, 24f, hasNvidia ? "DLSS 4.5 для видеокарт NVIDIA" : "DLSS 4.5 — только для видеокарт NVIDIA", () => hasNvidia && dlssEnabled, ToggleDlss);
		checkWidget.Enabled = hasNvidia;
		CheckWidget item = checkWidget;
		Widgets.Add(item);
		Widgets.Add(new LabelWidget(350f, num + 86f, 158f, 20f, DlssStatusText, Theme.Body(12f), Theme.Faint)
		{
			Align = StringAlignment.Far
		});
		float num2 = 556f;
		float num3 = 392f;
		Widgets.Add(new CardWidget(num2, 48f, num3, 322f, "ГАЙДЫ")
		{
			LineInset = ((config.Guides.Count > 1) ? 200 : 140)
		});
		if (config.GuidesChannel.Length > 0)
		{
			Widgets.Add(new ButtonWidget(num2 + num3 - 140f, 52f, 124f, 26f, "ВСЕ ВИДЕО  →", BtnStyle.Ghost, () =>
			{
				OpenUrl(config.GuidesChannel);
			})
			{
				Align = StringAlignment.Far,
				Font = Theme.DisplayFont(14f)
			});
		}
		if (config.Guides.Count > 1)
		{
			Widgets.Add(new ButtonWidget(num2 + num3 - 196f, 50f, 26f, 28f, "‹", BtnStyle.Ghost, () =>
			{
				guideIndex = (guideIndex + config.Guides.Count - 1) % config.Guides.Count;
				LoadThumbAsync();
			})
			{
				Font = Theme.Body(20f)
			});
			Widgets.Add(new ButtonWidget(num2 + num3 - 170f, 50f, 26f, 28f, "›", BtnStyle.Ghost, () =>
			{
				guideIndex = (guideIndex + 1) % config.Guides.Count;
				LoadThumbAsync();
			})
			{
				Font = Theme.Body(20f)
			});
		}
		if (config.Guides.Count > 0)
		{
			Widgets.Add(new VideoWidget(num2 + 16f, 86f, num3 - 32f, 270f, CurrentThumb, () => config.Guides[guideIndex].Key, () =>
			{
				OpenUrl(config.Guides[guideIndex].Value);
			}));
		}
		else
		{
			Widgets.Add(new LabelWidget(num2 + 16f, 90f, num3 - 32f, 40f, () => "Гайды появятся здесь — добавьте их в launcher.ini, раздел [guides].", FBody, Theme.Faint)
			{
				Wrap = true
			});
		}
		Widgets.Add(new CardWidget(num2, 386f, num3, 200f, "ЖУРНАЛ")
		{
			LineInset = 130f
		});
		Widgets.Add(new ButtonWidget(num2 + num3 - 130f, 390f, 114f, 26f, "КОПИРОВАТЬ", BtnStyle.Ghost, CopyLog)
		{
			Align = StringAlignment.Far,
			Font = Theme.DisplayFont(14f)
		});
		log = new LogWidget(num2 + 16f, 422f, num3 - 32f, 154f);
		Widgets.Add(log);
		float num4 = 32f;
		foreach (KeyValuePair<string, string> item3 in config.Social)
		{
			string url = item3.Value;
			ButtonWidget buttonWidget = new ButtonWidget(num4, 600f, 122f, 28f, item3.Key.ToUpperInvariant(), BtnStyle.Pill, () =>
			{
				OpenUrl(url);
			});
			buttonWidget.Font = Theme.DisplayFont(14f);
			buttonWidget.Glyph = SocialGlyph(item3.Key, url);
			ButtonWidget item2 = buttonWidget;
			Widgets.Add(item2);
			num4 += 130f;
		}
		Widgets.Add(new ButtonWidget(640f, 600f, 150f, 28f, "ЯРЛЫК НА СТОЛ", BtnStyle.Ghost, CreateShortcut)
		{
			Align = StringAlignment.Far,
			Font = Theme.DisplayFont(14f)
		});
		Widgets.Add(new ButtonWidget(800f, 600f, 148f, 28f, "ПАПКА REDM", BtnStyle.Ghost, OpenRedMFolder)
		{
			Align = StringAlignment.Far,
			Font = Theme.DisplayFont(14f)
		});
		tray = new NotifyIcon
		{
			Text = config.ServerName,
			Icon = (Icon ?? SystemIcons.Application),
			Visible = false
		};
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
		contextMenuStrip.Renderer = new MonoMenuRenderer();
		ContextMenuStrip contextMenuStrip2 = contextMenuStrip;
		contextMenuStrip2.Items.Add("Открыть", null, (object param0, EventArgs param1) =>
		{
			RestoreFromTray();
		});
		contextMenuStrip2.Items.Add("Выключить обход и выйти", null, (object param0, EventArgs param1) =>
		{
			reallyExit = true;
			Close();
		});
		foreach (ToolStripItem item4 in contextMenuStrip2.Items)
		{
			item4.ForeColor = Theme.White;
		}
		tray.ContextMenuStrip = contextMenuStrip2;
		tray.DoubleClick += (object param0, EventArgs param1) =>
		{
			RestoreFromTray();
		};
	}

	private static Action<Graphics, RectangleF, Color> SocialGlyph(string name, string url)
	{
		string text = (name + " " + url).ToLowerInvariant();
		if (text.Contains("rutube"))
		{
			return Glyphs.RuTube;
		}
		if (text.Contains("youtube") || text.Contains("youtu.be"))
		{
			return Glyphs.YouTube;
		}
		if (text.Contains("vk.com") || text.StartsWith("vk"))
		{
			return Glyphs.VK;
		}
		if (text.Contains("discord"))
		{
			return Glyphs.Discord;
		}
		return null;
	}

	private string ZapretStatusText()
	{
		if (zapret == null)
		{
			return "● НЕДОСТУПЕН";
		}
		if (foreignWinws)
		{
			return "● РАБОТАЕТ ВНЕ ЛАУНЧЕРА";
		}
		if (!zapret.IsRunning)
		{
			return "○ ВЫКЛЮЧЕН";
		}
		return "● РАБОТАЕТ";
	}

	private void SkipSplash()
	{
		if (SplashActive)
		{
			splashSkip = 2800 - splash.ElapsedMilliseconds;
		}
	}

	private static float Ease(float t)
	{
		t = Math.Max(0f, Math.Min(1f, t));
		return t * t * (3f - 2f * t);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (SplashActive)
		{
			SkipSplash();
		}
		else
		{
			base.OnMouseDown(e);
		}
	}

	protected override void PaintBackground(Graphics g)
	{
		g.Clear(Color.Black);
		float num = SplashTime;
		UiAlpha = Ease((num - 2100f) / 700f);
		float num2 = Ease((num - 1500f) / 900f);
		if (num2 > 0.01f)
		{
			Bitmap bitmap = BackgroundBitmap();
			if (num2 >= 0.99f)
			{
				g.DrawImageUnscaled(bitmap, 0, 0);
			}
			else
			{
				Theme.DrawImage(g, bitmap, new RectangleF(0f, 0f, bitmap.Width, bitmap.Height), num2);
			}
		}
		if (!whooshPlayed && num >= 1300f && num < 2400f)
		{
			whooshPlayed = true;
			Sfx.Intro();
		}
	}

	private Bitmap BackgroundBitmap()
	{
		if (bgCache != null && bgCache.Width == ClientSize.Width && bgCache.Height == ClientSize.Height)
		{
			return bgCache;
		}
		if (bgCache != null)
		{
			bgCache.Dispose();
		}
		bgCache = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
		using (Graphics graphics = Graphics.FromImage(bgCache))
		{
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			Rectangle rect = new Rectangle(0, 0, bgCache.Width, bgCache.Height);
			if (Theme.Background != null)
			{
				float num = Math.Max((float)rect.Width / (float)Theme.Background.Width, (float)rect.Height / (float)Theme.Background.Height);
				float num2 = (float)Theme.Background.Width * num;
				float num3 = (float)Theme.Background.Height * num;
				graphics.DrawImage(Theme.Background, ((float)rect.Width - num2) / 2f, ((float)rect.Height - num3) / 2f, num2, num3);
			}
			using (LinearGradientBrush brush = new LinearGradientBrush(rect, Color.FromArgb(70, 0, 0, 0), Color.FromArgb(10, 0, 0, 0), LinearGradientMode.Vertical))
			{
				graphics.FillRectangle(brush, rect);
			}
			using Pen pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f);
			graphics.DrawRectangle(pen, 0, 0, rect.Width - 1, rect.Height - 1);
		}
		return bgCache;
	}

	protected override void PaintScene(Graphics g)
	{
		float num = SplashTime;
		float num2 = Ease((num - 1500f) / 900f);
		float alpha = Ease(num / 800f);
		float num3 = 340f;
		float num4 = num3 * LogoFinal.Width / LogoFinal.Height;
		float num5 = 0.97f + 0.03f * Ease(num / 1500f);
		RectangleF rectangleF = new RectangleF((980f - num4 * num5) / 2f, (640f - num3 * num5) / 2f, num4 * num5, num3 * num5);
		RectangleF dst = new RectangleF(rectangleF.X + (LogoFinal.X - rectangleF.X) * num2, rectangleF.Y + (LogoFinal.Y - rectangleF.Y) * num2, rectangleF.Width + (LogoFinal.Width - rectangleF.Width) * num2, rectangleF.Height + (LogoFinal.Height - rectangleF.Height) * num2);
		Theme.DrawImage(g, Theme.Logo, dst, alpha);
		float uiAlpha = UiAlpha;
		if (uiAlpha <= 0.01f)
		{
			return;
		}
		Theme.DrawSpaced(g, "REDZ LAUNCHER", Theme.DisplayFont(13f), Theme.A(Theme.Faint, uiAlpha), 20f, 14f, 3f);
		Theme.DrawSpaced(g, config.ServerName.ToUpperInvariant(), FTitle, Theme.A(Theme.White, uiAlpha), 164f, 58f, 3f);
		Theme.DrawSpaced(g, "RED DEAD REDEMPTION 2  ·  REDM", FSmall, Theme.A(Theme.Dim, uiAlpha), 166f, 116f, 2.5f);
		float num6 = (serverOnline ? (0.55f + 0.45f * (float)Math.Abs(Math.Sin((double)Clock.ElapsedMilliseconds / 600.0))) : 1f);
		using (SolidBrush brush = new SolidBrush(Theme.A(serverOnline ? Theme.White : Theme.Faint, uiAlpha * num6)))
		{
			g.FillEllipse(brush, 167, 152, 9, 9);
		}
		if (serverOnline)
		{
			using Pen pen = new Pen(Theme.A(Theme.White, (int)(90f * (1f - num6)), uiAlpha), 1f);
			g.DrawEllipse(pen, 164, 149, 15, 15);
		}
		using SolidBrush brush2 = new SolidBrush(Theme.A(serverOnline ? Theme.White : Theme.Dim, uiAlpha));
		g.DrawString(serverLine, FStatus, brush2, 184f, 147f);
	}

	private void UI(Action act)
	{
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		try
		{
			if (InvokeRequired)
			{
				BeginInvoke((Action)(() =>
				{
					act();
					Invalidate();
				}));
			}
			else
			{
				act();
				Invalidate();
			}
		}
		catch (ObjectDisposedException)
		{
		}
		catch (InvalidOperationException)
		{
		}
	}

	private void Log(string msg)
	{
		string text = DateTime.Now.ToString("HH:mm:ss") + "  " + msg;
		log.Add(text);
		UI(() =>
		{
		});
		try
		{
			File.AppendAllText(Path.Combine(baseDir, "launcher.log"), DateTime.Now.ToString("yyyy-MM-dd ") + text + "\r\n", Encoding.UTF8);
		}
		catch
		{
		}
	}

	private void SetBusy(bool b)
	{
		busy = b;
		UI(() =>
		{
			btnPlay.Enabled = !b;
			btnToggle.Enabled = !b && zapret != null;
			btnStrategy.Enabled = !b;
			btnCacheConn.Enabled = !b;
			btnCacheFull.Enabled = !b;
			btnTest.Enabled = zapret != null;
		});
	}

	private void RunBg(Action a)
	{
		Thread thread = new Thread(() =>
		{
			try
			{
				a();
			}
			catch (Exception ex)
			{
				Log("Ошибка: " + ex.Message);
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private static void OpenUrl(string url)
	{
		try
		{
			Process.Start("explorer.exe", "\"" + url + "\"");
		}
		catch
		{
		}
	}

	private void CreateShortcut()
	{
		try
		{
			Shortcut.Create();
			Log("Ярлык «" + config.ServerName + "» создан на рабочем столе и в меню «Пуск».");
		}
		catch (Exception ex)
		{
			Ask("Ярлык", "Не удалось создать ярлык: " + ex.Message, new string[0]);
		}
	}

	private void OpenRedMFolder()
	{
		if (Directory.Exists(RedMCache.DataDir))
		{
			Process.Start("explorer.exe", "\"" + RedMCache.DataDir + "\"");
		}
		else
		{
			Ask("RedM", "Папка RedM не найдена — похоже, RedM ещё не установлен.", new string[0]);
		}
	}

	private void CopyLog()
	{
		string text = log.AllText();
		if (text.Length != 0)
		{
			Clipboard.SetText(text);
			Log("Журнал скопирован — отправьте его администрации в Discord.");
		}
	}

	private void ToggleSound()
	{
		Sfx.Enabled = !Sfx.Enabled;
		SaveSettings();
		if (Sfx.Enabled)
		{
			Sfx.Click();
		}
	}

	private int Ask(string title, string text, params string[] buttons)
	{
		return ThemedDialog.Ask(this, title, text, buttons);
	}

	private void Init()
	{
		Log("Лаунчер запущен. Сервер: " + (config.HasAddress ? config.Address : "адрес НЕ ЗАДАН в launcher.ini"));
		string sourceRoot = Path.Combine(baseDir, "zapret");
		try
		{
			zapret = new ZapretManager(sourceRoot, Log);
			if (!zapret.IsValid)
			{
				throw new Exception("не найден zapret\\bin\\winws2.exe или winws.exe (антивирус мог удалить файл)");
			}
			strategies = zapret.LoadStrategies();
			Log("Загружено стратегий zapret: " + strategies.Count);
		}
		catch (Exception ex)
		{
			zapret = null;
			Log("zapret недоступен: " + ex.Message);
		}
		string saved = settings.Get("settings", "strategy", "");
		selected = strategies.FirstOrDefault((Strategy s) => s.Name == saved);
		if (zapret == null)
		{
			btnToggle.Enabled = false;
			btnTest.Enabled = false;
		}
		else if (saved.Length == 0)
		{
			Log("Если не получается зайти на сервер — нажмите «Подобрать стратегию» (2–5 минут).");
		}
		List<string> list = ZapretManager.FindConflicts();
		if (list.Count > 0)
		{
			Log("Найдены другие обходчики: " + string.Join(", ", list) + ". Лаунчер остановит их при включении обхода.");
		}
		Activated += (object param0, EventArgs param1) =>
		{
			RefreshForeignWinws();
		};
		RefreshForeignWinws();
		if (foreignWinws)
		{
			Log("Обнаружен обход (winws), запущенный вне лаунчера. Нажмите «Выключить», чтобы остановить его.");
		}
		RefreshServerStatus();
		LoadThumbAsync();
		if (zapret != null && config.AutoUpdateZapret && IsAdmin)
		{
			RunBg(CheckZapretUpdate);
		}
		if (hasNvidia && dlssEnabled)
		{
			RunBg(() =>
			{
				Dlss.Download(Log);
				Dlss.Install(Log);
				UI(() =>
				{
				});
			});
		}
		statusTimer = new System.Windows.Forms.Timer
		{
			Interval = 30000
		};
		statusTimer.Tick += (object param0, EventArgs param1) =>
		{
			RefreshServerStatus();
			RefreshForeignWinws();
		};
		statusTimer.Start();
		Shortcut.Name = config.ServerName;
		RunBg(Shortcut.FixMoved);
		if (!restarted && settings.Get("settings", "shortcut_asked", "0") != "1" && !Shortcut.DesktopExists)
		{
			System.Windows.Forms.Timer ask = new System.Windows.Forms.Timer
			{
				Interval = Math.Max(500, (int)(2800 - SplashTime) + 300)
			};
			ask.Tick += (object param0, EventArgs param1) =>
			{
				ask.Stop();
				ask.Dispose();
				settings.Set("settings", "shortcut_asked", "1");
				SaveSettings();
				if (Ask("Ярлык на рабочем столе", "Создать ярлык «" + config.ServerName + "» на рабочем столе и в меню «Пуск»? Тогда лаунчер можно будет запускать оттуда, не открывая эту папку.", "СОЗДАТЬ", "НЕ НАДО") == 0)
				{
					CreateShortcut();
				}
			};
			ask.Start();
		}
		if (startAction.Length <= 0 || !IsAdmin)
		{
			return;
		}
		BeginInvoke((Action)(() =>
		{
			if (startAction == "bypass")
			{
				ToggleZapret();
			}
			else if (startAction == "test")
			{
				RunTest();
			}
			else if (startAction == "play")
			{
				Play();
			}
			else if (startAction == "stop")
			{
				ToggleZapret();
			}
			else if (startAction == "remove")
			{
				RemoveZapret();
			}
		}));
	}

	private bool NeedsElevation(string then)
	{
		if (IsAdmin)
		{
			return false;
		}
		if (Ask("Нужны права администратора", "Обход блокировок (zapret) работает только с правами администратора.\n\nЛаунчер перезапустится и продолжит с того же места.", "ПЕРЕЗАПУСТИТЬ", "ОТМЕНА") != 0)
		{
			return true;
		}
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Application.ExecutablePath, "--elevated --then=" + then);
			processStartInfo.UseShellExecute = true;
			processStartInfo.Verb = "runas";
			processStartInfo.WorkingDirectory = baseDir;
			Process.Start(processStartInfo);
			reallyExit = true;
			Close();
		}
		catch (Win32Exception)
		{
			Log("Запуск с правами администратора отменён.");
		}
		return true;
	}

	private void SaveSettings()
	{
		settings.Set("settings", "strategy", (selected == null) ? "" : selected.Name);
		settings.Set("settings", "auto", autoBypass ? "1" : "0");
		settings.Set("settings", "sound", Sfx.Enabled ? "1" : "0");
		settings.Set("settings", "dlss", dlssEnabled ? "1" : "0");
		try
		{
			settings.Save();
		}
		catch
		{
		}
		Invalidate();
	}

	private void ShowStrategyMenu()
	{
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
		contextMenuStrip.Renderer = new MonoMenuRenderer();
		contextMenuStrip.Font = Theme.Body(13f * UiScale);
		contextMenuStrip.ShowCheckMargin = true;
		contextMenuStrip.ShowImageMargin = false;
		ContextMenuStrip contextMenuStrip2 = contextMenuStrip;
		ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("Без обхода");
		toolStripMenuItem.Checked = selected == null;
		ToolStripMenuItem toolStripMenuItem2 = toolStripMenuItem;
		toolStripMenuItem2.Click += (object param0, EventArgs param1) =>
		{
			Sfx.Click();
			selected = null;
			SaveSettings();
		};
		contextMenuStrip2.Items.Add(toolStripMenuItem2);
		contextMenuStrip2.Items.Add(new ToolStripSeparator());
		foreach (Strategy strategy in strategies)
		{
			Strategy st = strategy;
			ToolStripMenuItem toolStripMenuItem3 = new ToolStripMenuItem(strategy.ToString());
			toolStripMenuItem3.Checked = strategy == selected;
			ToolStripMenuItem toolStripMenuItem4 = toolStripMenuItem3;
			toolStripMenuItem4.Click += (object param0, EventArgs param1) =>
			{
				Sfx.Click();
				selected = st;
				SaveSettings();
			};
			contextMenuStrip2.Items.Add(toolStripMenuItem4);
		}
		foreach (ToolStripItem item in contextMenuStrip2.Items)
		{
			item.ForeColor = Theme.White;
		}
		RectangleF bounds = btnStrategy.Bounds;
		contextMenuStrip2.MinimumSize = new Size((int)(bounds.Width * UiScale), 0);
		contextMenuStrip2.Show(ScreenPoint(bounds.X, bounds.Bottom + 2f));
	}

	private Image CurrentThumb()
	{
		if (config.Guides.Count == 0)
		{
			return null;
		}
		string text = VideoId(config.Guides[guideIndex].Value);
		if (text == null || !thumbs.TryGetValue(text, out var value))
		{
			return null;
		}
		return value;
	}

	private static string VideoId(string url)
	{
		Match match = Regex.Match(url, "(?:youtu\\.be/|v=|/shorts/|/embed/)([A-Za-z0-9_-]{11})");
		if (!match.Success)
		{
			return null;
		}
		return match.Groups[1].Value;
	}

	private void LoadThumbAsync()
	{
		if (config.Guides.Count == 0)
		{
			return;
		}
		string id = VideoId(config.Guides[guideIndex].Value);
		if (id == null || thumbs.ContainsKey(id))
		{
			return;
		}
		RunBg(() =>
		{
			Image image = Theme.LoadImage("thumb_" + id + ".jpg");
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RedZLauncher", "thumbs");
			string path = Path.Combine(text, id + ".jpg");
			if (image == null && File.Exists(path))
			{
				image = Image.FromStream(new MemoryStream(File.ReadAllBytes(path)));
			}
			if (image == null)
			{
				try
				{
					using WebClient webClient = new WebClient();
					byte[] array;
					try
					{
						array = webClient.DownloadData("https://i.ytimg.com/vi/" + id + "/maxresdefault.jpg");
					}
					catch
					{
						array = webClient.DownloadData("https://i.ytimg.com/vi/" + id + "/hqdefault.jpg");
					}
					Directory.CreateDirectory(text);
					File.WriteAllBytes(path, array);
					image = Image.FromStream(new MemoryStream(array));
				}
				catch
				{
					return;
				}
			}
			Bitmap gray = Theme.Grayscale(image, 720, 405);
			UI(() =>
			{
				thumbs[id] = gray;
			});
		});
	}

	private void CheckZapretUpdate()
	{
		updateRetryPending = false;
		string text = ZapretUpdater.LocalVersion(zapret.SourceRoot);
		string text2;
		string newRoot;
		try
		{
			text2 = ZapretUpdater.FetchLatestVersion();
			if (!ZapretUpdater.IsNewer(text2, text))
			{
				Log("zapret " + text + " — последняя версия.");
				return;
			}
			Log("Вышла новая версия zapret: " + text2 + " (сейчас " + text + "). Скачиваю…");
			newRoot = ZapretUpdater.DownloadRelease(text2);
		}
		catch (Exception ex)
		{
			updateRetryPending = zapret == null || !zapret.IsRunning;
			Log("Не удалось проверить обновление zapret: " + ex.Message + (updateRetryPending ? ". Повторю после включения обхода." : ""));
			return;
		}
		while (busy)
		{
			Thread.Sleep(1000);
		}
		SetBusy(b: true);
		try
		{
			Strategy strategy = (zapret.IsRunning ? zapret.Current : null);
			zapret.Stop();
			ZapretManager.KillForeign();
			ZapretManager.StopDriver();
			ZapretUpdater.Apply(newRoot, zapret.SourceRoot, text2);
			if (!string.Equals(zapret.Root, zapret.SourceRoot, StringComparison.OrdinalIgnoreCase))
			{
				ZapretUpdater.Apply(newRoot, zapret.Root, text2);
			}
			List<Strategy> fresh = zapret.LoadStrategies();
			string keep = ((strategy != null) ? strategy.Name : settings.Get("settings", "strategy", ""));
			Strategy same = fresh.FirstOrDefault((Strategy s) => s.Name == keep);
			UI(() =>
			{
				strategies = fresh;
				selected = same;
			});
			Log("zapret обновлён до " + text2 + ". Стратегий: " + fresh.Count + ".");
			if (keep.Length > 0 && same == null)
			{
				Log("Стратегии «" + keep + "» в новой версии нет — нажмите «Подобрать стратегию».");
			}
			else if (keep.Length > 0)
			{
				Log("Стратегии в новой версии могли измениться — если соединение ухудшилось, подберите стратегию заново.");
			}
			if (strategy != null && same != null)
			{
				StartZapret(same);
			}
		}
		catch (Exception ex2)
		{
			Log("Ошибка установки обновления zapret: " + ex2.Message);
		}
		finally
		{
			SetBusy(b: false);
		}
	}

	private void RefreshServerStatus()
	{
		if (!config.HasAddress)
		{
			serverLine = "АДРЕС СЕРВЕРА НЕ ЗАДАН";
			return;
		}
		RunBg(() =>
		{
			string text2;
			bool online;
			try
			{
				JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer
				{
					MaxJsonLength = int.MaxValue
				};
				object[] array = javaScriptSerializer.Deserialize<object[]>(Fetch("http://" + config.Address + "/players.json"));
				string text = "?";
				try
				{
					Dictionary<string, object> dictionary = javaScriptSerializer.Deserialize<Dictionary<string, object>>(Fetch("http://" + config.Address + "/dynamic.json"));
					if (dictionary.ContainsKey("sv_maxclients"))
					{
						text = Convert.ToString(dictionary["sv_maxclients"]);
					}
				}
				catch
				{
				}
				text2 = "ОНЛАЙН  ·  " + array.Length + " / " + text + " ИГРОКОВ";
				online = true;
			}
			catch
			{
				text2 = "СЕРВЕР НЕДОСТУПЕН — ПОПРОБУЙТЕ ОБХОД";
				online = false;
			}
			UI(() =>
			{
				serverLine = text2;
				serverOnline = online;
			});
		});
	}

	private static string Fetch(string url)
	{
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
		httpWebRequest.Timeout = 5000;
		httpWebRequest.ReadWriteTimeout = 5000;
		httpWebRequest.KeepAlive = false;
		using WebResponse webResponse = httpWebRequest.GetResponse();
		using StreamReader streamReader = new StreamReader(webResponse.GetResponseStream(), Encoding.UTF8);
		return streamReader.ReadToEnd();
	}

	private void RefreshForeignWinws()
	{
		bool flag = zapret != null && zapret.ForeignRunning;
		if (flag != foreignWinws)
		{
			foreignWinws = flag;
			Invalidate();
		}
	}

	private void ToggleZapret()
	{
		if (zapret == null)
		{
			return;
		}
		RefreshForeignWinws();
		if (foreignWinws)
		{
			if (!NeedsElevation("stop"))
			{
				ZapretManager.KillForeign();
				RefreshForeignWinws();
				Log(foreignWinws ? "Не удалось остановить winws — попробуйте «Удалить с ПК»." : "Обход, запущенный вне лаунчера, остановлен.");
			}
			return;
		}
		if (zapret.IsRunning)
		{
			zapret.Stop();
			Log("Обход выключен.");
			Invalidate();
			return;
		}
		Strategy s = selected;
		if (s == null)
		{
			Ask("Обход", "Выберите стратегию в списке или нажмите «Подобрать стратегию».", new string[0]);
		}
		else
		{
			if (NeedsElevation("bypass"))
			{
				return;
			}
			SetBusy(b: true);
			RunBg(() =>
			{
				try
				{
					StartZapret(s);
				}
				finally
				{
					SetBusy(b: false);
				}
			});
		}
	}

	private void RemoveZapret()
	{
		if (zapret == null || busy || Ask("Удалить zapret с ПК", "Будут остановлены все процессы winws, удалены служба zapret и драйвер WinDivert.\n\nИнтернет вернётся в обычный режим. Чтобы снова пользоваться обходом, просто нажмите «Включить» — лаунчер установит всё заново.", "УДАЛИТЬ", "ОТМЕНА") != 0 || NeedsElevation("remove"))
		{
			return;
		}
		SetBusy(b: true);
		RunBg(() =>
		{
			try
			{
				List<string> done = zapret.RemoveFromSystem();
				if (done.Count == 0)
				{
					Log("zapret на этом ПК не найден — удалять нечего.");
				}
				foreach (string item in done)
				{
					Log("Удаление zapret: " + item);
				}
				UI(() =>
				{
					RefreshForeignWinws();
					Ask("Удалить zapret с ПК", (done.Count == 0) ? "Обход уже был выключен, драйвер не установлен." : ("Готово. Обход полностью выключен:\n\n• " + string.Join("\n• ", done)), new string[0]);
				});
			}
			finally
			{
				SetBusy(b: false);
			}
		});
	}

	private bool StartZapret(Strategy s)
	{
		Log("Включаю обход: " + s.Name + "…");
		try
		{
			zapret.Start(s);
			Log("Обход работает (" + s.Name + ").");
			if (updateRetryPending)
			{
				updateRetryPending = false;
				RunBg(CheckZapretUpdate);
			}
			UI(LoadThumbAsync);
			if (hasNvidia && dlssEnabled && Dlss.CachedVersion == null)
			{
				RunBg(() =>
				{
					Dlss.Download(Log);
				});
			}
			RefreshServerStatus();
			return true;
		}
		catch (Exception ex)
		{
			Log("Не удалось включить обход: " + ex.Message);
			return false;
		}
	}

	private void OnTestClick()
	{
		if (testing)
		{
			cancelTest = true;
			Log("Останавливаю тест…");
		}
		else
		{
			RunTest();
		}
	}

	private void RunTest()
	{
		if (zapret == null || busy)
		{
			return;
		}
		List<TestTarget> targets = config.BuildTargets();
		if (targets.Count == 0)
		{
			Ask("Тест", "В launcher.ini нет ни адреса сервера, ни целей для проверки.", new string[0]);
		}
		else
		{
			if (NeedsElevation("test") || (RedMCache.IsRedMRunning() && Ask("Тест", "RedM запущен. Во время теста соединение будет несколько раз прерываться. Продолжить?", "ПРОДОЛЖИТЬ", "ОТМЕНА") != 0))
			{
				return;
			}
			cancelTest = false;
			SetBusy(b: true);
			List<Strategy> list = new List<Strategy> { null };
			list.AddRange(strategies);
			int finalists = Math.Min(3, list.Count);
			int totalSteps = list.Count + finalists * (config.Rounds - 1);
			int done = 0;
			Action step = () =>
			{
				done++;
				progressValue = (float)done / (float)totalSteps;
			};
			testing = true;
			progressValue = 0f;
			progress.Visible = true;
			Invalidate();
			RunBg(() =>
			{
				List<StrategyResult> list2 = new List<StrategyResult>();
				try
				{
					Log("=== Подбор стратегии: " + list.Count + " вариантов, " + targets.Count + " проверок в каждом ===");
					Log("Лучший вариант: сервер + Discord + YouTube, затем сервер + Discord, затем только сервер.");
					zapret.Stop();
					ZapretManager.KillForeign();
					foreach (Strategy item in list)
					{
						if (cancelTest)
						{
							break;
						}
						StrategyResult strategyResult = new StrategyResult
						{
							Strategy = item
						};
						RunRound(strategyResult, targets);
						step();
						list2.Add(strategyResult);
						Log(strategyResult.Name.PadRight(30) + "ур. " + strategyResult.Tier + " · " + strategyResult.Summary);
						if (item == null)
						{
							LogFailed(strategyResult);
						}
					}
					List<StrategyResult> list3 = list2.Where((StrategyResult r) => r.Error == null).OrderBy((StrategyResult r) => r, Comparer<StrategyResult>.Create(StrategyResult.Compare)).Take(finalists)
						.ToList();
					StrategyResult strategyResult2 = list2.FirstOrDefault((StrategyResult r) => r.Strategy == null);
					if (strategyResult2 != null && strategyResult2.GameOk && !list3.Contains(strategyResult2))
					{
						list3.Add(strategyResult2);
					}
					if (!cancelTest && config.Rounds > 1 && list3.Count > 0)
					{
						Log("--- Перепроверка лидеров (" + (config.Rounds - 1) + " доп. прогона) ---");
						for (int num = 2; num <= config.Rounds; num++)
						{
							if (cancelTest)
							{
								break;
							}
							foreach (StrategyResult item2 in list3)
							{
								if (cancelTest)
								{
									break;
								}
								RunRound(item2, targets);
								step();
							}
						}
					}
					if (cancelTest)
					{
						Log("Тест остановлен — результат по тому, что успели проверить.");
					}
					ReportResults(list2, list3);
				}
				finally
				{
					zapret.Stop();
					testing = false;
					UI(() =>
					{
						progress.Visible = false;
					});
					SetBusy(b: false);
				}
			});
		}
	}

	private void RunRound(StrategyResult r, List<TestTarget> targets)
	{
		try
		{
			if (r.Strategy != null)
			{
				zapret.Start(r.Strategy);
			}
			r.Checks.AddRange(Tester.RunAll(targets, config.TimeoutMs));
			r.RoundsRun++;
		}
		catch (Exception ex)
		{
			r.Error = ex.Message;
		}
		finally
		{
			zapret.Stop();
		}
		UI(() =>
		{
		});
	}

	private void LogFailed(StrategyResult r)
	{
		foreach (IGrouping<string, CheckResult> item in from c in r.Checks
			where !c.Ok || c.Skipped
			group c by c.Target.Name)
		{
			CheckResult checkResult = item.First();
			Log("    " + (checkResult.Skipped ? "пропуск " : "НЕ ОК   ") + checkResult.Target.Name + " — " + checkResult.Detail + ((item.Count() > 1) ? (" (×" + item.Count() + ")") : ""));
		}
	}

	private void ReportResults(List<StrategyResult> results, List<StrategyResult> finalists)
	{
		Comparer<StrategyResult> comparer = Comparer<StrategyResult>.Create(StrategyResult.Compare);
		List<StrategyResult> list = results.Where((StrategyResult r) => r.Error == null && r.Checks.Count > 0).ToList();
		if (list.Count == 0)
		{
			Log("Нет результатов.");
			return;
		}
		List<StrategyResult> list2 = finalists.Where(list.Contains).OrderBy((StrategyResult r) => r, comparer).Concat(list.Except(finalists).OrderBy((StrategyResult r) => r, comparer))
			.ToList();
		StrategyResult best = list2[0];
		StrategyResult strategyResult = list.FirstOrDefault((StrategyResult r) => r.Strategy == null);
		if (strategyResult != null && strategyResult.Tier > 0 && strategyResult.Tier >= best.Tier)
		{
			best = strategyResult;
		}
		Log("--- Лучшие варианты ---");
		foreach (StrategyResult item in list2.Take(5))
		{
			Log("  " + item.Name.PadRight(28) + "ур. " + item.Tier + " · " + item.Summary);
		}
		Log("Рекомендуется: " + best.Name + " — " + best.TierText);
		if (best.Strategy != null)
		{
			LogFailed(best);
		}
		if (!best.GameOk)
		{
			Log("Внимание: даже с лучшей стратегией соединение с сервером нестабильно. Пришлите этот журнал администрации.");
		}
		UI(() =>
		{
			selected = best.Strategy;
			SaveSettings();
			if (best.Strategy == null)
			{
				Ask("Результат теста", "Без обхода: " + best.TierText + "\n\nНи одна стратегия zapret не даёт лучшего результата — обход не нужен.\nЕсли всё равно не получается зайти, попробуйте очистить кеш подключения.", new string[0]);
			}
			else if (best.Total(TestGroup.Server) > 0 && best.Passed(TestGroup.Server) == 0)
			{
				Ask("Результат теста", "Ни одна стратегия не дала соединения с сервером.\n\nПроверьте интернет, отключите VPN, прокси и фильтр трафика в антивирусе, затем повторите тест. Если не поможет — скопируйте журнал и отправьте администрации.", new string[0]);
			}
			else if (Ask("Результат теста", "Лучшая стратегия: " + best.Name + "\n" + best.TierText + "\n\nВключить её сейчас?", "ВКЛЮЧИТЬ", "ПОЗЖЕ") == 0)
			{
				ToggleZapret();
			}
		});
	}

	private string DlssStatusText()
	{
		if (!hasNvidia)
		{
			return "";
		}
		if (!dlssEnabled)
		{
			return "встроенный в игру";
		}
		if (Clock.ElapsedMilliseconds - dlssStatusAt > 2000)
		{
			dlssStatusAt = Clock.ElapsedMilliseconds;
			Version version = Dlss.InstalledVersion ?? Dlss.CachedVersion;
			dlssStatus = ((version == null) ? "загрузка…" : ("версия " + version.Major + "." + version.Minor + "." + version.Build));
		}
		return dlssStatus;
	}

	private void ToggleDlss()
	{
		if (RedMCache.IsRedMRunning())
		{
			Ask("DLSS", "Сначала закройте RedM — пока игра запущена, файл DLSS заменить нельзя.", new string[0]);
			return;
		}
		dlssEnabled = !dlssEnabled;
		SaveSettings();
		if (dlssEnabled)
		{
			RunBg(() =>
			{
				Dlss.Download(Log);
				if (Dlss.Install(Log))
				{
					Log("Включите DLSS в игре: Настройки → Графика. В NVIDIA App можно выбрать модель «Последняя».");
				}
				UI(() =>
				{
				});
			});
		}
		else
		{
			Dlss.Remove(Log);
		}
	}

	private void Play()
	{
		string target = config.ConnectTarget;
		if (target.Length == 0)
		{
			Sfx.Click();
			Ask("Играть", "Адрес сервера не задан в launcher.ini.", new string[0]);
			return;
		}
		if (Registry.ClassesRoot.OpenSubKey("redm") == null)
		{
			Sfx.Click();
			if (Ask("RedM не найден", "Похоже, RedM не установлен. Открыть страницу загрузки?", "ОТКРЫТЬ", "ОТМЕНА") == 0)
			{
				OpenUrl("https://redm.net/");
			}
			return;
		}
		Strategy s = selected;
		bool needZapret = autoBypass && s != null && zapret != null && (!zapret.IsRunning || zapret.Current != s);
		if (needZapret && NeedsElevation("play"))
		{
			return;
		}
		Sfx.Play();
		SetBusy(b: true);
		RunBg(() =>
		{
			try
			{
				if (needZapret)
				{
					StartZapret(s);
				}
				if (hasNvidia && dlssEnabled)
				{
					Dlss.Download(Log);
					Dlss.Install(Log);
				}
				Log("Подключение к " + target + "…");
				Process.Start("explorer.exe", "\"redm://connect/" + target + "\"");
			}
			finally
			{
				SetBusy(b: false);
			}
		});
	}

	private void ClearCache(bool full)
	{
		if (RedMCache.IsRedMRunning())
		{
			Ask("Кеш", "Сначала закройте RedM.", new string[0]);
			return;
		}
		string[] dirs = (full ? RedMCache.FullDirs : RedMCache.ConnectionDirs);
		SetBusy(b: true);
		Log("Подсчёт размера кеша…");
		RunBg(() =>
		{
			try
			{
				long size = RedMCache.Size(dirs);
				bool ok = false;
				Invoke((Action)(() =>
				{
					string text = (full ? ("Будет удалено " + RedMCache.FormatSize(size) + ": кеш RedM и все скачанные ресурсы серверов.\nПри следующем входе ресурсы скачаются заново — это может занять время.") : ("Будет удалён кеш подключения (" + RedMCache.FormatSize(size) + ").\nСкачанные ресурсы сервера сохранятся."));
					ok = Ask(full ? "Полная очистка" : "Кеш подключения", text, "УДАЛИТЬ", "ОТМЕНА") == 0;
				}));
				if (!ok)
				{
					Log("Очистка отменена.");
				}
				else
				{
					int num = RedMCache.Delete(dirs);
					Log((full ? "Полная очистка" : "Очистка кеша подключения") + " завершена: освобождено ~" + RedMCache.FormatSize(size) + ((num > 0) ? (", не удалось удалить файлов: " + num + " (заняты другим процессом)") : "."));
				}
			}
			finally
			{
				SetBusy(b: false);
			}
		});
	}

	private void RestoreFromTray()
	{
		Show();
		WindowState = FormWindowState.Normal;
		Activate();
		tray.Visible = false;
	}

	private void OnClosing(object sender, FormClosingEventArgs e)
	{
		if (!reallyExit && zapret != null && zapret.IsRunning && e.CloseReason == CloseReason.UserClosing)
		{
			switch (Ask("Обход работает", "Если закрыть лаунчер, обход выключится и игра может потерять соединение.\n\nСвернуть в трей — обход продолжит работать.", "В ТРЕЙ", "ВЫЙТИ", "ОТМЕНА"))
			{
			case 2:
				e.Cancel = true;
				return;
			case 0:
				e.Cancel = true;
				Hide();
				tray.Visible = true;
				tray.ShowBalloonTip(3000, config.ServerName, "Лаунчер свёрнут, обход работает.", ToolTipIcon.Info);
				return;
			}
		}
		cancelTest = true;
		if (zapret != null)
		{
			zapret.Stop();
		}
		tray.Visible = false;
	}
}

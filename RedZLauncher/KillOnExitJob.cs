using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RedZLauncher;

internal static class KillOnExitJob
{
	private struct BasicLimitInfo
	{
		public long PerProcessUserTimeLimit;

		public long PerJobUserTimeLimit;

		public uint LimitFlags;

		public UIntPtr MinimumWorkingSetSize;

		public UIntPtr MaximumWorkingSetSize;

		public uint ActiveProcessLimit;

		public UIntPtr Affinity;

		public uint PriorityClass;

		public uint SchedulingClass;
	}

	private struct IoCounters
	{
		public ulong R;

		public ulong W;

		public ulong O;

		public ulong RB;

		public ulong WB;

		public ulong OB;
	}

	private struct ExtendedLimitInfo
	{
		public BasicLimitInfo Basic;

		public IoCounters Io;

		public UIntPtr ProcessMemoryLimit;

		public UIntPtr JobMemoryLimit;

		public UIntPtr PeakProcessMemoryUsed;

		public UIntPtr PeakJobMemoryUsed;
	}

	private static IntPtr job;

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr CreateJobObject(IntPtr attrs, string name);

	[DllImport("kernel32.dll")]
	private static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref ExtendedLimitInfo info, int size);

	[DllImport("kernel32.dll")]
	private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

	public static void Add(Process p)
	{
		try
		{
			if (job == IntPtr.Zero)
			{
				job = CreateJobObject(IntPtr.Zero, null);
				ExtendedLimitInfo info = new ExtendedLimitInfo
				{
					Basic = 
					{
						LimitFlags = 8192u
					}
				};
				SetInformationJobObject(job, 9, ref info, Marshal.SizeOf(typeof(ExtendedLimitInfo)));
			}
			AssignProcessToJobObject(job, p.Handle);
		}
		catch
		{
		}
	}
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;

public static class ModWindowControl
{
	private struct RECT
	{
		public int left;

		public int top;

		public int right;

		public int bottom;
	}

	private struct POINT
	{
		public int x;

		public int y;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct MONITORINFOEX
	{
		public int cbSize;

		public RECT rcMonitor;

		public RECT rcWork;

		public uint dwFlags;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string szDevice;
	}

	private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, ref RECT rect, IntPtr data);

	private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

	public const int MIN_WIDTH = 640;

	public const int MIN_HEIGHT = 360;

	public const int MIN_VISIBLE_WIDTH = 200;

	public const int MIN_VISIBLE_HEIGHT = 100;

	private static int mainThreadId = -1;

	private static IntPtr hwnd = IntPtr.Zero;

	private static bool hwndResolved;

	private static string holder;

	private static ModWindowRect? restoreRect;

	private static int lastMoveFrame = -1;

	private static string lastMover;

	private const string UNITY_WINDOW_CLASS = "UnityWndClass";

	private const uint GW_OWNER = 4u;

	private const uint SWP_NOSIZE = 1u;

	private const uint SWP_NOZORDER = 4u;

	private const uint SWP_NOACTIVATE = 16u;

	private const uint SWP_NOOWNERZORDER = 512u;

	private const uint MONITORINFOF_PRIMARY = 1u;

	private static bool OnMainThread
	{
		get
		{
			if (mainThreadId >= 0)
			{
				return Thread.CurrentThread.ManagedThreadId == mainThreadId;
			}
			return false;
		}
	}

	public static bool IsSupported => !Application.isEditor;

	public static bool IsHeld => holder != null;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		mainThreadId = Thread.CurrentThread.ManagedThreadId;
	}

	public static List<ModMonitor> GetMonitors()
	{
		List<ModMonitor> list = new List<ModMonitor>();
		if (!IsSupported || !OnMainThread)
		{
			return list;
		}
		try
		{
			EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr monitor, IntPtr hdc, ref RECT rect, IntPtr data)
			{
				MONITORINFOEX info = default(MONITORINFOEX);
				info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
				if (GetMonitorInfoW(monitor, ref info))
				{
					list.Add(new ModMonitor
					{
						Name = info.szDevice,
						X = info.rcMonitor.left,
						Y = info.rcMonitor.top,
						Width = info.rcMonitor.right - info.rcMonitor.left,
						Height = info.rcMonitor.bottom - info.rcMonitor.top,
						WorkX = info.rcWork.left,
						WorkY = info.rcWork.top,
						WorkWidth = info.rcWork.right - info.rcWork.left,
						WorkHeight = info.rcWork.bottom - info.rcWork.top,
						IsPrimary = ((info.dwFlags & 1) != 0)
					});
				}
				return true;
			}, IntPtr.Zero);
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[ModWindowControl] Could not enumerate monitors: " + ex.Message);
		}
		list.Sort((ModMonitor a, ModMonitor b) => b.IsPrimary.CompareTo(a.IsPrimary));
		return list;
	}

	public static bool TryGetClientRect(out ModWindowRect rect)
	{
		rect = default(ModWindowRect);
		if (!IsSupported || !OnMainThread)
		{
			return false;
		}
		IntPtr intPtr = Window();
		if (intPtr == IntPtr.Zero)
		{
			return false;
		}
		try
		{
			if (!GetClientRect(intPtr, out var rect2))
			{
				return false;
			}
			POINT pOINT = default(POINT);
			pOINT.x = 0;
			pOINT.y = 0;
			POINT point = pOINT;
			if (!ClientToScreen(intPtr, ref point))
			{
				return false;
			}
			rect = new ModWindowRect(point.x, point.y, rect2.right - rect2.left, rect2.bottom - rect2.top);
			return true;
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[ModWindowControl] Could not read the window rect: " + ex.Message);
			return false;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static bool SetClientRect(int x, int y, int width, int height, bool resize)
	{
		string modId = ModLoader.CallingModId();
		if (modId == null)
		{
			UnityEngine.Debug.LogError("[ModWindowControl] A window move was requested by code that belongs to no mod; refused.");
			return false;
		}
		LoadedMod loadedMod = ModLoader.Mods.Find((LoadedMod m) => m.Manifest.ID == modId);
		string text = ((loadedMod != null) ? ModLoader.GetModLabel(loadedMod.Manifest) : modId);
		if (loadedMod == null || !loadedMod.IsEnabled)
		{
			UnityEngine.Debug.LogError("[" + text + "] Window move refused: the mod is not running.");
			return false;
		}
		if (loadedMod.Manifest.Capabilities == null || !loadedMod.Manifest.Capabilities.Contains("window"))
		{
			UnityEngine.Debug.LogError("[" + text + "] Window move refused: the manifest does not declare <Capability>window</Capability>.");
			return false;
		}
		if (!OnMainThread)
		{
			UnityEngine.Debug.LogError("[" + text + "] Window move refused: call it on the main thread.");
			return false;
		}
		if (!IsSupported)
		{
			UnityEngine.Debug.LogWarning("[" + text + "] Window move refused: not supported on this platform (check ModHelper.IsWindowControlSupported).");
			return false;
		}
		if (Screen.fullScreenMode != FullScreenMode.Windowed)
		{
			UnityEngine.Debug.LogWarning($"[{text}] Window move refused: the game is in {Screen.fullScreenMode}, only a windowed game can be moved.");
			return false;
		}
		if (!TryGetClientRect(out var rect))
		{
			UnityEngine.Debug.LogWarning("[" + text + "] Window move refused: the game window was not found.");
			return false;
		}
		if (!resize)
		{
			width = rect.Width;
			height = rect.Height;
		}
		ModWindowRect modWindowRect = new ModWindowRect(x, y, width, height);
		if (modWindowRect.X == rect.X && modWindowRect.Y == rect.Y && modWindowRect.Width == rect.Width && modWindowRect.Height == rect.Height)
		{
			return true;
		}
		if (lastMoveFrame == Time.frameCount && lastMover == modId)
		{
			UnityEngine.Debug.LogWarning("[" + text + "] Window move refused: one move per frame.");
			return false;
		}
		List<ModMonitor> monitors = GetMonitors();
		string text2 = Reject(modWindowRect, monitors);
		if (text2 != null)
		{
			UnityEngine.Debug.LogWarning($"[{text}] Window move to {modWindowRect} refused: {text2}.");
			return false;
		}
		if (!Apply(modWindowRect, resize))
		{
			UnityEngine.Debug.LogWarning($"[{text}] Window move to {modWindowRect} failed: the system refused it.");
			return false;
		}
		if (!restoreRect.HasValue)
		{
			restoreRect = rect;
		}
		holder = modId;
		lastMoveFrame = Time.frameCount;
		lastMover = modId;
		UnityEngine.Debug.Log(string.Format("[{0}] Window {1} to {2}.", text, resize ? "placed" : "moved", modWindowRect));
		return true;
	}

	private static string Reject(ModWindowRect target, List<ModMonitor> monitors)
	{
		if (target.Width < 640 || target.Height < 360)
		{
			return $"smaller than {640}x{360}";
		}
		if (monitors.Count == 0)
		{
			return "no monitor information";
		}
		int num = int.MaxValue;
		int num2 = int.MaxValue;
		int num3 = int.MinValue;
		int num4 = int.MinValue;
		bool flag = false;
		foreach (ModMonitor monitor in monitors)
		{
			num = Math.Min(num, monitor.X);
			num2 = Math.Min(num2, monitor.Y);
			num3 = Math.Max(num3, monitor.X + monitor.Width);
			num4 = Math.Max(num4, monitor.Y + monitor.Height);
			int num5 = Math.Min(target.Right, monitor.WorkX + monitor.WorkWidth) - Math.Max(target.X, monitor.WorkX);
			int num6 = Math.Min(target.Bottom, monitor.WorkY + monitor.WorkHeight) - Math.Max(target.Y, monitor.WorkY);
			if (num5 >= 200 && num6 >= 100)
			{
				flag = true;
			}
		}
		if (target.Width > num3 - num || target.Height > num4 - num2)
		{
			return "larger than the desktop";
		}
		if (!flag)
		{
			return $"less than {200}x{100} of it would be on a screen";
		}
		return null;
	}

	internal static bool Release(string modId)
	{
		if (holder == null || holder != modId)
		{
			return false;
		}
		return RestoreAndClear();
	}

	internal static void ReleaseAll()
	{
		if (holder != null)
		{
			RestoreAndClear();
		}
	}

	private static bool RestoreAndClear()
	{
		ModWindowRect? modWindowRect = restoreRect;
		holder = null;
		restoreRect = null;
		if (!modWindowRect.HasValue || !IsSupported || !OnMainThread)
		{
			return false;
		}
		if (Screen.fullScreenMode != FullScreenMode.Windowed)
		{
			return false;
		}
		ModWindowRect modWindowRect2 = modWindowRect.Value;
		List<ModMonitor> monitors = GetMonitors();
		if (Reject(modWindowRect2, monitors) != null)
		{
			ModMonitor modMonitor = ((monitors.Count > 0) ? monitors[0] : default(ModMonitor));
			if (monitors.Count == 0)
			{
				return false;
			}
			int num = Math.Max(640, Math.Min(modWindowRect2.Width, modMonitor.WorkWidth));
			int num2 = Math.Max(360, Math.Min(modWindowRect2.Height, modMonitor.WorkHeight));
			modWindowRect2 = new ModWindowRect(modMonitor.WorkX + (modMonitor.WorkWidth - num) / 2, modMonitor.WorkY + (modMonitor.WorkHeight - num2) / 2, num, num2);
		}
		bool num3 = Apply(modWindowRect2, resize: true);
		UnityEngine.Debug.Log(num3 ? $"[ModWindowControl] Window restored to {modWindowRect2}." : $"[ModWindowControl] Could not restore the window to {modWindowRect2}.");
		return num3;
	}

	private static bool Apply(ModWindowRect client, bool resize)
	{
		IntPtr intPtr = Window();
		if (intPtr == IntPtr.Zero)
		{
			return false;
		}
		try
		{
			if (!GetWindowRect(intPtr, out var rect))
			{
				return false;
			}
			if (!GetClientRect(intPtr, out var rect2))
			{
				return false;
			}
			POINT pOINT = default(POINT);
			pOINT.x = 0;
			pOINT.y = 0;
			POINT point = pOINT;
			if (!ClientToScreen(intPtr, ref point))
			{
				return false;
			}
			int num = point.x - rect.left;
			int num2 = point.y - rect.top;
			int num3 = rect.right - (point.x + (rect2.right - rect2.left));
			int num4 = rect.bottom - (point.y + (rect2.bottom - rect2.top));
			uint num5 = 532u;
			if (!resize)
			{
				num5 |= 1u;
			}
			return SetWindowPos(intPtr, IntPtr.Zero, client.X - num, client.Y - num2, client.Width + num + num3, client.Height + num2 + num4, num5);
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[ModWindowControl] SetWindowPos failed: " + ex.Message);
			return false;
		}
	}

	private static IntPtr Window()
	{
		if (hwndResolved && hwnd != IntPtr.Zero && IsWindow(hwnd))
		{
			return hwnd;
		}
		hwndResolved = true;
		hwnd = IntPtr.Zero;
		try
		{
			uint ownPid = (uint)Process.GetCurrentProcess().Id;
			IntPtr fallback = IntPtr.Zero;
			StringBuilder className = new StringBuilder(64);
			EnumWindows(delegate(IntPtr candidate, IntPtr lParam)
			{
				GetWindowThreadProcessId(candidate, out var processId);
				if (processId != ownPid || !IsWindowVisible(candidate) || GetWindow(candidate, 4u) != IntPtr.Zero)
				{
					return true;
				}
				className.Clear();
				GetClassNameW(candidate, className, className.Capacity);
				if (className.ToString() == "UnityWndClass")
				{
					hwnd = candidate;
					return false;
				}
				if (fallback == IntPtr.Zero)
				{
					fallback = candidate;
				}
				return true;
			}, IntPtr.Zero);
			if (hwnd == IntPtr.Zero)
			{
				hwnd = fallback;
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[ModWindowControl] Could not find the game window: " + ex.Message);
		}
		return hwnd;
	}

	[DllImport("user32.dll")]
	private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc proc, IntPtr data);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool GetMonitorInfoW(IntPtr monitor, ref MONITORINFOEX info);

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr hWnd);

	[DllImport("user32.dll")]
	private static extern bool IsWindow(IntPtr hWnd);

	[DllImport("user32.dll")]
	private static extern IntPtr GetWindow(IntPtr hWnd, uint command);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassNameW(IntPtr hWnd, StringBuilder className, int maxCount);

	[DllImport("user32.dll")]
	private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

	[DllImport("user32.dll")]
	private static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
}

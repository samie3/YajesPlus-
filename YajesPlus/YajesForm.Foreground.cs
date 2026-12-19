using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace YajesPlus;

/// <summary>Brings the main window back to the front after work finished in the user's browser (Google sign-in).</summary>
public partial class YajesForm
{
	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr processId);

	[DllImport("kernel32.dll")]
	private static extern uint GetCurrentThreadId();

	[DllImport("user32.dll")]
	private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("user32.dll")]
	private static extern bool BringWindowToTop(IntPtr hWnd);

	[DllImport("user32.dll")]
	private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

	[DllImport("user32.dll")]
	private static extern bool FlashWindowEx(ref FlashInfo info);

	[StructLayout(LayoutKind.Sequential)]
	private struct FlashInfo
	{
		public uint Size;
		public IntPtr Window;
		public uint Flags;
		public uint Count;
		public uint Timeout;
	}

	private void BringAppToFront()
	{
		try
		{
			if (IsDisposed || !IsHandleCreated)
			{
				return;
			}
			if (!Visible)
			{
				Show();
			}
			if (WindowState == FormWindowState.Minimized)
			{
				WindowState = FormWindowState.Normal;
			}
			IntPtr foreground = GetForegroundWindow();
			if (foreground == Handle)
			{
				return;
			}
			uint foregroundThread = GetWindowThreadProcessId(foreground, IntPtr.Zero);
			uint ownThread = GetCurrentThreadId();
			bool attached = foregroundThread != 0 && foregroundThread != ownThread && AttachThreadInput(ownThread, foregroundThread, true);
			try
			{
				// A short Alt press lets Windows hand over the foreground from the browser.
				keybd_event(0x12, 0, 0, UIntPtr.Zero);
				keybd_event(0x12, 0, 0x0002, UIntPtr.Zero);
				BringWindowToTop(Handle);
				SetForegroundWindow(Handle);
				TopMost = true;
				TopMost = false;
				Activate();
			}
			finally
			{
				if (attached)
				{
					AttachThreadInput(ownThread, foregroundThread, false);
				}
			}
			if (GetForegroundWindow() != Handle)
			{
				// Windows refused the switch: flash the taskbar button until the user clicks it.
				FlashInfo info = new FlashInfo { Size = (uint)Marshal.SizeOf(typeof(FlashInfo)), Window = Handle, Flags = 0x0000000F, Count = 0, Timeout = 0 };
				FlashWindowEx(ref info);
			}
		}
		catch (Exception ex)
		{
			Utils.LogError("BringAppToFront", ex);
		}
	}
}

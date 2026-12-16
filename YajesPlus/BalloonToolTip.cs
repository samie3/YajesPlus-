using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal class BalloonToolTip : IDisposable
{
	public struct TOOLINFO
	{
		public int cbSize;

		public int uFlags;

		public IntPtr hwnd;

		public IntPtr id;

		private RECT m_rect;

		public IntPtr nullvalue;

		[MarshalAs(UnmanagedType.LPTStr)]
		public string text;

		public uint param;

		public Rectangle rect
		{
			get
			{
				return new Rectangle(m_rect.left, m_rect.top, m_rect.right - m_rect.left, m_rect.bottom - m_rect.top);
			}
			set
			{
				m_rect.left = value.Left;
				m_rect.top = value.Top;
				m_rect.right = value.Right;
				m_rect.bottom = value.Bottom;
			}
		}
	}

	private struct RECT
	{
		public int left;

		public int top;

		public int right;

		public int bottom;
	}

	private const int WS_POPUP = int.MinValue;

	private const int TTS_BALLOON = 64;

	private const int TTS_NOPREFIX = 2;

	private const int TTS_ALWAYSTIP = 1;

	private const int CW_USEDEFAULT = int.MinValue;

	private const int WM_USER = 1024;

	private IntPtr HWND_TOPMOST = new IntPtr(-1);

	private const int SWP_NOSIZE = 1;

	private const int SWP_NOMOVE = 2;

	private const int SWP_NOACTIVATE = 16;

	private const int WS_EX_TOPMOST = 8;

	private const int TTF_TRANSPARENT = 256;

	private const int TTF_TRACK = 32;

	private const int TTF_ABSOLUTE = 128;

	private readonly Control m_ownerControl;

	private IntPtr m_wndToolTip = IntPtr.Zero;

	private int m_pxMaxWidth = 200;

	private TOOLINFO m_toolinfo;

	private bool m_bVisible;

	public string strTitle;

	public ToolTipIcon icon;

	public bool bVisible
	{
		get
		{
			if (IntPtr.Zero == m_wndToolTip)
			{
				return false;
			}
			return m_bVisible;
		}
	}

	public string strText
	{
		get
		{
			return m_toolinfo.text;
		}
		set
		{
			m_toolinfo.text = value;
			if (bVisible)
			{
				UpdateTipText(m_wndToolTip, m_toolinfo);
			}
		}
	}

	[DllImport("user32.dll")]
	private static extern IntPtr CreateWindowEx(int exstyle, string classname, string windowtitle, int style, int x, int y, int width, int height, IntPtr parent, int menu, int nullvalue, int nullptr);

	[DllImport("user32.dll")]
	private static extern int DestroyWindow(IntPtr hwnd);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, int uFlags);

	[DllImport("user32.dll")]
	private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, IntPtr lParam);

	internal static int SetTitle(IntPtr _wndTooltip, ToolTipIcon _icon, string _title)
	{
		IntPtr intPtr = IntPtr.Zero;
		try
		{
			intPtr = Marshal.StringToHGlobalUni(_title);
			return SendMessage(_wndTooltip, 1057, (int)_icon, intPtr);
		}
		finally
		{
			if (IntPtr.Zero != intPtr)
			{
				Marshal.FreeHGlobal(intPtr);
				intPtr = IntPtr.Zero;
			}
		}
	}

	internal static int SendToolInfoMessage(IntPtr _wndTooltip, int _msg, int _wParam, TOOLINFO _ti)
	{
		IntPtr intPtr = IntPtr.Zero;
		try
		{
			intPtr = Marshal.AllocHGlobal(_ti.cbSize);
			Marshal.StructureToPtr(_ti, intPtr, fDeleteOld: false);
			return SendMessage(_wndTooltip, _msg, _wParam, intPtr);
		}
		finally
		{
			if (IntPtr.Zero != intPtr)
			{
				Marshal.FreeHGlobal(intPtr);
				intPtr = IntPtr.Zero;
			}
		}
	}

	internal static bool AddTool(IntPtr _wndTooltip, TOOLINFO _ti)
	{
		int value = SendToolInfoMessage(_wndTooltip, 1074, 0, _ti);
		return Convert.ToBoolean(value);
	}

	internal static void DelTool(IntPtr _wndTooltip, TOOLINFO _ti)
	{
		SendToolInfoMessage(_wndTooltip, 1075, 0, _ti);
	}

	internal static void UpdateTipText(IntPtr _wndTooltip, TOOLINFO _ti)
	{
		SendToolInfoMessage(_wndTooltip, 1081, 0, _ti);
	}

	internal static void TrackActivate(IntPtr _wndTooltip, bool bActivate, TOOLINFO _ti)
	{
		SendToolInfoMessage(_wndTooltip, 1041, Convert.ToInt32(bActivate), _ti);
	}

	internal static IntPtr makeLParam(Point pt)
	{
		int num = pt.X & 0xFFFF;
		num |= (pt.Y & 0xFFFF) << 16;
		return new IntPtr(num);
	}

	internal static void TrackPosition(IntPtr _wndTooltip, Point pt)
	{
		SendMessage(_wndTooltip, 1042, 0, makeLParam(pt));
	}

	internal static int SetMaxTipWidth(IntPtr _wndTooltip, int pxWidth)
	{
		return SendMessage(_wndTooltip, 1048, 0, new IntPtr(pxWidth));
	}

	internal void AlterToolInfo(Action<TOOLINFO> act)
	{
		IntPtr intPtr = IntPtr.Zero;
		try
		{
			intPtr = Marshal.AllocHGlobal(m_toolinfo.cbSize);
			Marshal.StructureToPtr(m_toolinfo, intPtr, fDeleteOld: false);
			SendMessage(m_wndToolTip, 1077, 0, intPtr);
			m_toolinfo = (TOOLINFO)Marshal.PtrToStructure(intPtr, typeof(TOOLINFO));
			act(m_toolinfo);
			Marshal.StructureToPtr(m_toolinfo, intPtr, fDeleteOld: false);
			SendMessage(m_wndToolTip, 1078, 0, intPtr);
		}
		finally
		{
			Marshal.FreeHGlobal(intPtr);
		}
	}

	public BalloonToolTip(Control owner)
	{
		m_ownerControl = owner;
		m_toolinfo.cbSize = Marshal.SizeOf(typeof(TOOLINFO));
		m_toolinfo.uFlags = 288;
		m_toolinfo.hwnd = m_ownerControl.Handle;
		m_toolinfo.rect = m_ownerControl.Bounds;
	}

	private void VerifyControlIsAlive()
	{
		if (IntPtr.Zero == m_wndToolTip)
		{
			throw new ApplicationException("The control is not created, or is already destroyed.");
		}
	}

	public void Create()
	{
		if (IntPtr.Zero != m_wndToolTip)
		{
			Destroy();
		}
		m_wndToolTip = CreateWindowEx(8, "tooltips_class32", string.Empty, -2147483581, int.MinValue, int.MinValue, int.MinValue, int.MinValue, m_ownerControl.Handle, 0, 0, 0);
		if (IntPtr.Zero == m_wndToolTip)
		{
			throw new Win32Exception();
		}
		if (!SetWindowPos(m_wndToolTip, HWND_TOPMOST, 0, 0, 0, 0, 19))
		{
			throw new Win32Exception();
		}
		SetMaxTipWidth(m_wndToolTip, m_pxMaxWidth);
	}

	public void Show(Point pt)
	{
		VerifyControlIsAlive();
		if (m_bVisible)
		{
			Hide();
		}
		if (!AddTool(m_wndToolTip, m_toolinfo))
		{
			throw new ApplicationException("Unable to register the tooltip");
		}
		SetTitle(m_wndToolTip, icon, strTitle);
		TrackPosition(m_wndToolTip, m_ownerControl.PointToScreen(pt));
		TrackActivate(m_wndToolTip, bActivate: true, m_toolinfo);
		m_bVisible = true;
	}

	public void Hide()
	{
		VerifyControlIsAlive();
		if (m_bVisible)
		{
			TrackActivate(m_wndToolTip, bActivate: false, m_toolinfo);
			DelTool(m_wndToolTip, m_toolinfo);
			m_bVisible = false;
		}
	}

	public void Destroy()
	{
		if (!(IntPtr.Zero == m_wndToolTip))
		{
			if (m_bVisible)
			{
				Hide();
			}
			DestroyWindow(m_wndToolTip);
			m_wndToolTip = IntPtr.Zero;
		}
	}

	void IDisposable.Dispose()
	{
		Destroy();
	}
}

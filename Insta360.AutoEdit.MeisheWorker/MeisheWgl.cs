using System;
using System.Runtime.InteropServices;

internal sealed class MeisheWgl : IDisposable
{
    private const uint CS_OWNDC = 0x0020;
    private const uint WS_POPUP = 0x80000000;

    private const uint PFD_DRAW_TO_WINDOW = 0x00000004;
    private const uint PFD_SUPPORT_OPENGL = 0x00000020;
    private const uint PFD_DOUBLEBUFFER = 0x00000001;

    private const int WGL_CONTEXT_MAJOR_VERSION_ARB = 0x2091;
    private const int WGL_CONTEXT_MINOR_VERSION_ARB = 0x2092;
    private const int WGL_CONTEXT_FLAGS_ARB = 0x2094;
    private const int WGL_CONTEXT_PROFILE_MASK_ARB = 0x9126;
    private const int WGL_CONTEXT_CORE_PROFILE_BIT_ARB = 0x00000001;

    private const byte PFD_TYPE_RGBA = 0;
    private const byte PFD_MAIN_PLANE = 0;

    private readonly string _className =
        "AutoEditMeisheControl_" + Guid.NewGuid().ToString("N");

    private nint _instance;
    private nint _window;
    private nint _dc;
    private nint _context;

    private WndProcDelegate? _wndProc;

    public nint Context => _context;
    public nint DeviceContext => _dc;

    public MeisheWgl()
    {
        try { Create(); } catch { Dispose(); throw; }
    }

    private void Create()
    {
        _instance = GetModuleHandleW(null);

        if (_instance == 0)
            ThrowLastWin32("GetModuleHandleW");

        _wndProc = DefWindowProcW;

        var wc = new WNDCLASSW
        {
            style = CS_OWNDC,
            lpfnWndProc =
                Marshal.GetFunctionPointerForDelegate(_wndProc),
            hInstance = _instance,
            lpszClassName = _className
        };

        ushort atom = RegisterClassW(ref wc);

        if (atom == 0)
            ThrowLastWin32("RegisterClassW");

        _window = CreateWindowExW(
            0,
            _className,
            "Meishe offscreen render",
            WS_POPUP,
            0,
            0,
            32,
            32,
            0,
            0,
            _instance,
            0);

        if (_window == 0)
            ThrowLastWin32("CreateWindowExW");

        _dc = GetDC(_window);

        if (_dc == 0)
            ThrowLastWin32("GetDC");

        var pfd = new PIXELFORMATDESCRIPTOR
        {
            nSize =
                (ushort)Marshal.SizeOf<PIXELFORMATDESCRIPTOR>(),

            nVersion = 1,

            dwFlags =
                PFD_DRAW_TO_WINDOW |
                PFD_SUPPORT_OPENGL |
                PFD_DOUBLEBUFFER,

            iPixelType = PFD_TYPE_RGBA,

            cColorBits = 32,
            cDepthBits = 24,
            cStencilBits = 8,

            iLayerType = PFD_MAIN_PLANE
        };

        if (Marshal.SizeOf<PIXELFORMATDESCRIPTOR>() != 40)
        {
            throw new InvalidOperationException(
                $"PIXELFORMATDESCRIPTOR size = " +
                $"{Marshal.SizeOf<PIXELFORMATDESCRIPTOR>()}, expected 40");
        }

        int pixelFormat =
            ChoosePixelFormat(
                _dc,
                ref pfd);

        if (pixelFormat == 0)
            ThrowLastWin32("ChoosePixelFormat");

        if (!SetPixelFormat(
                _dc,
                pixelFormat,
                ref pfd))
        {
            ThrowLastWin32("SetPixelFormat");
        }

        //
        // Bootstrap legacy OpenGL context.
        //

        nint legacy =
            wglCreateContext(_dc);

        if (legacy == 0)
            ThrowLastWin32("wglCreateContext");

        if (!wglMakeCurrent(
                _dc,
                legacy))
        {
            wglDeleteContext(legacy);

            ThrowLastWin32(
                "wglMakeCurrent(legacy)");
        }

        //
        // Obtain wglCreateContextAttribsARB.
        //

        nint proc =
            wglGetProcAddress(
                "wglCreateContextAttribsARB");

        if (proc == 0)
        {
            wglMakeCurrent(0, 0);
            wglDeleteContext(legacy);

            throw new InvalidOperationException(
                "WGL core context unavailable: " +
                "wglCreateContextAttribsARB wasn't found.");
        }

        var createContextAttribs =
            Marshal.GetDelegateForFunctionPointer<
                WglCreateContextAttribsArbDelegate>(proc);

        //
        // Exactly the Python attributes:
        //
        // 0x2091, 3,
        // 0x2092, 3,
        // 0x9126, 1,
        // 0x2094, 0,
        // 0
        //
        // => OpenGL 3.3 Core Profile.
        //

        int[] attribs =
        {
            WGL_CONTEXT_MAJOR_VERSION_ARB, 3,
            WGL_CONTEXT_MINOR_VERSION_ARB, 3,

            WGL_CONTEXT_PROFILE_MASK_ARB,
            WGL_CONTEXT_CORE_PROFILE_BIT_ARB,

            WGL_CONTEXT_FLAGS_ARB, 0,

            0
        };

        _context =
            createContextAttribs(
                _dc,
                0,
                attribs);

        if (_context == 0)
        {
            wglMakeCurrent(0, 0);
            wglDeleteContext(legacy);

            throw new InvalidOperationException(
                "WGL 3.3 Core context creation failed.");
        }

        //
        // Replace bootstrap context with 3.3 Core.
        //

        wglMakeCurrent(0, 0);
        wglDeleteContext(legacy);

        if (!wglMakeCurrent(
                _dc,
                _context))
        {
            throw new InvalidOperationException(
                "wglMakeCurrent(OpenGL 3.3) failed.");
        }

        //
        // Verification.
        //

        nint currentContext =
            wglGetCurrentContext();

        nint currentDc =
            wglGetCurrentDC();

        Console.Error.WriteLine();
        Console.Error.WriteLine("WGL INITIALIZED");
        Console.Error.WriteLine(
            $"DC              : 0x{_dc:X}");

        Console.Error.WriteLine(
            $"Context         : 0x{_context:X}");

        Console.Error.WriteLine(
            $"Current DC      : 0x{currentDc:X}");

        Console.Error.WriteLine(
            $"Current Context : 0x{currentContext:X}");

        if (currentContext != _context)
        {
            throw new InvalidOperationException(
                "Created WGL context isn't current.");
        }

        if (currentDc != _dc)
        {
            throw new InvalidOperationException(
                "Unexpected current WGL DC.");
        }
    }

    public void MakeCurrent()
    {
        if (_context == 0 ||
            _dc == 0)
        {
            throw new ObjectDisposedException(
                nameof(MeisheWgl));
        }

        if (!wglMakeCurrent(
                _dc,
                _context))
        {
            ThrowLastWin32(
                "wglMakeCurrent");
        }
    }

    public void Dispose()
    {
        if (_context != 0)
        {
            if (wglGetCurrentContext() == _context)
                wglMakeCurrent(0, 0);

            wglDeleteContext(
                _context);

            _context = 0;
        }

        if (_dc != 0 &&
            _window != 0)
        {
            ReleaseDC(
                _window,
                _dc);

            _dc = 0;
        }

        if (_window != 0)
        {
            DestroyWindow(
                _window);

            _window = 0;
        }

        if (_instance != 0)
        {
            UnregisterClassW(
                _className,
                _instance);

            _instance = 0;
        }

        GC.SuppressFinalize(this);
    }

    private static void ThrowLastWin32(
        string operation)
    {
        int error =
            Marshal.GetLastWin32Error();

        throw new InvalidOperationException(
            $"{operation} failed. Win32 error: {error}");
    }

    // ============================================================
    // STRUCTURES
    // ============================================================

    [StructLayout(
        LayoutKind.Sequential,
        CharSet = CharSet.Unicode)]
    private struct WNDCLASSW
    {
        public uint style;
        public nint lpfnWndProc;

        public int cbClsExtra;
        public int cbWndExtra;

        public nint hInstance;
        public nint hIcon;
        public nint hCursor;
        public nint hbrBackground;

        public string? lpszMenuName;
        public string lpszClassName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PIXELFORMATDESCRIPTOR
    {
        public ushort nSize;
        public ushort nVersion;

        public uint dwFlags;

        public byte iPixelType;
        public byte cColorBits;

        public byte cRedBits;
        public byte cRedShift;

        public byte cGreenBits;
        public byte cGreenShift;

        public byte cBlueBits;
        public byte cBlueShift;

        public byte cAlphaBits;
        public byte cAlphaShift;

        public byte cAccumBits;
        public byte cAccumRedBits;
        public byte cAccumGreenBits;
        public byte cAccumBlueBits;
        public byte cAccumAlphaBits;

        public byte cDepthBits;
        public byte cStencilBits;
        public byte cAuxBuffers;

        public byte iLayerType;
        public byte bReserved;

        public uint dwLayerMask;
        public uint dwVisibleMask;
        public uint dwDamageMask;
    }

    // ============================================================
    // DELEGATES
    // ============================================================

    [UnmanagedFunctionPointer(
        CallingConvention.Winapi)]
    private delegate nint WndProcDelegate(
        nint hwnd,
        uint message,
        nuint wParam,
        nint lParam);

    [UnmanagedFunctionPointer(
        CallingConvention.Winapi)]
    private delegate nint
        WglCreateContextAttribsArbDelegate(
            nint hdc,
            nint shareContext,
            [In] int[] attributes);

    // ============================================================
    // USER32
    // ============================================================

    [DllImport(
        "user32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern ushort RegisterClassW(
        ref WNDCLASSW wndClass);

    [DllImport(
        "user32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern bool UnregisterClassW(
        string className,
        nint instance);

    [DllImport(
        "user32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern nint CreateWindowExW(
        uint exStyle,
        string className,
        string windowName,
        uint style,
        int x,
        int y,
        int width,
        int height,
        nint parent,
        nint menu,
        nint instance,
        nint param);

    [DllImport(
        "user32.dll",
        SetLastError = true)]
    private static extern nint GetDC(
        nint hwnd);

    [DllImport(
        "user32.dll",
        SetLastError = true)]
    private static extern int ReleaseDC(
        nint hwnd,
        nint dc);

    [DllImport(
        "user32.dll",
        SetLastError = true)]
    private static extern bool DestroyWindow(
        nint hwnd);

    [DllImport(
        "user32.dll")]
    private static extern nint DefWindowProcW(
        nint hwnd,
        uint message,
        nuint wParam,
        nint lParam);

    // ============================================================
    // KERNEL32
    // ============================================================

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern nint GetModuleHandleW(
        string? moduleName);

    // ============================================================
    // GDI32
    // ============================================================

    [DllImport(
        "gdi32.dll",
        SetLastError = true)]
    private static extern int ChoosePixelFormat(
        nint hdc,
        ref PIXELFORMATDESCRIPTOR pfd);

    [DllImport(
        "gdi32.dll",
        SetLastError = true)]
    private static extern bool SetPixelFormat(
        nint hdc,
        int format,
        ref PIXELFORMATDESCRIPTOR pfd);

    // ============================================================
    // OPENGL32
    // ============================================================

    [DllImport(
        "opengl32.dll",
        SetLastError = true)]
    private static extern nint wglCreateContext(
        nint hdc);

    [DllImport(
        "opengl32.dll",
        SetLastError = true)]
    private static extern bool wglDeleteContext(
        nint context);

    [DllImport(
        "opengl32.dll",
        SetLastError = true)]
    private static extern bool wglMakeCurrent(
        nint hdc,
        nint context);

    [DllImport(
        "opengl32.dll",
        CharSet = CharSet.Ansi,
        SetLastError = true)]
    private static extern nint wglGetProcAddress(
        string procName);

    [DllImport("opengl32.dll")]
    private static extern nint wglGetCurrentContext();

    [DllImport("opengl32.dll")]
    private static extern nint wglGetCurrentDC();
}

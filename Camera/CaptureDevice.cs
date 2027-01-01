using System.Drawing;
using System.Runtime.InteropServices;

namespace TemplateScanner.Camera
{
    /// <summary>
    /// Обёртка над avicap32.dll для захвата кадров с USB-камеры.
    /// </summary>
    public sealed class CaptureDevice : IDisposable
    {
        private IntPtr _handle = IntPtr.Zero;
        private readonly Control _parent;

        public bool IsOpen => _handle != IntPtr.Zero;

        public CaptureDevice(Control parent)
        {
            _parent = parent;
        }

        public bool Open()
        {
            if (IsOpen) return true;
            _handle = CapCreateCaptureWindow(
                "TSCapture",
                WS_CHILD | WS_VISIBLE,
                0, 0,
                _parent.Width,
                _parent.Height,
                _parent.Handle, 0);

            if (_handle == IntPtr.Zero) return false;
            if (!SendMsg(CameraMsg.DriverConnect, 0, 0))
            {
                Close();
                return false;
            }
            SendMsg(CameraMsg.SetScale,       1,  0);
            SendMsg(CameraMsg.SetPreviewRate, 30, 0);
            SendMsg(CameraMsg.SetPreview,     1,  0);
            Resize();
            return true;
        }

        public void Resize()
        {
            if (!IsOpen) return;
            MoveWindow(_handle, 0, 0, _parent.Width, _parent.Height, true);
        }

        /// <summary>Захватить текущий кадр и вернуть Bitmap (через буфер обмена).</summary>
        public Bitmap? Capture()
        {
            if (!IsOpen) return null;
            SendMsg(CameraMsg.GrabFrame, 0, 0);
            SendMsg(CameraMsg.EditCopy,  0, 0);
            if (!Clipboard.ContainsImage()) return null;
            using var img = Clipboard.GetImage();
            return img is null ? null : new Bitmap(img);
        }

        public void Close()
        {
            if (_handle == IntPtr.Zero) return;
            SendMsg(CameraMsg.SetPreview,      0, 0);
            SendMsg(CameraMsg.DriverDisconnect, 0, 0);
            DestroyWindow(_handle);
            _handle = IntPtr.Zero;
        }

        public void Dispose() => Close();

        private bool SendMsg(CameraMsg msg, int w, int l) =>
            SendMessage(_handle, (int)msg, w, l);

        // ── P/Invoke ─────────────────────────────────────────────────
        private const int WS_CHILD   = 0x40000000;
        private const int WS_VISIBLE = 0x10000000;

        private enum CameraMsg
        {
            DriverConnect    = 0x0400 + 10,
            DriverDisconnect = 0x0400 + 11,
            EditCopy         = 0x0400 + 30,
            SetPreview       = 0x0400 + 50,
            SetPreviewRate   = 0x0400 + 52,
            SetScale         = 0x0400 + 53,
            GrabFrame        = 0x0400 + 60,
        }

        [DllImport("avicap32.dll", EntryPoint = "capCreateCaptureWindowA", CharSet = CharSet.Ansi)]
        private static extern IntPtr CapCreateCaptureWindow(
            string name, int style, int x, int y,
            int w, int h, IntPtr parent, int id);

        [DllImport("user32.dll")]
        private static extern bool SendMessage(IntPtr hwnd, int msg, int w, int l);

        [DllImport("user32.dll")]
        private static extern bool MoveWindow(IntPtr hwnd, int x, int y, int w, int h, bool repaint);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hwnd);
    }
}

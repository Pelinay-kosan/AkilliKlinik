using System.Runtime.InteropServices;

namespace AkilliKlinik.UI.Helpers;

/// <summary>
/// Bir kontrolün ekrana çizilmesini geçici olarak durdurur (WM_SETREDRAW). İçerik baştan kurulurken ara hâller
/// (boş iskelet, yarım liste) görünmez; kilit kalkınca kontrol tek seferde çizilir. Böylece ekran geçişlerindeki
/// "git-gel" titremesi ortadan kalkar. using (CizimKilidi.Kilitle(panel)) { ... } şeklinde kullanılır.
/// </summary>
public sealed class CizimKilidi : IDisposable
{
    private const int WM_SETREDRAW = 0x000B;
    private readonly Control? _kontrol;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

    // RDW_INVALIDATE | RDW_ERASE | RDW_FRAME | RDW_ALLCHILDREN | RDW_UPDATENOW
    private const uint RDW_TAMAMI = 0x0001 | 0x0004 | 0x0400 | 0x0080 | 0x0100;

    private CizimKilidi(Control? kontrol)
    {
        _kontrol = kontrol;
        if (_kontrol != null) SendMessage(_kontrol.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
    }

    /// <summary>Kontrolün tutamacı yoksa (henüz gösterilmediyse) kilit gerekmez; boş kilit döner.</summary>
    public static CizimKilidi Kilitle(Control kontrol) =>
        new(kontrol.IsHandleCreated && !kontrol.IsDisposed && kontrol.Visible ? kontrol : null);

    public void Dispose()
    {
        if (_kontrol == null || _kontrol.IsDisposed) return;
        SendMessage(_kontrol.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
        // Kilit sırasında eklenen alt kontroller dahil hepsini hemen ve eksiksiz yeniden çiz
        // (yalnızca Invalidate+Update, kilit altında oluşturulan alt pencereleri yarım bırakabiliyordu).
        RedrawWindow(_kontrol.Handle, IntPtr.Zero, IntPtr.Zero, RDW_TAMAMI);
    }
}

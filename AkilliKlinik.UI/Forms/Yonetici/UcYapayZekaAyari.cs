using AkilliKlinik.BLL.YapayZeka;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;

namespace AkilliKlinik.UI.Forms.Yonetici;

/// <summary>
/// Gemini API anahtarı ve model ayarı. Anahtar yalnızca bu bilgisayarda (%AppData%\AkilliKlinik\yapayzeka.json) saklanır.
/// Anahtar yoksa uygulama yapay zekâsız çalışmaya devam eder (triyaj anahtar kelimeyle yapılır).
/// </summary>
public class UcYapayZekaAyari : UcTemel
{
    private readonly TextEdit _anahtar = new();
    private readonly TextEdit _model = new();
    private readonly CheckEdit _etkin = new() { Text = "Yapay zekâ özelliklerini kullan (triyaj ve muayene özeti)" };
    private readonly LabelControl _durum = new() { AutoSizeMode = LabelAutoSizeMode.Vertical, AllowHtmlString = true };

    public UcYapayZekaAyari()
    {
        Tema.BirincilDugme(Dugme("Kaydet", Ikon.Kaydet, Kaydet));
        Dugme("Bağlantıyı test et", Ikon.YapayZeka, Test);
        Dugme("Modeli otomatik bul", Ikon.Arama, ModelBul);

        _anahtar.Properties.UseSystemPasswordChar = true;
        _anahtar.Properties.NullValuePrompt = "AIza... ile başlayan anahtarı yapıştırın";
        _model.Properties.NullValuePrompt = YapayZekaAyarlari.VarsayilanModel;

        var bilgi = new HyperlinkLabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            AllowHtmlString = true,
            Text = "<size=+2><b>✨ Yapay zekâ (Google Gemini)</b></size><br><br>" +
                   "Şikâyetler anahtar kelime yerine <b>anlamına göre</b> değerlendirilir ve doktor, muayene notlarından tek tıkla <b>özet</b> çıkarabilir.<br><br>" +
                   "1. <href=https://aistudio.google.com/apikey>aistudio.google.com/apikey</href> adresine Google hesabınızla girin.<br>" +
                   "2. <b>Create API key</b> düğmesiyle anahtar oluşturup aşağıya yapıştırın, <b>Kaydet</b>'e basın.<br><br>" +
                   "<color=128,128,128>Anahtar yalnızca bu bilgisayarda saklanır. Anahtar yoksa ya da internet yoksa triyaj anahtar kelime eşleştirmesiyle çalışmaya devam eder. " +
                   "Ücretsiz sürümde gönderilen metinler Google tarafından model geliştirmede kullanılabilir; bu nedenle yalnızca demo verisiyle çalışın.</color>"
        };
        bilgi.HyperlinkClick += (_, e) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Link) { UseShellExecute = true }); } catch { }
        };

        var lc = new LayoutControl();
        lc.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(16);
        Ekle(lc, bilgi, null);
        Ekle(lc, _anahtar, "API anahtarı");
        Ekle(lc, _model, "Model (boş bırakılırsa " + YapayZekaAyarlari.VarsayilanModel + "; emin değilseniz \"Modeli otomatik bul\"a basın)");
        Ekle(lc, _etkin, null);
        Ekle(lc, _durum, null);
        lc.Root.AddItem(new EmptySpaceItem());
        IcerikEkle(lc);
    }

    private static void Ekle(LayoutControl lc, Control c, string? etiket)
    {
        var i = lc.Root.AddItem(etiket ?? "", c);
        i.TextVisible = etiket != null;
        i.TextLocation = Locations.Top;
        if (c is TextEdit and not MemoEdit)
        {
            i.SizeConstraintsType = SizeConstraintsType.Custom;
            i.MinSize = new Size(200, 0);
            i.MaxSize = new Size(620, 0);
        }
    }

    public override void Yenile()
    {
        var a = YapayZekaAyarlari.Yukle();
        _anahtar.Text = a.ApiAnahtari ?? "";
        _model.Text = a.Model == YapayZekaAyarlari.VarsayilanModel ? "" : a.Model;
        _etkin.Checked = a.Etkin;
        DurumGoster(a);
    }

    private YapayZekaAyarlari Formdan() => new()
    {
        ApiAnahtari = string.IsNullOrWhiteSpace(_anahtar.Text) ? null : _anahtar.Text.Trim(),
        Model = string.IsNullOrWhiteSpace(_model.Text) ? YapayZekaAyarlari.VarsayilanModel : _model.Text.Trim(),
        Etkin = _etkin.Checked
    };

    private void DurumGoster(YapayZekaAyarlari a) =>
        _durum.Text = new GeminiIstemcisi(a).Hazir
            ? "<color=46,139,87><b>● Etkin</b></color> — triyaj ve muayene özeti yapay zekâ kullanıyor."
            : "<color=230,140,20><b>● Kapalı</b></color> — anahtar girilmedi ya da kapatıldı; triyaj anahtar kelimeyle çalışıyor.";

    private void Kaydet()
    {
        var a = Formdan();
        try { a.Kaydet(); }
        catch (Exception ex) { Mesaj.Hata("Ayar kaydedilemedi: " + ex.Message); return; }
        DurumGoster(a);
        if (FindForm() is Form f) Animasyon.Bildirim(f, "Yapay zekâ ayarı kaydedildi", "Değişiklik hemen geçerli.", Ikon.YapayZeka);
    }

    private void Test()
    {
        var g = new GeminiIstemcisi(Formdan());
        if (!g.Hazir) { Mesaj.Uyari("Önce API anahtarını girin ve özelliği etkinleştirin."); return; }
        try
        {
            var yanit = g.Uret("Sadece 'Bağlantı başarılı' yaz.");
            // Eski model emekliye ayrıldıysa istemci yenisini kendisi seçmiş olabilir
            if (g.KullanilanModel != Formdan().Model)
            {
                _model.Text = g.KullanilanModel;
                Kaydet();
                yanit += $"\n\nNot: eski model artık yoktu, \"{g.KullanilanModel}\" modeline geçildi ve kaydedildi.";
            }
            Mesaj.Bilgi("Gemini yanıt verdi:\n\n" + yanit, "Bağlantı başarılı");
        }
        catch (YapayZekaHatasi ex)
        {
            Mesaj.Uyari(ex.Message, "Bağlantı kurulamadı");
        }
    }

    /// <summary>Anahtarın erişebildiği modelleri Google'dan sorar, en güncel Flash modelini seçip kaydeder.</summary>
    private void ModelBul()
    {
        var g = new GeminiIstemcisi(Formdan());
        if (string.IsNullOrWhiteSpace(_anahtar.Text)) { Mesaj.Uyari("Önce API anahtarını girin."); return; }
        try
        {
            var modeller = g.Modeller();
            var secilen = GeminiIstemcisi.EnUygunModel(modeller);
            if (secilen == null) { Mesaj.Uyari("Bu anahtarla kullanılabilir bir Gemini modeli bulunamadı."); return; }
            _model.Text = secilen;
            Kaydet();
            Mesaj.Bilgi($"Seçilen model: {secilen}\n\nHesabınızda açık {modeller.Count} model var:\n" +
                        string.Join("\n", modeller.Take(15)) + (modeller.Count > 15 ? "\n..." : ""), "Model bulundu");
        }
        catch (YapayZekaHatasi ex)
        {
            Mesaj.Uyari(ex.Message, "Model listesi alınamadı");
        }
    }
}

using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AkilliKlinik.UI.Forms.Yonetici;

public class UcKullanicilar : UcTemel
{
    private readonly YonetimManager _yonetim = new();
    private readonly GridControl _grid;
    private readonly GridView _gv;
    private readonly ComboBoxEdit _cmbRol = new() { Width = 160 };

    public UcKullanicilar()
    {
        _grid = GridYardimci.Olustur(out _gv);
        _gv.RowCellStyle += (_, e) =>
        {
            if (_gv.GetRow(e.RowHandle) is KullaniciListeDto { AktifMi: false })
                e.Appearance.ForeColor = Color.Gray;
        };

        _cmbRol.Properties.Items.AddRange(new[] { "Tüm roller", "Hasta", "Doktor", "Yönetici", "Asistan" });
        _cmbRol.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbRol.SelectedIndex = 0;
        _cmbRol.SelectedIndexChanged += (_, _) => Yenile();
        _cmbRol.Margin = new System.Windows.Forms.Padding(0, 6, 12, 0);
        DugmeCubugu.Controls.Add(_cmbRol);

        Dugme("Yeni doktor", Ikon.Ekle, () => HesapAc(doktor: true));
        Dugme("Yeni asistan", Ikon.Kullanicilar, () =>
        {
            using var frm = new FrmHesapEkle(Rol.Stajyer);
            if (frm.ShowDialog(this) == DialogResult.OK) Yenile();
        });
        Dugme("Yeni yönetici", Ikon.Kullanici, () => HesapAc(doktor: false));
        Dugme("Aktif / pasif yap", Ikon.Onay, AktiflikDegistir);
        Dugme("Excel / PDF", Ikon.Excel, () => GridYardimci.DisaAktar(_grid, "Kullanicilar"));
        IcerikEkle(_grid);
    }

    public override void Yenile()
    {
        Rol? rol = _cmbRol.SelectedIndex switch { 1 => Rol.Hasta, 2 => Rol.Doktor, 3 => Rol.Yonetici, 4 => Rol.Stajyer, _ => null };
        var sonuc = _yonetim.Kullanicilar(rol);
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }
        _grid.DataSource = sonuc.Veri;
        GridYardimci.Kolonlar(_gv,
            (nameof(KullaniciListeDto.Ad), "Ad"), (nameof(KullaniciListeDto.Soyad), "Soyad"),
            (nameof(KullaniciListeDto.RolAdi), "Rol"), (nameof(KullaniciListeDto.TcKimlikNo), "T.C. Kimlik"),
            (nameof(KullaniciListeDto.Eposta), "E-posta"), (nameof(KullaniciListeDto.Telefon), "Telefon"),
            (nameof(KullaniciListeDto.AktifMi), "Aktif"), (nameof(KullaniciListeDto.SonGirisTarihi), "Son giriş"));
        GridYardimci.TarihBicimi(_gv, nameof(KullaniciListeDto.SonGirisTarihi));
    }

    private void HesapAc(bool doktor)
    {
        using var frm = new FrmHesapEkle(doktor);
        if (frm.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    private void AktiflikDegistir()
    {
        if (_gv.GetFocusedRow() is not KullaniciListeDto k) return;
        var yeni = !k.AktifMi;
        if (!Mesaj.Onay($"{k.Ad} {k.Soyad} hesabı {(yeni ? "aktif" : "pasif")} yapılsın mı?")) return;
        if (Mesaj.Sonuc(_yonetim.AktiflikDegistir(k.KullaniciId, yeni))) Yenile();
    }
}

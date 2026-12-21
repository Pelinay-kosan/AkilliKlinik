using AkilliKlinik.BLL.Concrete;
using AkilliKlinik.Entities.Dtos;
using AkilliKlinik.Entities.Enums;
using AkilliKlinik.UI.Forms.Hasta;
using AkilliKlinik.UI.Forms.Ortak;
using AkilliKlinik.UI.Helpers;
using DevExpress.XtraEditors;
using DevExpress.XtraScheduler;

namespace AkilliKlinik.UI.Forms.Doktor;

/// <summary>
/// Doktorun randevuları DevExpress SchedulerControl üzerinde (gün / çalışma haftası / ay).
/// Randevu rengi durumunu gösterir; çift tıklama muayene ekranını açar.
/// </summary>
public class UcTakvim : UcTemel
{
    private readonly RandevuManager _randevu = new();
    private readonly SchedulerControl _takvim = new() { Dock = DockStyle.Fill };
    private readonly SchedulerDataStorage _depo = new();
    private readonly DateNavigator _gezgin = new() { Dock = DockStyle.Left, Width = 250 };
    private readonly Dictionary<Appointment, RandevuDetayDto> _eslesme = new();
    private DateTime _yukluBas, _yukluBit;

    public UcTakvim()
    {
        _takvim.DataStorage = _depo;
        _takvim.ActiveViewType = SchedulerViewType.Day;
        _takvim.Start = DateTime.Today;
        _takvim.DayView.TimeScale = TimeSpan.FromMinutes(15);
        _takvim.WorkWeekView.TimeScale = TimeSpan.FromMinutes(30);
        _takvim.DayView.WorkTime = new TimeOfDayInterval(TimeSpan.FromHours(8), TimeSpan.FromHours(18));
        _takvim.WorkWeekView.WorkTime = new TimeOfDayInterval(TimeSpan.FromHours(8), TimeSpan.FromHours(18));
        _takvim.DayView.ShowWorkTimeOnly = true;
        _takvim.WorkWeekView.ShowWorkTimeOnly = true;

        // Takvim yalnızca görüntüleme amaçlı: randevu hasta tarafından alınır, buradan sürüklenip değiştirilemez
        _takvim.OptionsCustomization.AllowAppointmentCreate = UsedAppointmentType.None;
        _takvim.OptionsCustomization.AllowAppointmentDelete = UsedAppointmentType.None;
        _takvim.OptionsCustomization.AllowAppointmentDrag = UsedAppointmentType.None;
        _takvim.OptionsCustomization.AllowAppointmentResize = UsedAppointmentType.None;
        _takvim.OptionsCustomization.AllowAppointmentCopy = UsedAppointmentType.None;
        _takvim.OptionsCustomization.AllowInplaceEditor = UsedAppointmentType.None;

        _takvim.EditAppointmentFormShowing += (_, e) =>
        {
            e.Handled = true;   // DevExpress'in kendi düzenleme formu yerine muayene ekranı
            if (_eslesme.TryGetValue(e.Appointment, out var r)) MuayeneAc(r);
        };
        _takvim.AppointmentViewInfoCustomizing += (_, e) =>
        {
            if (!_eslesme.TryGetValue(e.ViewInfo.Appointment, out var r)) return;
            e.ViewInfo.Appearance.BackColor = AcikRenk(UcRandevularim.DurumRengi(r.DurumId));
        };
        _takvim.VisibleIntervalChanged += (_, _) => GorunenAraligiYukle(false);

        _gezgin.SchedulerControl = _takvim;

        Dugme("Muayeneye başla", Ikon.Saglik, () => { if (Secili() is { } r) MuayeneAc(r); });
        Dugme("Gelmedi olarak işaretle", Ikon.Iptal, GelmediIsaretle);
        Dugme("Bugün", Ikon.Randevu, () => { _takvim.Start = DateTime.Today; });
        Dugme("Gün", Ikon.Takvim, () => _takvim.ActiveViewType = SchedulerViewType.Day);
        Dugme("Hafta", Ikon.Takvim, () => _takvim.ActiveViewType = SchedulerViewType.WorkWeek);
        Dugme("Ay", Ikon.Takvim, () => _takvim.ActiveViewType = SchedulerViewType.Month);
        Dugme("Yenile", Ikon.Yenile, Yenile);

        var panel = new PanelControl { BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        panel.Controls.Add(_takvim);
        panel.Controls.Add(_gezgin);
        IcerikEkle(panel);
    }

    private static Color AcikRenk(Color c) => Color.FromArgb(255, (c.R + 255 * 2) / 3, (c.G + 255 * 2) / 3, (c.B + 255 * 2) / 3);

    public override void Yenile() => GorunenAraligiYukle(true);

    private void GorunenAraligiYukle(bool zorla)
    {
        var aralik = _takvim.ActiveView.GetVisibleIntervals();
        if (aralik.Count == 0) return;
        DateTime bas = aralik.Start.Date, bit = aralik.End.Date.AddDays(1);
        if (!zorla && bas >= _yukluBas && bit <= _yukluBit) return;

        // Gezinirken sık sorgu atmamak için bir hafta öncesi/sonrası ile birlikte yükle
        bas = bas.AddDays(-7);
        bit = bit.AddDays(7);
        var sonuc = _randevu.DoktorTakvimi(bas, bit);
        if (!sonuc.Basarili) { Mesaj.Uyari(sonuc.Mesaj); return; }

        _depo.Appointments.Items.BeginUpdate();
        try
        {
            _depo.Appointments.Clear();
            _eslesme.Clear();
            foreach (var r in sonuc.Veri!.Where(r => r.DurumId != RandevuDurum.IptalEdildi))
            {
                var a = _depo.CreateAppointment(AppointmentType.Normal);
                a.Start = r.BaslangicZamani;
                a.End = r.BitisZamani;
                a.Subject = $"{r.HastaAdSoyad} ({r.Durum})";
                a.Description = string.IsNullOrWhiteSpace(r.Sikayet) ? "" : "Şikâyet: " + r.Sikayet;
                _depo.Appointments.Add(a);
                _eslesme[a] = r;
            }
        }
        finally { _depo.Appointments.Items.EndUpdate(); }
        _yukluBas = bas;
        _yukluBit = bit;
    }

    private RandevuDetayDto? Secili()
    {
        if (_takvim.SelectedAppointments.Count > 0 && _eslesme.TryGetValue(_takvim.SelectedAppointments[0], out var r)) return r;
        Mesaj.Uyari("Önce takvimden bir randevu seçin.");
        return null;
    }

    private void MuayeneAc(RandevuDetayDto r)
    {
        using var f = new FrmMuayene(r.RandevuId);
        if (!f.Yuklendi) return;
        f.ShowDialog(FindForm());
        Yenile();
    }

    private void GelmediIsaretle()
    {
        if (Secili() is not { } r) return;
        if (!Mesaj.Onay($"{r.HastaAdSoyad} ({r.BaslangicZamani:dd.MM HH:mm}) 'Gelmedi' olarak işaretlensin mi?")) return;
        if (Mesaj.Sonuc(new RandevuManager().DurumDegistir(r.RandevuId, RandevuDurum.Gelmedi), basariMesajiGoster: false)) Yenile();
    }
}

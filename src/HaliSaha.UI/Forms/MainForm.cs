using HaliSaha.UI.Helpers;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.UI.Forms;

public class MainForm : Form
{
    private readonly IServiceProvider _services;

    public MainForm(IServiceProvider services)
    {
        _services = services;
        Text = "Halı Saha Otomasyon Sistemi";
        WindowState = FormWindowState.Maximized;
        IsMdiContainer = true;
        StartPosition = FormStartPosition.CenterScreen;

        var menu = new MenuStrip();
        var islemler = new ToolStripMenuItem("İşlemler");
        islemler.DropDownItems.Add("Rezervasyonlar", null, (_, _) => Ac<RezervasyonForm>());
        islemler.DropDownItems.Add("Müşteriler", null, (_, _) => Ac<MusteriForm>());
        islemler.DropDownItems.Add("Ürün Satışı", null, (_, _) => Ac<SatisForm>());
        islemler.DropDownItems.Add("Ürün / Stok", null, (_, _) => Ac<UrunForm>());

        var yonetim = new ToolStripMenuItem("Yönetim");
        yonetim.DropDownItems.Add("Sahalar", null, (_, _) => Ac<SahaForm>());
        yonetim.Enabled = Oturum.AdminMi;

        var ai = new ToolStripMenuItem("AI Analiz");
        ai.DropDownItems.Add("Doluluk & Gelir Analizi", null, (_, _) => Ac<AnalizForm>());

        var hesap = new ToolStripMenuItem("Hesap");
        hesap.DropDownItems.Add("Çıkış", null, (_, _) =>
        {
            Oturum.Bitir();
            Close();
        });

        menu.Items.Add(islemler);
        menu.Items.Add(yonetim);
        menu.Items.Add(ai);
        menu.Items.Add(hesap);
        MainMenuStrip = menu;
        Controls.Add(menu);

        var status = new StatusStrip();
        status.Items.Add($"Kullanıcı: {Oturum.AktifKullanici?.AdSoyad} ({Oturum.AktifKullanici?.Rol})");
        Controls.Add(status);
    }

    private void Ac<TForm>() where TForm : Form
    {
        foreach (Form child in MdiChildren)
        {
            if (child is TForm)
            {
                child.Activate();
                return;
            }
        }

        var form = _services.GetRequiredService<TForm>();
        form.MdiParent = this;
        form.Show();
    }
}

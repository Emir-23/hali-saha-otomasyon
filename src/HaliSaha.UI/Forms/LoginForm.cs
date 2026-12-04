using HaliSaha.Business.Interfaces;
using HaliSaha.UI.Helpers;

namespace HaliSaha.UI.Forms;

public class LoginForm : Form
{
    private readonly IAuthService _auth;
    private readonly TextBox _txtUser = new();
    private readonly TextBox _txtPass = new();
    private readonly Button _btnGiris = new();

    public LoginForm(IAuthService auth)
    {
        _auth = auth;
        Text = "Halı Saha — Giriş";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(380, 220);

        var lblTitle = new Label
        {
            Text = "Halı Saha Otomasyon",
            Font = new Font("Segoe UI Semibold", 14f),
            AutoSize = true,
            Location = new Point(90, 20)
        };

        var lblUser = new Label { Text = "Kullanıcı", Location = new Point(40, 70), AutoSize = true };
        _txtUser.Location = new Point(140, 66);
        _txtUser.Width = 180;
        _txtUser.Text = "admin";

        var lblPass = new Label { Text = "Şifre", Location = new Point(40, 110), AutoSize = true };
        _txtPass.Location = new Point(140, 106);
        _txtPass.Width = 180;
        _txtPass.UseSystemPasswordChar = true;
        _txtPass.Text = "admin123";

        _btnGiris.Text = "Giriş Yap";
        _btnGiris.Location = new Point(140, 150);
        _btnGiris.Width = 180;
        _btnGiris.Height = 32;
        _btnGiris.Click += async (_, _) => await GirisAsync();

        AcceptButton = _btnGiris;
        Controls.AddRange([lblTitle, lblUser, _txtUser, lblPass, _txtPass, _btnGiris]);
    }

    private async Task GirisAsync()
    {
        await UiHelpers.GuvenliCalistirAsync(async () =>
        {
            var user = await _auth.GirisYapAsync(_txtUser.Text.Trim(), _txtPass.Text);
            if (user is null)
            {
                MessageBox.Show("Kullanıcı adı veya şifre hatalı.", "Giriş", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Oturum.Baslat(user);
            DialogResult = DialogResult.OK;
            Close();
        }, _btnGiris);
    }
}

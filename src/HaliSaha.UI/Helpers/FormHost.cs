namespace HaliSaha.UI.Helpers;

public static class FormHost
{
    public static void ShowIn(Control host, Form form)
    {
        host.SuspendLayout();
        host.Controls.Clear();

        form.TopLevel = false;
        form.FormBorderStyle = FormBorderStyle.None;
        form.Dock = DockStyle.Fill;
        form.ControlBox = false;
        form.MaximizeBox = false;
        form.MinimizeBox = false;
        form.Tag = host.FindForm();

        host.Controls.Add(form);
        form.Show();
        host.ResumeLayout();
    }

    public static T? ShellOf<T>(Control control) where T : Form =>
        control.Tag as T
        ?? control.Parent?.FindForm() as T
        ?? Application.OpenForms.OfType<T>().FirstOrDefault();
}

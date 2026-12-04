using HaliSaha.Business.Exceptions;

namespace HaliSaha.UI.Helpers;

public static class UiHelpers
{
    public static async Task GuvenliCalistirAsync(Func<Task> action, Control? busyTarget = null)
    {
        try
        {
            if (busyTarget is not null) busyTarget.Enabled = false;
            Cursor.Current = Cursors.WaitCursor;
            await action();
        }
        catch (BusinessException ex)
        {
            MessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor.Current = Cursors.Default;
            if (busyTarget is not null) busyTarget.Enabled = true;
        }
    }

    public static void HataGoster(Exception ex)
    {
        if (ex is BusinessException)
            MessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        else
            MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}

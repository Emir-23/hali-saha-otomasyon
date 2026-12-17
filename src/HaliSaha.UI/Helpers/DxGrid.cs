using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace HaliSaha.UI.Helpers;

public static class DxGrid
{
    public static (GridControl Control, GridView View) Olustur(DockStyle dock = DockStyle.Fill)
    {
        var grid = new GridControl { Dock = dock };
        var view = new GridView(grid);
        grid.MainView = view;
        grid.ViewCollection.Add(view);

        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.ReadOnly = true;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.FocusRectStyle = DrawFocusRectStyle.RowFocus;
        view.OptionsView.EnableAppearanceEvenRow = true;

        return (grid, view);
    }

    public static void Bind(GridControl grid, object? data)
    {
        grid.DataSource = null;
        grid.DataSource = data;
        if (grid.MainView is GridView view)
        {
            view.BestFitColumns();
            view.OptionsView.ColumnAutoWidth = true;
        }
    }

    public static T? SeciliSatir<T>(GridView view) where T : class
    {
        if (view.FocusedRowHandle < 0) return null;
        return view.GetRow(view.FocusedRowHandle) as T;
    }

    public static object? SeciliDeger(GridView view, string alan)
    {
        if (view.FocusedRowHandle < 0) return null;
        return view.GetRowCellValue(view.FocusedRowHandle, alan);
    }
}

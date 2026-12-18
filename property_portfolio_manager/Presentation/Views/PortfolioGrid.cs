using System.Globalization;

namespace property_portfolio_manager.Presentation.Views
{
    internal sealed class PortfolioGrid : DataGridView
    {
        public PortfolioGrid()
        {
            ForeColor = Color.FromArgb(30, 41, 59);
            Dock = DockStyle.Fill;
            BackgroundColor = Color.White;
            BorderStyle = BorderStyle.None;
            ReadOnly = true;
            AllowUserToAddRows = false;
            AllowUserToDeleteRows = false;
            AllowUserToResizeRows = false;
            MultiSelect = false;
            SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            RowHeadersVisible = false;
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            GridColor = Color.FromArgb(243, 246, 250);
            EnableHeadersVisualStyles = false;
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(226, 232, 240);
            ColumnHeadersDefaultCellStyle.ForeColor = ForeColor;
            ColumnHeadersDefaultCellStyle.SelectionBackColor = ColumnHeadersDefaultCellStyle.BackColor;
            ColumnHeadersDefaultCellStyle.SelectionForeColor = ForeColor;
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            ColumnHeadersHeight = 44;
            RowTemplate.Height = 44;
            DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            DefaultCellStyle.SelectionForeColor = ForeColor;
            AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        }

        public void AddColumn(string title, int width, string? format = null)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = title,
                FillWeight = width,
                MinimumWidth = width,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            if (format != null)
            {
                column.DefaultCellStyle.Format = format;
                column.DefaultCellStyle.FormatProvider = CultureInfo.GetCultureInfo("it-IT");
                column.DefaultCellStyle.NullValue = "—";
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            Columns.Add(column);
        }
    }
}

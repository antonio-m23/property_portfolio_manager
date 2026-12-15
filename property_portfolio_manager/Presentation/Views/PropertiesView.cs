using System.Data.Common;
using System.Globalization;
using Microsoft.Data.Sqlite;
using property_portfolio_manager.Models;
using property_portfolio_manager.Presentation.Forms;
using property_portfolio_manager.Services;

namespace property_portfolio_manager.Presentation.Views
{
    public partial class PropertiesView : UserControl
    {
        private readonly PropertyService? _service;
        private readonly DataGridView _grid = new();
        private readonly Label _count = new();
        private readonly Label _message = new();
        private readonly Button _add = new();

        private readonly Button _edit = new() { Text = "Edit", Enabled = false, Size = new Size(84, 38) };
        private readonly Button _delete = new() { Text = "Delete", Enabled = false, Size = new Size(90, 38) };
        private readonly Label _notice = new();

        private Property? Selection => _grid.SelectedRows.Count == 1
            ? _grid.SelectedRows[0].Tag as Property
            : null;

        public PropertiesView()
        {
            InitializeComponent();
            BuildLayout();
        }

        public PropertiesView(PropertyService service) : this()
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _add.Enabled = true;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // The Designer uses the parameterless constructor without a database.
            if (_service != null && !DesignMode)
            {
                LoadProperties();
            }
        }

        private void BuildLayout()
        {
            Size = new Size(960, 520);
            Padding = new Padding(24);
            BackColor = Color.FromArgb(243, 246, 250);
            ForeColor = Color.FromArgb(30, 41, 59);

            var toolbar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 58,
                ColumnCount = 4,
                RowCount = 1
            };
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _count.Dock = DockStyle.Fill;
            _count.Margin = new Padding(3, 3, 3, 20);
            _count.TextAlign = ContentAlignment.MiddleLeft;
            _count.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            toolbar.Controls.Add(_count);

            _edit.Click += EditProperty_Click;
            _delete.Click += DeleteProperty_Click;
            toolbar.Controls.Add(_edit);
            toolbar.Controls.Add(_delete);
            _add.Text = "+ Add property";
            _add.Size = new Size(160, 38);
            _add.FlatStyle = FlatStyle.Flat;
            _add.FlatAppearance.BorderSize = 0;
            _add.BackColor = ForeColor;
            _add.ForeColor = Color.White;
            _add.Enabled = false;
            _add.Click += AddProperty_Click;
            toolbar.Controls.Add(_add);

            _message.Dock = DockStyle.Fill;
            _message.BackColor = Color.White;
            _message.TextAlign = ContentAlignment.MiddleCenter;
            _message.Padding = new Padding(20);

            _grid.Dock = DockStyle.Fill;
            _grid.BackgroundColor = Color.White;
            _grid.BorderStyle = BorderStyle.None;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowHeadersVisible = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _grid.GridColor = BackColor;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(226, 232, 240);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = ForeColor;
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = _grid.ColumnHeadersDefaultCellStyle.BackColor;
            _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = ForeColor;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = 44;
            _grid.RowTemplate.Height = 44;
            _grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            _grid.DefaultCellStyle.SelectionForeColor = ForeColor;
            _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

            AddColumn("Address", 160);
            AddColumn("City", 110);
            AddColumn("Type", 115);
            AddColumn("Area (m²)", 103, "G");
            AddColumn("Purchased", 114, "dd/MM/yyyy");
            AddColumn("Price", 135, "C2");
            AddColumn("Costs", 115, "C2");
            AddColumn("Rent / month", 135, "C2");

            _grid.SelectionChanged += (_, _) =>
            {
                _edit.Enabled = _delete.Enabled = Selection != null;
                _notice.Visible = false;
            };

            _notice.Dock = DockStyle.Top;
            _notice.AutoSize = true;
            _notice.ForeColor = Color.Firebrick;
            _notice.Padding = new Padding(0, 0, 0, 10);
            _notice.Visible = false;

            Controls.Add(_grid);
            Controls.Add(_message);
            Controls.Add(_notice);
            Controls.Add(toolbar);
        }

        private void AddColumn(string title, int width, string? format = null)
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

            _grid.Columns.Add(column);
        }

        private void LoadProperties(long? selectedId = null)
        {
            _notice.Visible = false;
            _grid.Rows.Clear();
            _edit.Enabled = _delete.Enabled = false;
            _add.Enabled = true;
            try
            {
                var properties = _service!.GetAll();
                int selectedIndex = 0;
                foreach (var property in properties)
                {
                    // SelectionChanged can fire as soon as the first row is added.
                    var row = (DataGridViewRow)_grid.RowTemplate.Clone();
                    row.Tag = property;
                    row.CreateCells(_grid, property.Address, property.City, property.PropertyType,
                        (object?)property.AreaSqm ?? DBNull.Value,
                        property.PurchaseDate.ToDateTime(TimeOnly.MinValue),
                        property.PurchasePriceCents / 100m, property.AcquisitionCostsCents / 100m,
                        property.ExpectedMonthlyRentCents / 100m);

                    int index = _grid.Rows.Add(row);
                    if (property.Id == selectedId)
                    {
                        selectedIndex = index;
                    }
                }

                _count.Text = properties.Count == 1 ? "1 property" : $"{properties.Count} properties";
                _grid.Visible = properties.Count > 0;
                if (properties.Count > 0)
                {
                    _grid.CurrentCell = _grid.Rows[selectedIndex].Cells[0];
                    _grid.Rows[selectedIndex].Selected = true;
                    _edit.Enabled = _delete.Enabled = Selection != null;
                }
                _message.Visible = properties.Count == 0;
                _message.Text = "No properties yet.\r\nSelect Add property to register your first property.";
            }
            catch (Exception ex) when (ex is DbException or FormatException or OverflowException or InvalidCastException)
            {
                _grid.Visible = false;
                _message.Visible = true;
                _count.Text = "Properties unavailable";
                _message.Text = "Could not load properties. Reopen this page to try again.";
                _add.Enabled = false;
            }
        }

        private void AddProperty_Click(object? sender, EventArgs e)
        {
            using var dialog = new PropertyDialog(property =>
            {
                _service!.Create(property);
                return true;
            });
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                LoadProperties();
            }
        }

        private void EditProperty_Click(object? sender, EventArgs e)
        {
            if (Selection is not Property selected)
            {
                return;
            }

            try
            {
                var property = _service!.GetById(selected.Id);
                if (property == null)
                {
                    ReportMissingProperty();
                    return;
                }

                using var dialog = new PropertyDialog(_service.Update, property);
                var result = dialog.ShowDialog(this);
                if (result == DialogResult.OK)
                {
                    LoadProperties(property.Id);
                }
                else if (result == DialogResult.Abort)
                {
                    ReportMissingProperty();
                }
            }
            catch (Exception ex) when (ex is DbException or FormatException or OverflowException
                or InvalidCastException or ArgumentOutOfRangeException)
            {
                ShowNotice("Cannot open this property. Check its data and reopen the page.");
            }
        }

        private void DeleteProperty_Click(object? sender, EventArgs e)
        {
            if (Selection is not Property selected || !ConfirmDelete(selected))
            {
                return;
            }

            try
            {
                if (!_service!.Delete(selected.Id))
                {
                    ReportMissingProperty();
                    return;
                }

                LoadProperties();
            }
            catch (SqliteException ex) when (ex.SqliteExtendedErrorCode is 787 or 1811)
            {
                // SQLite also reports ON DELETE RESTRICT through an internal trigger.
                ShowNotice("Cannot delete this property. Check linked contracts, payments and other records.");
            }
            catch (DbException)
            {
                ShowNotice("Could not delete the property. Check the database and try again.");
            }
        }

        private bool ConfirmDelete(Property property)
        {
            using var dialog = new Form
            {
                Text = "Delete property",
                Font = Font,
                BackColor = Color.White,
                ForeColor = ForeColor,
                ShowInTaskbar = false,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(500, 220),
                Padding = new Padding(18)
            };
            var prompt = new Label
            {
                Dock = DockStyle.Fill,
                UseMnemonic = false,
                AutoEllipsis = true,
                Text = $"Permanently delete property #{property.Id}? This cannot be undone.\r\n\r\n" +
                    $"{property.Address}, {property.City} ({property.PropertyType})"
            };
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                FlowDirection = FlowDirection.RightToLeft
            };
            var delete = new Button
            {
                Text = "Delete property",
                TabIndex = 1,
                DialogResult = DialogResult.Yes,
                Size = new Size(160, 38),
                BackColor = Color.Firebrick,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            var cancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Size = new Size(100, 38)
            };
            actions.Controls.Add(delete);
            actions.Controls.Add(cancel);
            dialog.Controls.Add(prompt);
            dialog.Controls.Add(actions);
            dialog.AcceptButton = cancel;
            dialog.CancelButton = cancel;
            dialog.ActiveControl = cancel;
            return dialog.ShowDialog(this) == DialogResult.Yes;
        }

        private void ReportMissingProperty()
        {
            LoadProperties();
            ShowNotice("This property no longer exists. No changes were saved.");
        }

        private void ShowNotice(string message)
        {
            _notice.Text = message;
            _notice.Visible = true;
        }
    }
}

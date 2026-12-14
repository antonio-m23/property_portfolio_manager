using System.Data.Common;
using System.Globalization;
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

            // Editing and deletion will be enabled when their workflows are connected.
            toolbar.Controls.Add(new Button { Text = "Edit", Enabled = false, Size = new Size(84, 38) });
            toolbar.Controls.Add(new Button { Text = "Delete", Enabled = false, Size = new Size(90, 38) });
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

            Controls.Add(_grid);
            Controls.Add(_message);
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

        private void LoadProperties()
        {
            _grid.Rows.Clear();
            _add.Enabled = true;
            try
            {
                var properties = _service!.GetAll();
                foreach (var property in properties)
                {
                    _grid.Rows.Add(property.Address, property.City, property.PropertyType,
                        (object?)property.AreaSqm ?? DBNull.Value,
                        property.PurchaseDate.ToDateTime(TimeOnly.MinValue),
                        property.PurchasePriceCents / 100m, property.AcquisitionCostsCents / 100m,
                        property.ExpectedMonthlyRentCents / 100m);
                }

                _count.Text = properties.Count == 1 ? "1 property" : $"{properties.Count} properties";
                _grid.Visible = properties.Count > 0;
                _message.Visible = properties.Count == 0;
                _message.Text = "No properties yet.\r\nSelect Add property to register your first property.";
            }
            catch (DbException)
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
            using var dialog = new PropertyDialog(property => _service!.Create(property));
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                LoadProperties();
            }
        }
    }
}

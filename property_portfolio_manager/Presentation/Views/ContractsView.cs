using System.Data.Common;
using property_portfolio_manager.Models;
using property_portfolio_manager.Services;

namespace property_portfolio_manager.Presentation.Views
{
    public sealed class ContractsView : UserControl
    {
        private readonly PropertyService _propertyService;
        private readonly RentalContractService _contractService;
        private readonly long? _initialPropertyId;
        private readonly PortfolioGrid _grid = new();
        private readonly ComboBox _property = new() { AccessibleName = "Property" };
        private readonly ComboBox _status = new() { AccessibleName = "Status" };
        private readonly Button _reset = new() { Text = "Reset filters", Size = new Size(125, 36) };
        private readonly Label _count = new();
        private readonly Label _message = new();
        private IReadOnlyList<RentalContract> _contracts = [];
        private Dictionary<long, string> _addresses = new();

        private sealed record PropertyOption(long Id, string Label)
        {
            public override string ToString() => Label;
        }

        public ContractsView(PropertyService propertyService, RentalContractService contractService, long? propertyId)
        {
            _propertyService = propertyService ?? throw new ArgumentNullException(nameof(propertyService));
            _contractService = contractService ?? throw new ArgumentNullException(nameof(contractService));
            _initialPropertyId = propertyId;
            BuildLayout();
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
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _count.Dock = DockStyle.Fill;
            _count.Margin = new Padding(3, 3, 3, 20);
            _count.TextAlign = ContentAlignment.MiddleLeft;
            _count.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            _property.DropDownStyle = _status.DropDownStyle = ComboBoxStyle.DropDownList;
            _property.Dock = DockStyle.Top;
            _status.Width = 155;
            _property.Margin = _status.Margin = new Padding(3, 7, 9, 3);
            _status.Items.Add("All statuses");
            foreach (var status in Enum.GetValues<RentalContractStatus>())
            {
                _status.Items.Add(status);
            }
            _status.SelectedIndex = 0;
            _reset.Click += (_, _) =>
            {
                _property.SelectedIndex = 0;
                _status.SelectedIndex = 0;
            };

            toolbar.Controls.Add(_count);
            toolbar.Controls.Add(_property);
            toolbar.Controls.Add(_status);
            toolbar.Controls.Add(_reset);

            _message.Dock = DockStyle.Fill;
            _message.BackColor = Color.White;
            _message.TextAlign = ContentAlignment.MiddleCenter;
            _grid.AddColumn("Property", 200);
            _grid.AddColumn("Tenant", 125);
            _grid.AddColumn("Start date", 110, "dd/MM/yyyy");
            _grid.AddColumn("Planned end", 116, "dd/MM/yyyy");
            _grid.AddColumn("Actual end", 110, "dd/MM/yyyy");
            _grid.AddColumn("Rent / month", 128, "C2");
            _grid.AddColumn("Due day", 84, "D");
            _grid.AddColumn("Status", 105);

            Controls.Add(_grid);
            Controls.Add(_message);
            Controls.Add(toolbar);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode || _property.Items.Count > 0)
            {
                return;
            }

            try
            {
                // Load both lists once so filter changes never issue per-row queries.
                _addresses = _propertyService.GetAll().ToDictionary(p => p.Id, p => $"{p.Address} — {p.City}");
                _contracts = _contractService.GetAll();
            }
            catch (Exception ex) when (ex is DbException or FormatException or OverflowException or InvalidCastException)
            {
                _property.Enabled = _status.Enabled = _reset.Enabled = false;
                _grid.Visible = false;
                _message.ForeColor = Color.Firebrick;
                _message.Text = "Unable to load contracts. Reopen Contracts to try again.";
                return;
            }

            _property.Items.Add("All properties");
            _property.SelectedIndex = 0;
            foreach (var address in _addresses.OrderBy(pair => pair.Value))
            {
                int index = _property.Items.Add(new PropertyOption(address.Key, $"{address.Value} (#{address.Key})"));
                if (address.Key == _initialPropertyId)
                {
                    _property.SelectedIndex = index;
                }
            }

            if (_initialPropertyId.HasValue && _property.SelectedIndex == 0)
            {
                _property.SelectedIndex = _property.Items.Add(
                    new PropertyOption(_initialPropertyId.Value, $"Unavailable property #{_initialPropertyId}"));
            }

            ApplyFilters();
            _property.SelectedIndexChanged += (_, _) => ApplyFilters();
            _status.SelectedIndexChanged += (_, _) => ApplyFilters();
        }

        private void ApplyFilters()
        {
            long? propertyId = (_property.SelectedItem as PropertyOption)?.Id;
            var statusFilter = _status.SelectedItem as RentalContractStatus?;
            var today = DateOnly.FromDateTime(DateTime.Today);
            _reset.Enabled = propertyId.HasValue || statusFilter.HasValue;
            _grid.Rows.Clear();

            foreach (var contract in _contracts)
            {
                if (propertyId.HasValue && propertyId != contract.PropertyId)
                {
                    continue;
                }

                var status = RentalContractStatusResolver.Resolve(contract, today);
                if (statusFilter.HasValue && statusFilter != status)
                {
                    continue;
                }

                int index = _grid.Rows.Add(
                    _addresses.GetValueOrDefault(contract.PropertyId, $"Property #{contract.PropertyId}"),
                    contract.TenantName, contract.StartDate, contract.PlannedEndDate,
                    (object?)contract.ActualEndDate ?? DBNull.Value,
                    contract.MonthlyRentCents / 100m, contract.DueDay, status);
                var cell = _grid.Rows[index].Cells[7];
                cell.Style.ForeColor = cell.Style.SelectionForeColor = status switch
                {
                    RentalContractStatus.Active => Color.FromArgb(21, 107, 65),
                    RentalContractStatus.Upcoming => Color.FromArgb(29, 78, 186),
                    RentalContractStatus.Expired => Color.FromArgb(164, 71, 8),
                    _ => Color.FromArgb(71, 85, 105)
                };
            }

            int count = _grid.Rows.Count;
            string noun = _contracts.Count == 1 ? "contract" : "contracts";
            _count.Text = _reset.Enabled ? $"{count} of {_contracts.Count} {noun}" : $"{count} {noun}";
            _grid.Visible = count > 0;
            _message.Visible = count == 0;
            _message.Text = _contracts.Count == 0
                ? "No rental contracts yet."
                : "No contracts match the selected filters. Reset filters to see all contracts.";
        }
    }
}

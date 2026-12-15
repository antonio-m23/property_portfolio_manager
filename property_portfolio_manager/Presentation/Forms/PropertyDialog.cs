using System.Data.Common;
using System.Globalization;
using property_portfolio_manager.Models;
using property_portfolio_manager.Services;

namespace property_portfolio_manager.Presentation.Forms
{
    internal sealed class PropertyDialog : Form
    {
        private static readonly CultureInfo Italian = CultureInfo.GetCultureInfo("it-IT");
        private readonly Func<Property, bool> _save;
        private readonly long _id;
        private readonly ComboBox _type = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox _address = new();
        private readonly TextBox _city = new();
        private readonly TextBox _area = new() { PlaceholderText = "Optional" };
        private readonly DateTimePicker _date = new()
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd/MM/yyyy"
        };
        private readonly TextBox _price = new();
        private readonly TextBox _costs = new() { Text = "0,00" };
        private readonly TextBox _rent = new() { Text = "0,00" };
        private readonly Label _error = new();

        // The Visual Studio Designer has no service or record to save.
        public PropertyDialog() : this(_ => false)
        {
            if (AcceptButton is Button save)
            {
                save.Enabled = false;
            }
        }

        public PropertyDialog(Func<Property, bool> save, Property? property = null)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _id = property?.Id ?? 0;
            Text = property == null ? "Add property" : "Edit property";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 10);
            ForeColor = Color.FromArgb(30, 41, 59);
            BackColor = Color.White;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            ClientSize = new Size(600, 510);
            Padding = new Padding(20);

            foreach (var type in Enum.GetValues<PropertyType>())
            {
                _type.Items.Add(type);
            }
            _type.SelectedItem = PropertyType.Apartment;
            BuildLayout();
            if (property != null)
            {
                _type.SelectedItem = property.PropertyType;
                _address.Text = property.Address;
                _city.Text = property.City;
                _area.Text = property.AreaSqm?.ToString(Italian);
                _date.Value = property.PurchaseDate.ToDateTime(TimeOnly.MinValue);
                _price.Text = (property.PurchasePriceCents / 100m).ToString("F2", Italian);
                _costs.Text = (property.AcquisitionCostsCents / 100m).ToString("F2", Italian);
                _rent.Text = (property.ExpectedMonthlyRentCents / 100m).ToString("F2", Italian);
            }
        }

        private void BuildLayout()
        {
            var fields = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                AutoScroll = true
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            AddField(fields, "Property type", _type, 0, 0);
            AddField(fields, "Area (m²)", _area, 1, 0);
            AddField(fields, "Address", _address, 0, 1);
            AddField(fields, "City", _city, 1, 1);
            AddField(fields, "Purchase date", _date, 0, 2);
            AddField(fields, "Purchase price (€)", _price, 1, 2);
            AddField(fields, "Acquisition costs (€)", _costs, 0, 3);
            AddField(fields, "Expected monthly rent (€)", _rent, 1, 3);

            var hint = new Label
            {
                AutoSize = true,
                Text = "Use a decimal comma without thousands separators, e.g. 125000,50.",
                ForeColor = Color.FromArgb(71, 85, 105),
                Margin = new Padding(6)
            };
            fields.Controls.Add(hint, 0, 4);
            fields.SetColumnSpan(hint, 2);
            _error.Dock = DockStyle.Fill;
            _error.ForeColor = Color.Firebrick;
            _error.Margin = new Padding(6);
            _error.AutoSize = true;
            fields.Controls.Add(_error, 0, 5);
            fields.SetColumnSpan(_error, 2);

            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                FlowDirection = FlowDirection.RightToLeft
            };
            var save = new Button
            {
                Text = "Save",
                Size = new Size(120, 38),
                BackColor = ForeColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            save.Click += Save_Click;
            var cancel = new Button
            {
                Text = "Cancel",
                Size = new Size(100, 38),
                DialogResult = DialogResult.Cancel
            };
            actions.Controls.Add(save);
            actions.Controls.Add(cancel);
            AcceptButton = save;
            CancelButton = cancel;
            Controls.Add(fields);
            Controls.Add(actions);
        }

        private void AddField(TableLayoutPanel layout, string label, Control input, int column, int row)
        {
            var field = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6), Height = 58 };
            field.AutoSize = true;
            input.AccessibleName = label;
            input.TextChanged += (_, _) => _error.Text = string.Empty;
            input.Dock = DockStyle.Top;
            field.Controls.Add(input);
            field.Controls.Add(new Label { Text = label, Dock = DockStyle.Top, Height = 26 });
            layout.Controls.Add(field, column, row);
        }

        private void Save_Click(object? sender, EventArgs e)
        {
            double? area = null;
            if (!string.IsNullOrWhiteSpace(_area.Text))
            {
                if (!double.TryParse(_area.Text.Trim(), NumberStyles.AllowDecimalPoint |
                    NumberStyles.AllowLeadingSign, Italian, out double value))
                {
                    _error.Text = "Enter a valid area in m² or leave it blank.";
                    _area.Focus();
                    return;
                }
                area = value;
            }

            if (!TryReadCents(_price, out long price) ||
                !TryReadCents(_costs, out long costs) ||
                !TryReadCents(_rent, out long rent))
            {
                return;
            }

            // Build a separate model so cancelling never mutates the original property.
            var property = new Property
            {
                Id = _id,
                PropertyType = (PropertyType)_type.SelectedItem!,
                Address = _address.Text.Trim(),
                City = _city.Text.Trim(),
                AreaSqm = area,
                PurchaseDate = DateOnly.FromDateTime(_date.Value),
                PurchasePriceCents = price,
                AcquisitionCostsCents = costs,
                ExpectedMonthlyRentCents = rent
            };

            try
            {
                // A missing record must not be reported as a successful edit.
                DialogResult = _save(property) ? DialogResult.OK : DialogResult.Abort;
            }
            catch (PropertyValidationException ex)
            {
                _error.Text = ex.Message;
                if (string.IsNullOrWhiteSpace(_address.Text))
                {
                    _address.Focus();
                }
                else if (string.IsNullOrWhiteSpace(_city.Text))
                {
                    _city.Focus();
                }
            }
            catch (DbException)
            {
                _error.Text = "Could not save this property. Check the database and try again.";
            }
        }

        private bool TryReadCents(TextBox input, out long cents)
        {
            cents = 0;
            string text = input.Text.Trim();
            int comma = text.IndexOf(',');
            // Reject excess precision instead of silently rounding a monetary value.
            if ((comma >= 0 && text.Length - comma > 3) ||
                !decimal.TryParse(text, NumberStyles.AllowDecimalPoint, Italian, out decimal amount) ||
                amount > long.MaxValue / 100m)
            {
                _error.Text = $"{input.AccessibleName}: enter a non-negative amount with up to two decimals.";
                input.Focus();
                return false;
            }

            cents = (long)(amount * 100m);
            return true;
        }
    }
}

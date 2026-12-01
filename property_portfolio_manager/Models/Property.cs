using System.Collections.Generic;
using System.Text;
using System;

namespace property_portfolio_manager.Models
{
    public sealed class Property
    {
        public long Id { get; set; }

        public PropertyType PropertyType { get; set; }

        public string Address { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public double? AreaSqm { get; set; }

        public DateOnly PurchaseDate { get; set; }

        public long PurchasePriceCents { get; set; }

        public long AcquisitionCostsCents { get; set; }

        public long ExpectedMonthlyRentCents { get; set; }
    }
}
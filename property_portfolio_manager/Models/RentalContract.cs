using System;

namespace property_portfolio_manager.Models
{
    public sealed class RentalContract
    {
        public long Id { get; set; }

        public long PropertyId { get; set; }

        public string TenantName { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }

        public DateOnly PlannedEndDate { get; set; }

        public DateOnly? ActualEndDate { get; set; }

        public long MonthlyRentCents { get; set; }

        public int DueDay { get; set; }
    }
}

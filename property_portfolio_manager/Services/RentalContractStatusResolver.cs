using property_portfolio_manager.Models;

namespace property_portfolio_manager.Services
{
    public static class RentalContractStatusResolver
    {
        public static RentalContractStatus Resolve(RentalContract contract, DateOnly referenceDate)
        {
            ArgumentNullException.ThrowIfNull(contract);

            if (referenceDate < contract.StartDate)
            {
                return RentalContractStatus.Upcoming;
            }

            // The final rental day is inclusive, even when a closure is recorded in advance.
            DateOnly lastDay = contract.ActualEndDate ?? contract.PlannedEndDate;
            if (referenceDate <= lastDay)
            {
                return RentalContractStatus.Active;
            }

            return contract.ActualEndDate.HasValue
                ? RentalContractStatus.Closed
                : RentalContractStatus.Expired;
        }
    }
}

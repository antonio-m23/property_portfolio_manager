using System;
using System.Collections.Generic;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Services
{
    public static class RentalContractValidator
    {
        public static IReadOnlyList<string> Validate(RentalContract contract)
        {
            ArgumentNullException.ThrowIfNull(contract);

            List<string> errors = new();

            if (contract.PropertyId <= 0)
            {
                errors.Add("Please select a valid property.");
            }

            if (string.IsNullOrWhiteSpace(contract.TenantName))
            {
                errors.Add("Tenant name is required.");
            }

            if (contract.StartDate == default)
            {
                errors.Add("Contract start date is required.");
            }

            if (contract.PlannedEndDate == default)
            {
                errors.Add("Planned end date is required.");
            }

            // Compare only supplied dates. Both endpoints are inclusive in SQLite.
            if (contract.StartDate != default && contract.PlannedEndDate != default &&
                contract.PlannedEndDate < contract.StartDate)
            {
                errors.Add("Planned end date cannot be before the start date.");
            }

            if (contract.ActualEndDate is DateOnly actualEndDate)
            {
                if (actualEndDate == default)
                {
                    errors.Add("Please enter a valid actual end date.");
                }
                else if (contract.StartDate != default && actualEndDate < contract.StartDate)
                {
                    errors.Add("Actual end date cannot be before the start date.");
                }
                else if (contract.PlannedEndDate != default && actualEndDate > contract.PlannedEndDate)
                {
                    errors.Add("Actual end date cannot be after the planned end date.");
                }
            }

            if (contract.MonthlyRentCents <= 0)
            {
                errors.Add("Monthly rent must be greater than zero.");
            }

            if (contract.DueDay is < 1 or > 31)
            {
                errors.Add("Rent due day must be between 1 and 31.");
            }

            return errors;
        }
    }
}

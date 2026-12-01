using System;
using System.Collections.Generic;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Services
{
    public static class PropertyValidator
    {
        public static IReadOnlyList<string> Validate(Property property)
        {
            ArgumentNullException.ThrowIfNull(property);

            List<string> errors = new();

            if (!Enum.IsDefined(property.PropertyType))
            {
                errors.Add("Please select a valid property type.");
            }

            if (string.IsNullOrWhiteSpace(property.Address))
            {
                errors.Add("Property address is required.");
            }

            if (string.IsNullOrWhiteSpace(property.City))
            {
                errors.Add("Property city is required.");
            }

            if (property.AreaSqm is double area &&
                (!double.IsFinite(area) || area <= 0))
            {
                errors.Add("Property area must be greater than zero.");
            }

            if (property.PurchaseDate == default)
            {
                errors.Add("Purchase date is required.");
            }

            if (property.PurchasePriceCents < 0)
            {
                errors.Add("Purchase price cannot be negative.");
            }

            if (property.AcquisitionCostsCents < 0)
            {
                errors.Add("Acquisition costs cannot be negative.");
            }

            if (property.ExpectedMonthlyRentCents < 0)
            {
                errors.Add("Expected monthly rent cannot be negative.");
            }

            return errors;
        }
    }
}

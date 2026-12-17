using System;
using System.Collections.Generic;

namespace property_portfolio_manager.Services
{
    public sealed class RentalContractValidationException : Exception
    {
        public IReadOnlyList<string> Errors { get; }

        internal RentalContractValidationException(IReadOnlyList<string> errors)
            : base(string.Join(Environment.NewLine, errors))
        {
            Errors = errors;
        }
    }
}

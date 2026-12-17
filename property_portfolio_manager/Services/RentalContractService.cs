using System;
using System.Collections.Generic;
using property_portfolio_manager.Data.Repositories;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Services
{
    public sealed class RentalContractService
    {
        private readonly RentalContractRepository _repository;

        public RentalContractService(RentalContractRepository repository)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
        }

        public long Create(RentalContract contract)
        {
            EnsureValid(contract);
            return _repository.Insert(contract);
        }

        public RentalContract? GetById(long id)
        {
            return _repository.GetById(id);
        }

        public IReadOnlyList<RentalContract> GetAll()
        {
            return _repository.GetAll();
        }

        public IReadOnlyList<RentalContract> GetByPropertyId(long propertyId)
        {
            return _repository.GetByPropertyId(propertyId);
        }

        public bool Update(RentalContract contract)
        {
            EnsureValid(contract);

            // An edit based on an older copy must not undo a recorded closure.
            if (_repository.UpdateIfEndDateMatches(contract))
            {
                return true;
            }

            if (_repository.GetById(contract.Id) == null)
            {
                return false;
            }

            throw new InvalidOperationException(
                "Reload the contract before editing. Use Close to record its actual end date.");
        }

        public bool Close(long id, DateOnly actualEndDate)
        {
            var contract = _repository.GetById(id);
            if (contract == null)
            {
                return false;
            }

            contract.ActualEndDate = actualEndDate;
            EnsureValid(contract);

            if (_repository.TryClose(id, actualEndDate))
            {
                return true;
            }

            // Another caller may have closed or deleted the record since it was read.
            var current = _repository.GetById(id);
            if (current == null)
            {
                return false;
            }

            if (current.ActualEndDate != actualEndDate)
            {
                throw new InvalidOperationException(
                    "This contract is already closed with a different end date.");
            }

            return true;
        }

        public bool Delete(long id)
        {
            return _repository.Delete(id);
        }

        private static void EnsureValid(RentalContract contract)
        {
            var errors = RentalContractValidator.Validate(contract);
            if (errors.Count > 0)
            {
                throw new RentalContractValidationException(errors);
            }
        }
    }
}

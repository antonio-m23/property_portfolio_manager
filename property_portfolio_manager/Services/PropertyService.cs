using System;
using System.Collections.Generic;
using property_portfolio_manager.Data.Repositories;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Services
{
    public sealed class PropertyService
    {
        private readonly PropertyRepository _repository;

        public PropertyService(PropertyRepository repository)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
        }

        public long Create(Property property)
        {
            EnsureValid(property);
            return _repository.Insert(property);
        }

        public Property? GetById(long id)
        {
            return _repository.GetById(id);
        }

        public IReadOnlyList<Property> GetAll()
        {
            return _repository.GetAll();
        }

        public bool Update(Property property)
        {
            EnsureValid(property);
            return _repository.Update(property);
        }

        public bool Delete(long id)
        {
            // Reserve false for missing records. Constraint failures must reach the caller.
            return _repository.Delete(id);
        }

        private static void EnsureValid(Property property)
        {
            var errors = PropertyValidator.Validate(property);
            if (errors.Count > 0)
            {
                throw new PropertyValidationException(errors);
            }
        }
    }
}

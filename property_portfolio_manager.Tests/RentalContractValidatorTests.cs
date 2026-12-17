using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using property_portfolio_manager.Models;
using property_portfolio_manager.Services;

namespace property_portfolio_manager.Tests
{
    [TestClass]
    public sealed class RentalContractValidatorTests
    {
        [TestMethod]
        public void Validate_NullContract_ThrowsArgumentNullException()
        {
            Assert.ThrowsExactly<ArgumentNullException>(
                () => RentalContractValidator.Validate(null!));
        }

        [TestMethod]
        public void Validate_NewContractWithoutActualEndDate_ReturnsNoErrors()
        {
            // Arrange
            RentalContract contract = CreateValidContract();

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.IsEmpty(errors);
        }

        [TestMethod]
        [DataRow(1, 1)]
        [DataRow(2, 29)]
        [DataRow(12, 31)]
        public void Validate_ValidActualEndDate_ReturnsNoErrors(int month, int day)
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.ActualEndDate = new DateOnly(2024, month, day);

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.IsEmpty(errors);
        }

        [TestMethod]
        public void Validate_SingleDayContract_ReturnsNoErrors()
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.PlannedEndDate = contract.StartDate;
            contract.ActualEndDate = contract.StartDate;

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.IsEmpty(errors);
        }

        [TestMethod]
        [DataRow(1, 1L)]
        [DataRow(31, long.MaxValue)]
        public void Validate_ValidLimits_ReturnsNoErrors(int dueDay, long rent)
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.DueDay = dueDay;
            contract.MonthlyRentCents = rent;

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.IsEmpty(errors);
        }

        [TestMethod]
        [DataRow(0L)]
        [DataRow(-1L)]
        public void Validate_InvalidPropertyId_ReturnsError(long propertyId)
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.PropertyId = propertyId;

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Please select a valid property.", errors[0]);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("  \t ")]
        public void Validate_MissingTenantName_ReturnsError(string name)
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.TenantName = name;

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Tenant name is required.", errors[0]);
        }

        [TestMethod]
        public void Validate_MissingStartDate_ReturnsError()
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.StartDate = default;

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Contract start date is required.", errors[0]);
        }

        [TestMethod]
        public void Validate_MissingPlannedEndDate_ReturnsError()
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.PlannedEndDate = default;
            contract.ActualEndDate = contract.StartDate;

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Planned end date is required.", errors[0]);
        }

        [TestMethod]
        public void Validate_PlannedEndBeforeStart_ReturnsError()
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.PlannedEndDate = contract.StartDate.AddDays(-1);

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Planned end date cannot be before the start date.", errors[0]);
        }

        [TestMethod]
        public void Validate_DefaultActualEndDate_ReturnsError()
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.ActualEndDate = default(DateOnly);

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Please enter a valid actual end date.", errors[0]);
        }

        [TestMethod]
        public void Validate_ActualEndBeforeStart_ReturnsError()
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.ActualEndDate = contract.StartDate.AddDays(-1);

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Actual end date cannot be before the start date.", errors[0]);
        }

        [TestMethod]
        public void Validate_ActualEndAfterPlannedEnd_ReturnsError()
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.ActualEndDate = contract.PlannedEndDate.AddDays(1);

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Actual end date cannot be after the planned end date.", errors[0]);
        }

        [TestMethod]
        [DataRow(0L)]
        [DataRow(-1L)]
        public void Validate_NonPositiveMonthlyRent_ReturnsError(long rent)
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.MonthlyRentCents = rent;

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Monthly rent must be greater than zero.", errors[0]);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(32)]
        public void Validate_InvalidDueDay_ReturnsError(int dueDay)
        {
            // Arrange
            RentalContract contract = CreateValidContract();
            contract.DueDay = dueDay;

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            Assert.HasCount(1, errors);
            Assert.AreEqual("Rent due day must be between 1 and 31.", errors[0]);
        }

        [TestMethod]
        public void Validate_MultipleInvalidFields_ReturnsAllErrors()
        {
            // Arrange
            RentalContract contract = new();

            // Act
            var errors = RentalContractValidator.Validate(contract);

            // Assert
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "Please select a valid property.",
                    "Tenant name is required.",
                    "Contract start date is required.",
                    "Planned end date is required.",
                    "Monthly rent must be greater than zero.",
                    "Rent due day must be between 1 and 31."
                },
                errors.ToArray());
        }

        private static RentalContract CreateValidContract()
        {
            return new RentalContract
            {
                PropertyId = 1,
                TenantName = "Test Tenant",
                StartDate = new DateOnly(2024, 1, 1),
                PlannedEndDate = new DateOnly(2024, 12, 31),
                MonthlyRentCents = 95000,
                DueDay = 5
            };
        }
    }
}

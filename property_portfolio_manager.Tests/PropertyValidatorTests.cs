using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using property_portfolio_manager.Models;
using property_portfolio_manager.Services;

namespace property_portfolio_manager.Tests
{
    [TestClass]
    public sealed class PropertyValidatorTests
    {
        [TestMethod]
        public void Validate_NegativePurchasePrice_ReturnsError()
        {
            // Arrange
            Property property = CreateValidProperty();
            property.PurchasePriceCents = -100;

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(
                "Purchase price cannot be negative.",
                errors[0]
            );
        }

        [TestMethod]
        public void Validate_ValidProperty_ReturnsNoErrors()
        {
            // Arrange
            Property property = CreateValidProperty();

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(0, errors.Count);
        }


        [TestMethod]
        public void Validate_EmptyAddress_ReturnsError()
        {
            // Arrange
            Property property = CreateValidProperty();
            property.Address = "";

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(
                "Property address is required.",
                errors[0]
            );
        }

        [TestMethod]
        public void Validate_WhitespaceCity_ReturnsError()
        {
            // Arrange
            Property property = CreateValidProperty();
            property.City = "   ";

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(
                "Property city is required.",
                errors[0]
            );
        }


        [TestMethod]
        public void Validate_InvalidPropertyType_ReturnsError()
        {
            // Arrange
            Property property = CreateValidProperty();
            property.PropertyType = (PropertyType)99;

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(
                "Please select a valid property type.",
                errors[0]
            );
        }


        [DataTestMethod]
        [DataRow(0.0)]
        [DataRow(-10.5)]
        [DataRow(double.NaN)]
        [DataRow(double.PositiveInfinity)]
        public void Validate_InvalidArea_ReturnsError(double area)
        {
            // Arrange
            Property property = CreateValidProperty();
            property.AreaSqm = area;

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(
                "Property area must be greater than zero.",
                errors[0]
            );
        }


        [TestMethod]
        public void Validate_MissingPurchaseDate_ReturnsError()
        {
            // Arrange
            Property property = CreateValidProperty();
            property.PurchaseDate = default;

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(
                "Purchase date is required.",
                errors[0]
            );
        }


        [TestMethod]
        public void Validate_NullArea_ReturnsNoErrors()
        {
            // Arrange
            Property property = CreateValidProperty();
            property.AreaSqm = null;

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(0, errors.Count);
        }


        [TestMethod]
        public void Validate_NegativeAcquisitionCosts_ReturnsError()
        {
            // Arrange
            Property property = CreateValidProperty();
            property.AcquisitionCostsCents = -100;

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(
                "Acquisition costs cannot be negative.",
                errors[0]
            );
        }


        [TestMethod]
        public void Validate_NegativeExpectedMonthlyRent_ReturnsError()
        {
            // Arrange
            Property property = CreateValidProperty();
            property.ExpectedMonthlyRentCents = -100;

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(
                "Expected monthly rent cannot be negative.",
                errors[0]
            );
        }


        [TestMethod]
        public void Validate_ZeroFinancialAmounts_ReturnsNoErrors()
        {
            // Arrange
            Property property = CreateValidProperty();
            property.PurchasePriceCents = 0;
            property.AcquisitionCostsCents = 0;
            property.ExpectedMonthlyRentCents = 0;

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(0, errors.Count);
        }


        [TestMethod]
        public void Validate_MultipleInvalidFields_ReturnsAllErrors()
        {
            // Arrange
            Property property = CreateValidProperty();

            property.PropertyType = (PropertyType)99;
            property.Address = "";
            property.PurchaseDate = default;
            property.AcquisitionCostsCents = -100;

            // Act
            var errors = PropertyValidator.Validate(property);

            // Assert
            Assert.AreEqual(4, errors.Count);

            CollectionAssert.AreEquivalent(
                new[]
                {
            "Please select a valid property type.",
            "Property address is required.",
            "Purchase date is required.",
            "Acquisition costs cannot be negative."
                },
                errors.ToArray()
            );
        }

        private static Property CreateValidProperty()
        {
            return new Property
            {
                PropertyType = PropertyType.Apartment,
                Address = "Via Roma 10",
                City = "Torino",
                AreaSqm = 85.5,
                PurchaseDate = new DateOnly(2026, 1, 15),
                PurchasePriceCents = 18550075,
                AcquisitionCostsCents = 500000,
                ExpectedMonthlyRentCents = 95000
            };
        }
    }
}

using Microsoft.VisualStudio.TestTools.UnitTesting;
using property_portfolio_manager.Models;
using property_portfolio_manager.Services;

namespace property_portfolio_manager.Tests
{
    [TestClass]
    public sealed class RentalContractStatusResolverTests
    {
        [TestMethod]
        [DataRow(-1, RentalContractStatus.Upcoming)]
        [DataRow(0, RentalContractStatus.Active)]
        [DataRow(1, RentalContractStatus.Active)]
        [DataRow(2, RentalContractStatus.Active)]
        [DataRow(3, RentalContractStatus.Expired)]
        public void Resolve_WithoutClosure_UsesInclusivePlannedDates(int offset, RentalContractStatus expected)
        {
            // Arrange
            var start = new DateOnly(2024, 2, 28);
            var contract = new RentalContract { StartDate = start, PlannedEndDate = start.AddDays(2) };

            // Act
            var status = RentalContractStatusResolver.Resolve(contract, start.AddDays(offset));

            // Assert
            Assert.AreEqual(expected, status);
        }

        [TestMethod]
        [DataRow(-1, RentalContractStatus.Upcoming)]
        [DataRow(0, RentalContractStatus.Active)]
        [DataRow(1, RentalContractStatus.Active)]
        [DataRow(2, RentalContractStatus.Closed)]
        [DataRow(3, RentalContractStatus.Closed)]
        public void Resolve_WithEarlyClosure_UsesInclusiveActualEnd(int offset, RentalContractStatus expected)
        {
            // Arrange
            var start = new DateOnly(2024, 2, 28);
            var contract = new RentalContract
            {
                StartDate = start,
                PlannedEndDate = start.AddDays(2),
                ActualEndDate = start.AddDays(1)
            };

            // Act
            var status = RentalContractStatusResolver.Resolve(contract, start.AddDays(offset));

            // Assert
            Assert.AreEqual(expected, status);
        }

        [TestMethod]
        public void Resolve_SingleDayContract_IsActiveOnItsOnlyDay()
        {
            var day = new DateOnly(2026, 1, 1);
            var contract = new RentalContract { StartDate = day, PlannedEndDate = day, ActualEndDate = day };

            Assert.AreEqual(RentalContractStatus.Active, RentalContractStatusResolver.Resolve(contract, day));
            Assert.AreEqual(RentalContractStatus.Closed, RentalContractStatusResolver.Resolve(contract, day.AddDays(1)));
        }
    }
}

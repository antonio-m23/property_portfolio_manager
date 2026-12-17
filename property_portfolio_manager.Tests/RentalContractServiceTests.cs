using Microsoft.Data.Sqlite;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using property_portfolio_manager.Data.Repositories;
using property_portfolio_manager.Models;
using property_portfolio_manager.Services;
using static property_portfolio_manager.Tests.RentalContractTestData;

namespace property_portfolio_manager.Tests
{
    [TestClass]
    public sealed class RentalContractServiceTests
    {
        [TestMethod]
        public void Create_ValidContract_PersistsAndReturnsId()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);

            // Act
            long id = service.Create(contract);

            // Assert
            Assert.IsTrue(id > 0);
            var saved = service.GetById(id);
            Assert.IsNotNull(saved);
            Assert.AreEqual(contract.TenantName, saved.TenantName);
            Assert.IsNull(saved.ActualEndDate);
        }

        [TestMethod]
        public void Create_InvalidContract_ReportsErrorsBeforeDatabaseAccess()
        {
            // Arrange
            var repository = new RentalContractRepository(
                () => throw new InvalidOperationException("Unexpected database access."));
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(1);
            contract.Id = 1;
            contract.TenantName = " ";
            contract.DueDay = 32;

            // Act
            var error = Assert.ThrowsExactly<RentalContractValidationException>(
                () => service.Create(contract));

            // Assert
            Assert.HasCount(2, error.Errors);
            Assert.Contains("Tenant name is required.", error.Errors);
            Assert.Contains("Rent due day must be between 1 and 31.", error.Errors);
        }

        [TestMethod]
        public void Update_InvalidContract_ReportsErrorsBeforeDatabaseAccess()
        {
            // Arrange
            var repository = new RentalContractRepository(
                () => throw new InvalidOperationException("Unexpected database access."));
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(1);
            contract.Id = 1;
            contract.TenantName = " ";
            contract.DueDay = 32;

            // Act
            var error = Assert.ThrowsExactly<RentalContractValidationException>(
                () => service.Update(contract));

            // Assert
            Assert.HasCount(2, error.Errors);
            Assert.Contains("Tenant name is required.", error.Errors);
            Assert.Contains("Rent due day must be between 1 and 31.", error.Errors);
        }

        [TestMethod]
        public void GetByPropertyId_ReturnsOnlyMatchingContracts()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);
            service.Create(CreateValidContract(otherPropertyId));

            // Act
            var results = service.GetByPropertyId(propertyId);

            // Assert
            Assert.HasCount(2, service.GetAll());
            Assert.HasCount(1, results);
            Assert.AreEqual(contract.Id, results[0].Id);
        }

        [TestMethod]
        public void Update_ValidContract_PersistsChanges()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);
            contract.MonthlyRentCents = 108055;

            // Act
            bool updated = service.Update(contract);

            // Assert
            Assert.IsTrue(updated);
            Assert.AreEqual(108055L, service.GetById(contract.Id)?.MonthlyRentCents);
        }

        [TestMethod]
        [DataRow(2, 29)]
        [DataRow(6, 30)]
        [DataRow(12, 31)]
        public void Close_ValidDate_PreservesPlannedEndAndTerms(int month, int day)
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);
            var expectedEndDate = new DateOnly(2028, month, day);

            // Act
            bool result = service.Close(contract.Id, expectedEndDate);

            // Assert
            Assert.IsTrue(result);
            var saved = service.GetById(contract.Id);
            Assert.IsNotNull(saved);
            Assert.AreEqual(expectedEndDate, saved.ActualEndDate);
            Assert.AreEqual(contract.PlannedEndDate, saved.PlannedEndDate);
            Assert.AreEqual(contract.StartDate, saved.StartDate);
            Assert.AreEqual(contract.MonthlyRentCents, saved.MonthlyRentCents);
            Assert.AreEqual(contract.PropertyId, saved.PropertyId);
            Assert.AreEqual(contract.TenantName, saved.TenantName);
            Assert.AreEqual(contract.DueDay, saved.DueDay);
        }

        [TestMethod]
        [DataRow(0, 0, 0)]
        [DataRow(2028, 2, 28)]
        [DataRow(2029, 1, 1)]
        public void Close_InvalidDate_LeavesContractOpen(int year, int month, int day)
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);
            DateOnly invalid = year == 0 ? default : new DateOnly(year, month, day);

            // Act
            Assert.ThrowsExactly<RentalContractValidationException>(
                () => service.Close(contract.Id, invalid));

            // Assert
            var saved = service.GetById(contract.Id);
            Assert.IsNotNull(saved);
            Assert.IsNull(saved.ActualEndDate);
        }

        [TestMethod]
        public void Close_SameDateTwice_Succeeds()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);
            var endDate = new DateOnly(2028, 6, 30);
            service.Close(contract.Id, endDate);

            // Act
            bool result = service.Close(contract.Id, endDate);

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(endDate, service.GetById(contract.Id)?.ActualEndDate);
        }

        [TestMethod]
        public void Close_DifferentDate_PreservesRecordedEnd()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);
            var endDate = new DateOnly(2028, 6, 30);
            service.Close(contract.Id, endDate);

            // Act
            Assert.ThrowsExactly<InvalidOperationException>(
                () => service.Close(contract.Id, endDate.AddDays(1)));

            // Assert
            Assert.AreEqual(endDate, service.GetById(contract.Id)?.ActualEndDate);
        }

        [TestMethod]
        public void Update_StaleContract_CannotUndoClosure()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);
            var endDate = new DateOnly(2028, 6, 30);
            service.Close(contract.Id, endDate);
            contract.TenantName = "Stale edit";

            // Act
            Assert.ThrowsExactly<InvalidOperationException>(() => service.Update(contract));

            // Assert
            var saved = service.GetById(contract.Id);
            Assert.IsNotNull(saved);
            Assert.AreEqual(endDate, saved.ActualEndDate);
            Assert.AreNotEqual(contract.TenantName, saved.TenantName);
        }

        [TestMethod]
        public void Update_ClosedContract_PreservesActualEnd()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);
            var endDate = new DateOnly(2028, 6, 30);
            service.Close(contract.Id, endDate);
            contract.ActualEndDate = endDate;
            contract.TenantName = "Corrected name";

            // Act
            bool updated = service.Update(contract);

            // Assert
            Assert.IsTrue(updated);
            Assert.AreEqual(endDate, service.GetById(contract.Id)?.ActualEndDate);
            Assert.AreEqual(contract.TenantName, service.GetById(contract.Id)?.TenantName);
        }

        [TestMethod]
        public void Delete_IsolatedContract_RemovesRecord()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);

            // Act
            bool deleted = service.Delete(contract.Id);

            // Assert
            Assert.IsTrue(deleted);
            Assert.IsNull(service.GetById(contract.Id));
        }

        [TestMethod]
        public void MissingContract_ReturnsNullOrFalse()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var missing = CreateValidContract(propertyId);
            missing.Id = 1;

            // Act
            var result = service.GetById(missing.Id);
            bool updated = service.Update(missing);
            bool closed = service.Close(missing.Id, missing.StartDate);
            bool deleted = service.Delete(missing.Id);

            // Assert
            Assert.IsNull(result);
            Assert.IsFalse(updated);
            Assert.IsFalse(closed);
            Assert.IsFalse(deleted);
            Assert.IsEmpty(service.GetAll());
        }

        [TestMethod]
        public void Create_UnknownProperty_PropagatesForeignKeyViolation()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out _, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(long.MaxValue);

            // Act
            var error = Assert.ThrowsExactly<SqliteException>(() => service.Create(contract));

            // Assert
            Assert.AreEqual(787, error.SqliteExtendedErrorCode);
            Assert.IsEmpty(service.GetAll());
        }

        [TestMethod]
        public void Close_LinkedPayment_PreservesPaymentAndBlocksDeletion()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            var service = new RentalContractService(repository);
            var contract = CreateValidContract(propertyId);
            contract.Id = service.Create(contract);
            using var command = keeper.CreateCommand();
            command.CommandText = """
                INSERT INTO RentPayments (
                    ContractId, ReferenceYear, ReferenceMonth, AmountDueCents, DueDate
                )
                VALUES ($id, 2028, 3, 95025, '2028-03-31');
                """;
            command.Parameters.AddWithValue("$id", contract.Id);
            command.ExecuteNonQuery();

            // Act
            bool closed = service.Close(contract.Id, new DateOnly(2028, 6, 30));
            var error = Assert.ThrowsExactly<SqliteException>(() => service.Delete(contract.Id));

            // Assert
            Assert.IsTrue(closed);
            Assert.AreEqual(19, error.SqliteErrorCode);
            Assert.IsNotNull(service.GetById(contract.Id));
            command.CommandText = "SELECT AmountDueCents FROM RentPayments WHERE ContractId = $id;";
            Assert.AreEqual(95025L, command.ExecuteScalar());
        }

        [TestMethod]
        public void GetById_MissingTable_PropagatesDatabaseError()
        {
            // Arrange
            var repository = new RentalContractRepository(
                () => new SqliteConnection("Data Source=:memory:;Pooling=False"));
            var service = new RentalContractService(repository);

            // Act
            var error = Assert.ThrowsExactly<SqliteException>(() => service.GetById(1));

            // Assert
            Assert.AreEqual(1, error.SqliteErrorCode);
        }
    }
}

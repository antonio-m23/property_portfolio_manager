using Microsoft.Data.Sqlite;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using property_portfolio_manager.Data;
using property_portfolio_manager.Data.Repositories;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Tests
{
    [TestClass]
    public sealed class RentalContractRepositoryTests
    {
        [TestMethod]
        public void Insert_ValidContract_PersistsSqlValuesAndReturnsId()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            RentalContract contract = CreateValidContract(propertyId);

            // Act
            long id = repository.Insert(contract);

            // Assert
            Assert.IsTrue(id > 0);
            using var command = keeper.CreateCommand();
            command.CommandText = """
                SELECT PropertyId, TenantName, StartDate, PlannedEndDate,
                       ActualEndDate, MonthlyRentCents, DueDay
                FROM RentalContracts WHERE Id = $id;
                """;
            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();
            Assert.IsTrue(reader.Read());
            Assert.AreEqual(propertyId, reader.GetInt64(0));
            Assert.AreEqual("D'Angelo", reader.GetString(1));
            Assert.AreEqual("2028-02-29", reader.GetString(2));
            Assert.AreEqual("2028-12-31", reader.GetString(3));
            Assert.IsTrue(reader.IsDBNull(4));
            Assert.AreEqual(95025L, reader.GetInt64(5));
            Assert.AreEqual(31, reader.GetInt32(6));
        }

        [TestMethod]
        public void GetById_ExistingContract_ReturnsAllFields()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            RentalContract contract = CreateValidContract(propertyId);
            contract.MonthlyRentCents = 3000000001L;
            contract.ActualEndDate = new DateOnly(2028, 9, 15);
            contract.Id = repository.Insert(contract);
            repository.Insert(CreateValidContract(otherPropertyId));

            // Act
            RentalContract? result = repository.GetById(contract.Id);

            // Assert
            AssertContractEquals(contract, result);
        }

        [TestMethod]
        public void GetById_MissingContract_ReturnsNull()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);

            // Act
            var result = repository.GetById(long.MaxValue);

            // Assert
            Assert.IsNull(result);
        }

        [TestMethod]
        public void GetAll_EmptyDatabase_ReturnsEmptyList()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out _, out _);

            // Act
            var results = repository.GetAll();

            // Assert
            Assert.IsEmpty(results);
        }

        [TestMethod]
        public void GetAll_MultipleProperties_ReturnsDescendingIds()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);
            RentalContract other = CreateValidContract(otherPropertyId);
            other.Id = repository.Insert(other);

            // Act
            var results = repository.GetAll();

            // Assert
            Assert.HasCount(2, results);
            AssertContractEquals(other, results[0]);
            AssertContractEquals(contract, results[1]);
        }

        [TestMethod]
        public void GetByPropertyId_MultipleContracts_ReturnsOnlyMatchingHistory()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);
            RentalContract other = CreateValidContract(otherPropertyId);
            other.Id = repository.Insert(other);
            RentalContract next = CreateValidContract(propertyId);
            next.StartDate = new DateOnly(2029, 1, 1);
            next.PlannedEndDate = new DateOnly(2029, 12, 31);
            next.Id = repository.Insert(next);

            // Act
            var results = repository.GetByPropertyId(propertyId);

            // Assert
            Assert.HasCount(2, results);
            AssertContractEquals(next, results[0]);
            AssertContractEquals(contract, results[1]);
        }

        [TestMethod]
        public void GetByPropertyId_NoMatchingContracts_ReturnsEmptyList()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);

            // Act
            var results = repository.GetByPropertyId(otherPropertyId);

            // Assert
            Assert.IsEmpty(results);
        }

        [TestMethod]
        public void Update_ExistingContract_ChangesOnlySelectedRecord()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);
            RentalContract other = CreateValidContract(otherPropertyId);
            other.Id = repository.Insert(other);
            contract.PropertyId = otherPropertyId;
            contract.TenantName = "Test Tenant";
            contract.StartDate = new DateOnly(2029, 1, 1);
            contract.PlannedEndDate = new DateOnly(2030, 12, 31);
            contract.ActualEndDate = new DateOnly(2030, 6, 30);
            contract.MonthlyRentCents = 123456;
            contract.DueDay = 1;

            // Act
            bool updated = repository.Update(contract);

            // Assert
            Assert.IsTrue(updated);
            AssertContractEquals(contract, repository.GetById(contract.Id));
            AssertContractEquals(other, repository.GetById(other.Id));
            Assert.IsEmpty(repository.GetByPropertyId(propertyId));
        }

        [TestMethod]
        public void Update_NullActualEndDate_ClearsStoredDate()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            RentalContract contract = CreateValidContract(propertyId);
            contract.ActualEndDate = contract.StartDate;
            contract.Id = repository.Insert(contract);
            contract.ActualEndDate = null;

            // Act
            bool updated = repository.Update(contract);

            // Assert
            Assert.IsTrue(updated);
            AssertContractEquals(contract, repository.GetById(contract.Id));
        }

        [TestMethod]
        public void Update_MissingContract_ReturnsFalse()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);
            RentalContract missing = CreateValidContract(propertyId);
            missing.Id = long.MaxValue;
            missing.TenantName = "Missing";

            // Act
            bool updated = repository.Update(missing);

            // Assert
            Assert.IsFalse(updated);
            AssertContractEquals(contract, repository.GetById(contract.Id));
        }

        [TestMethod]
        public void Delete_ExistingContract_RemovesOnlySelectedRecord()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);
            RentalContract other = CreateValidContract(otherPropertyId);
            other.Id = repository.Insert(other);

            // Act
            bool deleted = repository.Delete(contract.Id);

            // Assert
            Assert.IsTrue(deleted);
            Assert.IsNull(repository.GetById(contract.Id));
            AssertContractEquals(other, repository.GetById(other.Id));
        }

        [TestMethod]
        public void Delete_MissingContract_ReturnsFalse()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);

            // Act
            bool deleted = repository.Delete(long.MaxValue);

            // Assert
            Assert.IsFalse(deleted);
            AssertContractEquals(contract, repository.GetById(contract.Id));
        }

        [TestMethod]
        public void Delete_LinkedPayment_PreservesContractAndPayment()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out _);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);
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
            var error = Assert.ThrowsExactly<SqliteException>(
                () => repository.Delete(contract.Id));

            // Assert
            Assert.AreEqual(19, error.SqliteErrorCode);
            StringAssert.Contains(error.Message, "FOREIGN KEY");
            AssertContractEquals(contract, repository.GetById(contract.Id));
            command.CommandText = "SELECT COUNT(*) FROM RentPayments WHERE ContractId = $id;";
            Assert.AreEqual(1L, command.ExecuteScalar());
        }

        [TestMethod]
        public void InsertAndUpdate_UnknownProperty_PreserveOriginalData()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);
            RentalContract invalid = CreateValidContract(otherPropertyId);
            invalid.Id = contract.Id;
            invalid.PropertyId = long.MaxValue;

            // Act
            var insertError = Assert.ThrowsExactly<SqliteException>(
                () => repository.Insert(invalid));
            var updateError = Assert.ThrowsExactly<SqliteException>(
                () => repository.Update(invalid));

            // Assert
            const int expectedCode = 787; // SQLITE_CONSTRAINT_FOREIGNKEY
            Assert.AreEqual(expectedCode, insertError.SqliteExtendedErrorCode);
            Assert.AreEqual(expectedCode, updateError.SqliteExtendedErrorCode);
            var results = repository.GetAll();
            Assert.HasCount(1, results);
            AssertContractEquals(contract, results[0]);
        }

        [TestMethod]
        public void InsertAndUpdate_InvalidRent_PreserveOriginalData()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            RentalContract contract = CreateValidContract(propertyId);
            contract.Id = repository.Insert(contract);
            RentalContract invalid = CreateValidContract(otherPropertyId);
            invalid.Id = contract.Id;
            invalid.MonthlyRentCents = 0;

            // Act
            var insertError = Assert.ThrowsExactly<SqliteException>(
                () => repository.Insert(invalid));
            var updateError = Assert.ThrowsExactly<SqliteException>(
                () => repository.Update(invalid));

            // Assert
            const int expectedCode = 275; // SQLITE_CONSTRAINT_CHECK
            Assert.AreEqual(expectedCode, insertError.SqliteExtendedErrorCode);
            Assert.AreEqual(expectedCode, updateError.SqliteExtendedErrorCode);
            var results = repository.GetAll();
            Assert.HasCount(1, results);
            AssertContractEquals(contract, results[0]);
        }

        private static SqliteConnection CreateContractDatabase(
            out RentalContractRepository repository, out long propertyId, out long otherPropertyId)
        {
            var keeper = PropertyTestData.CreateTestDatabase(out var properties);
            try
            {
                using var setup = keeper.CreateCommand();
                setup.CommandText = string.Join(Environment.NewLine,
                    DatabaseSchema.CreateRentalContractsTable,
                    DatabaseSchema.CreateRentPaymentsTable,
                    DatabaseSchema.CreatePropertySalesTable,
                    DatabaseSchema.CreateContractOverlapTriggers,
                    DatabaseSchema.CreateSaleIntegrityTriggers);
                setup.ExecuteNonQuery();

                propertyId = properties.Insert(PropertyTestData.CreateValidProperty());
                otherPropertyId = properties.Insert(PropertyTestData.CreateValidProperty());

                string connectionString = keeper.ConnectionString;
                repository = new RentalContractRepository(
                    () => new SqliteConnection(connectionString));

                return keeper;
            }
            catch
            {
                keeper.Dispose();
                throw;
            }
        }

        private static RentalContract CreateValidContract(long propertyId)
        {
            return new RentalContract
            {
                PropertyId = propertyId,
                TenantName = "D'Angelo",
                StartDate = new DateOnly(2028, 2, 29),
                PlannedEndDate = new DateOnly(2028, 12, 31),
                MonthlyRentCents = 95025,
                DueDay = 31
            };
        }

        private static void AssertContractEquals(RentalContract expected, RentalContract? actual)
        {
            Assert.IsNotNull(actual);
            Assert.AreEqual(expected.Id, actual.Id);
            Assert.AreEqual(expected.PropertyId, actual.PropertyId);
            Assert.AreEqual(expected.TenantName, actual.TenantName);
            Assert.AreEqual(expected.StartDate, actual.StartDate);
            Assert.AreEqual(expected.PlannedEndDate, actual.PlannedEndDate);
            Assert.AreEqual(expected.ActualEndDate, actual.ActualEndDate);
            Assert.AreEqual(expected.MonthlyRentCents, actual.MonthlyRentCents);
            Assert.AreEqual(expected.DueDay, actual.DueDay);
        }
    }
}

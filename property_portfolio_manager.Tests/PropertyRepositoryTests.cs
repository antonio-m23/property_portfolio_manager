
using Microsoft.Data.Sqlite;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using property_portfolio_manager.Data;
using property_portfolio_manager.Data.Repositories;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Tests
{
    [TestClass]
    public sealed class PropertyRepositoryTests
    {
        [TestMethod]
        public void Insert_ValidProperty_PersistsRecordAndReturnsId()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property property = CreateValidProperty();

            // Act
            long id = repository.Insert(property);

            // Assert
            Assert.IsTrue(id > 0);

            using var command = keeper.CreateCommand();

            command.CommandText = """
                SELECT Address, City, PurchasePriceCents, PurchaseDate
                FROM Properties
                WHERE Id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();

            Assert.IsTrue(reader.Read());
            Assert.AreEqual("Via Roma 10", reader.GetString(0));
            Assert.AreEqual("Torino", reader.GetString(1));
            Assert.AreEqual(18550075L, reader.GetInt64(2));
            Assert.AreEqual("2026-01-15", reader.GetString(3));
            Assert.IsFalse(reader.Read());
        }

        [TestMethod]
        public void Insert_NullArea_PersistsDatabaseNull()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property property = CreateValidProperty();
            property.AreaSqm = null;

            // Act
            long id = repository.Insert(property);

            // Assert
            using var command = keeper.CreateCommand();
            command.CommandText = "SELECT AreaSqm FROM Properties WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();
            Assert.IsTrue(reader.Read());
            Assert.IsTrue(reader.IsDBNull(0));
        }

        [TestMethod]
        public void GetById_ExistingProperty_ReturnsAllFields()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property property = CreateValidProperty();
            property.Address = "Via dell'Olmo 1";
            property.PurchasePriceCents = long.MaxValue;
            property.AcquisitionCostsCents = 0;
            property.PurchaseDate = new DateOnly(2024, 2, 29);
            property.Id = repository.Insert(property);
            repository.Insert(CreateValidProperty());

            // Act
            Property? result = repository.GetById(property.Id);

            // Assert
            AssertPropertyEquals(property, result);
        }

        [TestMethod]
        public void GetById_MissingProperty_ReturnsNull()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            repository.Insert(CreateValidProperty());

            // Act
            Property? result = repository.GetById(long.MaxValue);

            // Assert
            Assert.IsNull(result);
        }

        [TestMethod]
        public void GetAll_EmptyDatabase_ReturnsEmptyList()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);

            // Act
            var results = repository.GetAll();

            // Assert
            Assert.IsEmpty(results);
        }

        [TestMethod]
        public void GetAll_MultipleProperties_ReturnsDescendingIds()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property first = CreateValidProperty();
            first.Id = repository.Insert(first);

            Property second = CreateValidProperty();
            second.AreaSqm = null;
            second.PropertyType = PropertyType.Garage;
            second.Id = repository.Insert(second);

            // Act
            var results = repository.GetAll();

            // Assert
            Assert.HasCount(2, results);
            AssertPropertyEquals(second, results[0]);
            AssertPropertyEquals(first, results[1]);
        }

        [TestMethod]
        public void Update_ExistingProperty_ChangesOnlySelectedRecord()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property property = CreateValidProperty();
            property.Id = repository.Insert(property);
            Property other = CreateValidProperty();
            other.Id = repository.Insert(other);

            property.PropertyType = PropertyType.Commercial;
            property.Address = "Via Po 8";
            property.City = "Milano";
            property.AreaSqm = 120.75;
            property.PurchaseDate = new DateOnly(2025, 12, 31);
            property.PurchasePriceCents = 30000001;
            property.AcquisitionCostsCents = 900001;
            property.ExpectedMonthlyRentCents = 150050;

            // Act
            bool updated = repository.Update(property);

            // Assert
            Assert.IsTrue(updated);
            AssertPropertyEquals(property, repository.GetById(property.Id));
            AssertPropertyEquals(other, repository.GetById(other.Id));
        }

        [TestMethod]
        public void Update_NullArea_ClearsExistingArea()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property property = CreateValidProperty();
            property.Id = repository.Insert(property);
            property.AreaSqm = null;

            // Act
            bool updated = repository.Update(property);

            // Assert
            Assert.IsTrue(updated);
            AssertPropertyEquals(property, repository.GetById(property.Id));
        }

        [TestMethod]
        public void Update_MissingProperty_ReturnsFalse()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property property = CreateValidProperty();
            property.Id = repository.Insert(property);
            Property missing = CreateValidProperty();
            missing.Id = long.MaxValue;
            missing.City = "Roma";

            // Act
            bool updated = repository.Update(missing);

            // Assert
            Assert.IsFalse(updated);
            AssertPropertyEquals(property, repository.GetById(property.Id));
        }

        [TestMethod]
        public void Delete_ExistingProperty_RemovesOnlySelectedRecord()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property property = CreateValidProperty();
            property.Id = repository.Insert(property);
            long id = repository.Insert(CreateValidProperty());

            // Act
            bool deleted = repository.Delete(id);

            // Assert
            Assert.IsTrue(deleted);
            Assert.IsNull(repository.GetById(id));
            AssertPropertyEquals(property, repository.GetById(property.Id));
        }

        [TestMethod]
        public void Delete_MissingProperty_ReturnsFalse()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property property = CreateValidProperty();
            property.Id = repository.Insert(property);

            // Act
            bool deleted = repository.Delete(long.MaxValue);

            // Assert
            Assert.IsFalse(deleted);
            AssertPropertyEquals(property, repository.GetById(property.Id));
        }

        [TestMethod]
        public void Delete_PropertyWithRentalContract_RejectsDeletionAndPreservesBothRecords()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property property = CreateValidProperty();
            property.Id = repository.Insert(property);
            using var command = keeper.CreateCommand();
            command.CommandText = DatabaseSchema.CreateRentalContractsTable;
            command.ExecuteNonQuery();

            command.CommandText = """
                INSERT INTO RentalContracts (
                    PropertyId, TenantName, StartDate, PlannedEndDate, MonthlyRentCents, DueDay
                )
                VALUES ($id, 'Test', '2026-02-01', '2027-01-31', 95000, 5);
                """;
            command.Parameters.AddWithValue("$id", property.Id);
            command.ExecuteNonQuery();

            // Act
            var exception = Assert.ThrowsExactly<SqliteException>(
                () => repository.Delete(property.Id));

            // Assert
            Assert.AreEqual(19, exception.SqliteErrorCode);
            StringAssert.Contains(exception.Message, "FOREIGN KEY");
            AssertPropertyEquals(property, repository.GetById(property.Id));

            command.CommandText = "SELECT COUNT(*) FROM RentalContracts WHERE PropertyId = $id;";
            Assert.AreEqual(1L, command.ExecuteScalar());
        }

        [TestMethod]
        [DataRow(nameof(Property.PropertyType))]
        [DataRow(nameof(Property.Address))]
        [DataRow(nameof(Property.City))]
        [DataRow(nameof(Property.AreaSqm))]
        [DataRow(nameof(Property.PurchasePriceCents))]
        [DataRow(nameof(Property.AcquisitionCostsCents))]
        [DataRow(nameof(Property.ExpectedMonthlyRentCents))]
        public void InsertAndUpdate_CheckViolation_PreserveOriginalData(string field)
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            Property original = CreateValidProperty();
            original.Id = repository.Insert(original);

            // Exercise SQLite constraints directly, without running PropertyValidator.
            Property invalid = CreateValidProperty();
            invalid.Id = original.Id;
            switch (field)
            {
                case nameof(Property.PropertyType):
                    invalid.PropertyType = (PropertyType)99;
                    break;
                case nameof(Property.Address):
                    invalid.Address = "";
                    break;
                case nameof(Property.City):
                    invalid.City = "   ";
                    break;
                case nameof(Property.AreaSqm):
                    invalid.AreaSqm = 0;
                    break;
                case nameof(Property.PurchasePriceCents):
                    invalid.PurchasePriceCents = -1;
                    break;
                case nameof(Property.AcquisitionCostsCents):
                    invalid.AcquisitionCostsCents = -1;
                    break;
                case nameof(Property.ExpectedMonthlyRentCents):
                    invalid.ExpectedMonthlyRentCents = -1;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(field));
            }

            // Act
            var insertError = Assert.ThrowsExactly<SqliteException>(
                () => repository.Insert(invalid));
            var updateError = Assert.ThrowsExactly<SqliteException>(
                () => repository.Update(invalid));

            // Assert
            const int sqliteConstraintCheck = 275;
            Assert.AreEqual(sqliteConstraintCheck, insertError.SqliteExtendedErrorCode);
            Assert.AreEqual(sqliteConstraintCheck, updateError.SqliteExtendedErrorCode);

            var results = repository.GetAll();
            Assert.HasCount(1, results);
            AssertPropertyEquals(original, results[0]);
        }

        private static void AssertPropertyEquals(Property expected, Property? actual)
        {
            Assert.IsNotNull(actual);
            Assert.AreEqual(expected.Id, actual.Id);
            Assert.AreEqual(expected.PropertyType, actual.PropertyType);
            Assert.AreEqual(expected.Address, actual.Address);
            Assert.AreEqual(expected.City, actual.City);
            Assert.AreEqual(expected.AreaSqm, actual.AreaSqm);
            Assert.AreEqual(expected.PurchaseDate, actual.PurchaseDate);
            Assert.AreEqual(expected.PurchasePriceCents, actual.PurchasePriceCents);
            Assert.AreEqual(expected.AcquisitionCostsCents, actual.AcquisitionCostsCents);
            Assert.AreEqual(expected.ExpectedMonthlyRentCents, actual.ExpectedMonthlyRentCents);
        }

        private static SqliteConnection CreateTestDatabase(out PropertyRepository repository)
        {
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = $"PropertyTests_{Guid.NewGuid():N}",
                Mode = SqliteOpenMode.Memory,
                Cache = SqliteCacheMode.Shared,
                ForeignKeys = true,
                Pooling = false
            }.ToString();

            // Keep the shared in-memory database alive across repository calls.
            var keeper = new SqliteConnection(connectionString);
            try
            {
                keeper.Open();

                using var setup = keeper.CreateCommand();
                setup.CommandText = DatabaseSchema.CreatePropertiesTable;
                setup.ExecuteNonQuery();

                repository = new PropertyRepository(
                    () => new SqliteConnection(connectionString));

                return keeper;
            }
            catch
            {
                keeper.Dispose();
                throw;
            }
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

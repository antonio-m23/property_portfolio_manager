using Microsoft.Data.Sqlite;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using property_portfolio_manager.Data.Repositories;
using property_portfolio_manager.Models;
using property_portfolio_manager.Services;
using static property_portfolio_manager.Tests.PropertyTestData;

namespace property_portfolio_manager.Tests
{
    [TestClass]
    public sealed class PropertyServiceTests
    {
        [TestMethod]
        public void Create_ValidProperty_ReturnsIdAndPersistsProperty()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            var service = new PropertyService(repository);
            Property property = CreateValidProperty();
            property.AreaSqm = null;

            // Act
            long id = service.Create(property);

            // Assert
            Assert.IsTrue(id > 0);
            Property? saved = service.GetById(id);
            Assert.IsNotNull(saved);
            Assert.AreEqual(property.Address, saved.Address);
            Assert.IsNull(saved.AreaSqm);
        }

        [TestMethod]
        public void Create_InvalidProperty_ReportsAllErrorsBeforeOpeningConnection()
        {
            // Arrange
            var repository = new PropertyRepository(
                () => throw new InvalidOperationException("Unexpected database access."));
            var service = new PropertyService(repository);
            Property property = CreateValidProperty();
            property.City = " ";
            property.PurchaseDate = default;

            // Act
            var exception = Assert.ThrowsExactly<PropertyValidationException>(
                () => service.Create(property));

            // Assert
            Assert.HasCount(2, exception.Errors);
            Assert.Contains("Property city is required.", exception.Errors);
            Assert.Contains("Purchase date is required.", exception.Errors);
        }

        [TestMethod]
        public void Update_InvalidProperty_ReportsAllErrorsBeforeOpeningConnection()
        {
            // Arrange
            var repository = new PropertyRepository(
                () => throw new InvalidOperationException("Unexpected database access."));
            var service = new PropertyService(repository);
            Property property = CreateValidProperty();
            property.Id = 1;
            property.City = " ";
            property.PurchaseDate = default;

            // Act
            var exception = Assert.ThrowsExactly<PropertyValidationException>(
                () => service.Update(property));

            // Assert
            Assert.HasCount(2, exception.Errors);
            Assert.Contains("Property city is required.", exception.Errors);
            Assert.Contains("Purchase date is required.", exception.Errors);
        }

        [TestMethod]
        public void GetById_MissingProperty_ReturnsNull()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            var service = new PropertyService(repository);

            // Act
            Property? result = service.GetById(1);

            // Assert
            Assert.IsNull(result);
        }

        [TestMethod]
        public void GetAll_MultipleProperties_ReturnsNewestFirst()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            var service = new PropertyService(repository);
            long first = service.Create(CreateValidProperty());
            long second = service.Create(CreateValidProperty());

            // Act
            var properties = service.GetAll();

            // Assert
            Assert.HasCount(2, properties);
            Assert.AreEqual(second, properties[0].Id);
            Assert.AreEqual(first, properties[1].Id);
        }

        [TestMethod]
        public void Update_ExistingProperty_PersistsChanges()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            var service = new PropertyService(repository);
            Property property = CreateValidProperty();
            property.Id = service.Create(property);
            property.City = "Milano";

            // Act
            bool updated = service.Update(property);

            // Assert
            Assert.IsTrue(updated);
            Assert.AreEqual("Milano", service.GetById(property.Id)?.City);
        }

        [TestMethod]
        public void Update_InvalidProperty_LeavesStoredValuesUnchanged()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            var service = new PropertyService(repository);
            Property property = CreateValidProperty();
            property.Id = service.Create(property);
            DateOnly originalDate = property.PurchaseDate;
            property.PurchaseDate = default;

            // Act
            Assert.ThrowsExactly<PropertyValidationException>(
                () => service.Update(property));

            // Assert
            Property? saved = service.GetById(property.Id);
            Assert.IsNotNull(saved);
            Assert.AreEqual(originalDate, saved.PurchaseDate);
        }

        [TestMethod]
        public void Update_MissingProperty_ReturnsFalse()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            var service = new PropertyService(repository);
            Property property = CreateValidProperty();
            property.Id = 1;

            // Act
            bool updated = service.Update(property);

            // Assert
            Assert.IsFalse(updated);
            Assert.IsEmpty(service.GetAll());
        }

        [TestMethod]
        public void Delete_ExistingProperty_RemovesRecord()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            var service = new PropertyService(repository);
            Property property = CreateValidProperty();
            property.Id = service.Create(property);

            // Act
            bool deleted = service.Delete(property.Id);

            // Assert
            Assert.IsTrue(deleted);
            Assert.IsNull(service.GetById(property.Id));
        }

        [TestMethod]
        public void Delete_MissingProperty_ReturnsFalse()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            var service = new PropertyService(repository);

            // Act
            bool deleted = service.Delete(1);

            // Assert
            Assert.IsFalse(deleted);
        }

        [TestMethod]
        public void Delete_LinkedProperty_PropagatesConstraintAndPreservesProperty()
        {
            // Arrange
            using var keeper = CreateTestDatabase(out var repository);
            var service = new PropertyService(repository);
            Property property = CreateValidProperty();
            property.Id = service.Create(property);
            AddRentalContract(keeper, property.Id);

            // Act
            var exception = Assert.ThrowsExactly<SqliteException>(
                () => service.Delete(property.Id));

            // Assert
            const int sqliteConstraint = 19;
            Assert.AreEqual(sqliteConstraint, exception.SqliteErrorCode);
            StringAssert.Contains(exception.Message, "FOREIGN KEY");
            Assert.IsNotNull(service.GetById(property.Id));
        }

        [TestMethod]
        public void GetById_MissingTable_PropagatesDatabaseError()
        {
            // Arrange
            // An empty database simulates a schema error, distinct from a missing row.
            var repository = new PropertyRepository(
                () => new SqliteConnection("Data Source=:memory:;Pooling=False"));
            var service = new PropertyService(repository);

            // Act
            var exception = Assert.ThrowsExactly<SqliteException>(
                () => service.GetById(1));

            // Assert
            const int sqliteError = 1;
            Assert.AreEqual(sqliteError, exception.SqliteErrorCode);
        }
    }
}

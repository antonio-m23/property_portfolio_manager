using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using property_portfolio_manager.Models;
using static property_portfolio_manager.Tests.RentalContractTestData;

namespace property_portfolio_manager.Tests
{
    [TestClass]
    public sealed class RentalContractTriggerTests
    {
        private const string Overlap = "Rental contracts cannot overlap";
        private const string SaleConflict = "Cannot sell a property with active or future contracts";
        private const string ContractConflict = "Rental contract conflicts with property sale";

        // Day numbers keep the inclusive boundaries visible in each test case.
        private static DateOnly Day(int day) => new DateOnly(2028, 6, day);

        [TestMethod]
        [DataRow(1, 10)]   // Ends on the existing start date.
        [DataRow(5, 15)]
        [DataRow(10, 20)]
        [DataRow(12, 18)]  // Contained in the existing contract.
        [DataRow(15, 15)]
        [DataRow(1, 30)]   // Contains the existing contract.
        [DataRow(15, 25)]
        [DataRow(20, 30)]  // Starts on the existing end date.
        public void Insert_OverlappingContract_RejectsWrite(int start, int end)
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            repository.Insert(Contract(propertyId, 10, 20));
            var candidate = Contract(propertyId, start, end);

            // Act and assert
            AssertRejected(keeper, Overlap, () => repository.Insert(candidate));
        }

        [TestMethod]
        [DataRow(1, 9)]
        [DataRow(21, 30)]
        public void Insert_AdjacentContract_AllowsDisjointDates(int start, int end)
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            repository.Insert(Contract(propertyId, 10, 20));

            // Act
            long id = repository.Insert(Contract(propertyId, start, end));

            // Assert
            Assert.IsTrue(id > 0);
            Assert.HasCount(2, repository.GetByPropertyId(propertyId));
        }

        [TestMethod]
        [DataRow(10)]
        [DataRow(15)]
        [DataRow(20)]
        public void Update_MoveStartIntoExistingContract_RejectsEntireEdit(int start)
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            repository.Insert(Contract(propertyId, 10, 20));
            var next = Contract(propertyId, 21, 30);
            next.Id = repository.Insert(next);
            next.StartDate = Day(start);
            next.TenantName = "Unsaved change";

            // Act and assert
            AssertRejected(keeper, Overlap, () => repository.Update(next));
        }

        [TestMethod]
        public void Update_ExtendEndToNextStart_RejectsWrite()
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            var first = Contract(propertyId, 1, 9);
            first.Id = repository.Insert(first);
            repository.Insert(Contract(propertyId, 10, 20));
            first.PlannedEndDate = Day(10);

            // Act and assert
            AssertRejected(keeper, Overlap, () => repository.Update(first));
        }

        [TestMethod]
        public void Update_SameDatesOnDifferentProperties_AllowsSelfButRejectsConflictingMove()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            repository.Insert(Contract(propertyId, 10, 20));
            var other = Contract(otherPropertyId, 10, 20);
            other.Id = repository.Insert(other);

            // Act and assert
            other.PlannedEndDate = Day(21);
            Assert.IsTrue(repository.Update(other));
            Assert.AreEqual(Day(21), repository.GetById(other.Id)?.PlannedEndDate);

            other.PropertyId = propertyId;
            AssertRejected(keeper, Overlap, () => repository.Update(other));
        }

        [TestMethod]
        public void EarlyClosure_FreesNextDayButRejectsSameDayAndReopening()
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            var first = Contract(propertyId, 1, 30);
            first.Id = repository.Insert(first);

            // Act
            Assert.IsTrue(repository.TryClose(first.Id, Day(10)));

            // Assert
            AssertRejected(keeper, Overlap, () => repository.Insert(Contract(propertyId, 10, 20)));
            repository.Insert(Contract(propertyId, 11, 20));
            Assert.HasCount(2, repository.GetAll());

            // Exercise the database directly, bypassing the service's stale edit guard.
            AssertRejected(keeper, Overlap, () => repository.Update(first));
        }

        [TestMethod]
        public void Insert_EarlierContractWithActualEnd_UsesActualEndOfIncomingRecord()
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            repository.Insert(Contract(propertyId, 11, 20));
            var earlier = Contract(propertyId, 1, 30, 10);

            // Act
            earlier.Id = repository.Insert(earlier);

            // Assert
            Assert.AreEqual(Day(10), repository.GetById(earlier.Id)?.ActualEndDate);
            earlier.ActualEndDate = Day(11);
            AssertRejected(keeper, Overlap, () => repository.Update(earlier));
        }

        [TestMethod]
        [DataRow(5)]  // Future contract.
        [DataRow(10)]
        [DataRow(15)]
        [DataRow(20)]
        public void Sale_OnOrBeforeContractEnd_RejectsInsertAndUpdate(int saleDay)
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            repository.Insert(Contract(propertyId, 10, 20));

            // Act and assert
            AssertRejected(keeper, SaleConflict, () => InsertSale(keeper, propertyId, saleDay));
            InsertSale(keeper, propertyId, 21);
            AssertRejected(keeper, SaleConflict, () => UpdateSale(keeper, propertyId, propertyId, saleDay));
        }

        [TestMethod]
        public void Sale_EarlyClosure_AllowsDayAfterActualEndAndProtectsHistory()
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            repository.Insert(Contract(propertyId, 1, 30, 10));

            // Act and assert
            AssertRejected(keeper, SaleConflict, () => InsertSale(keeper, propertyId, 10));
            InsertSale(keeper, propertyId, 12);
            UpdateSale(keeper, propertyId, propertyId, 11);
            AssertRejected(keeper, SaleConflict, () => UpdateSale(keeper, propertyId, propertyId, 10));
        }

        [TestMethod]
        public void Sale_OtherProperty_AllowsSameDatesButRejectsConflictingMove()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            repository.Insert(Contract(propertyId, 1, 30));
            InsertSale(keeper, otherPropertyId, 15);

            // Act and assert
            AssertRejected(keeper, SaleConflict, () => UpdateSale(keeper, otherPropertyId, propertyId, 15));
        }

        [TestMethod]
        [DataRow(1, 15)]  // Last rental day equals the sale date.
        [DataRow(1, 30)]
        [DataRow(15, 15)]
        [DataRow(16, 30)]
        public void Contract_OnOrAfterSale_RejectsInsertAndUpdate(int start, int end)
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            InsertSale(keeper, propertyId, 15);
            var candidate = Contract(propertyId, start, end);

            // Act and assert
            AssertRejected(keeper, ContractConflict, () => repository.Insert(candidate));
            candidate.Id = repository.Insert(Contract(propertyId, 1, 14));
            AssertRejected(keeper, ContractConflict, () => repository.Update(candidate));
        }

        [TestMethod]
        public void Contract_EndsBeforeSale_AllowsHistoryButRejectsExtensionOrReopening()
        {
            // Arrange
            using var keeper = CreateContractDatabase(out var repository, out long propertyId, out _);
            InsertSale(keeper, propertyId, 15);
            var history = Contract(propertyId, 1, 30, 13);
            history.Id = repository.Insert(history);

            // Act and assert
            history.ActualEndDate = Day(14);
            Assert.IsTrue(repository.Update(history));
            Assert.AreEqual(Day(14), repository.GetById(history.Id)?.ActualEndDate);

            history.ActualEndDate = Day(15);
            AssertRejected(keeper, ContractConflict, () => repository.Update(history));
            history.ActualEndDate = null;
            AssertRejected(keeper, ContractConflict, () => repository.Update(history));
        }

        [TestMethod]
        public void Contract_OtherProperty_AllowsRentalButRejectsMoveToSoldProperty()
        {
            // Arrange
            using var keeper = CreateContractDatabase(
                out var repository, out long propertyId, out long otherPropertyId);
            InsertSale(keeper, propertyId, 10);
            var contract = Contract(otherPropertyId, 11, 30);
            contract.Id = repository.Insert(contract);
            contract.PropertyId = propertyId;

            // Act and assert
            AssertRejected(keeper, ContractConflict, () => repository.Update(contract));
        }

        private static RentalContract Contract(long propertyId, int start, int end, int? actualEnd = null)
        {
            var contract = CreateValidContract(propertyId);
            contract.StartDate = Day(start);
            contract.PlannedEndDate = Day(end);
            contract.ActualEndDate = actualEnd.HasValue ? Day(actualEnd.Value) : null;
            return contract;
        }

        private static void InsertSale(SqliteConnection keeper, long propertyId, int day)
        {
            using var command = keeper.CreateCommand();
            command.CommandText = """
                INSERT INTO PropertySales (PropertyId, SaleDate, SalePriceCents)
                VALUES ($propertyId, $date, 21000000);
                """;
            command.Parameters.AddWithValue("$propertyId", propertyId);
            command.Parameters.AddWithValue("$date", Day(day).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            Assert.AreEqual(1, command.ExecuteNonQuery());
        }

        private static void UpdateSale(SqliteConnection keeper, long oldPropertyId, long newPropertyId, int day)
        {
            using var command = keeper.CreateCommand();
            command.CommandText = """
                UPDATE PropertySales
                SET PropertyId = $newId, SaleDate = $date
                WHERE PropertyId = $oldId;
                """;
            command.Parameters.AddWithValue("$oldId", oldPropertyId);
            command.Parameters.AddWithValue("$newId", newPropertyId);
            command.Parameters.AddWithValue("$date", Day(day).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            Assert.AreEqual(1, command.ExecuteNonQuery());
        }

        private static void AssertRejected(SqliteConnection keeper, string message, Action write)
        {
            var before = ReadHistory(keeper);

            var error = Assert.ThrowsExactly<SqliteException>(write);

            const int sqliteConstraintTrigger = 1811;
            Assert.AreEqual(sqliteConstraintTrigger, error.SqliteExtendedErrorCode);
            StringAssert.Contains(error.Message, message);
            CollectionAssert.AreEqual(before, ReadHistory(keeper));

            using var command = keeper.CreateCommand();
            command.CommandText = "PRAGMA foreign_key_check;";
            using var reader = command.ExecuteReader();
            Assert.IsFalse(reader.Read());
        }

        private static List<object> ReadHistory(SqliteConnection keeper)
        {
            // Compare every stored value, including NULLs, without relying on repository mapping.
            using var command = keeper.CreateCommand();
            command.CommandText = """
                SELECT * FROM RentalContracts ORDER BY Id;
                SELECT * FROM PropertySales ORDER BY Id;
                """;

            using var reader = command.ExecuteReader();
            var values = new List<object>();
            do
            {
                values.Add(reader.FieldCount);
                while (reader.Read())
                {
                    var row = new object[reader.FieldCount];
                    reader.GetValues(row);
                    values.AddRange(row);
                }
            }
            while (reader.NextResult());

            return values;
        }
    }
}

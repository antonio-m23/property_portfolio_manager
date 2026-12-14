using Microsoft.Data.Sqlite;
using property_portfolio_manager.Data;
using property_portfolio_manager.Data.Repositories;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Tests
{
    internal static class PropertyTestData
    {
        internal static void AddRentalContract(SqliteConnection keeper, long propertyId)
        {
            using var command = keeper.CreateCommand();
            command.CommandText = DatabaseSchema.CreateRentalContractsTable;
            command.ExecuteNonQuery();

            command.CommandText = """
                INSERT INTO RentalContracts (
                    PropertyId, TenantName, StartDate, PlannedEndDate, MonthlyRentCents, DueDay
                )
                VALUES ($id, 'Test', '2026-02-01', '2027-01-31', 95000, 5);
                """;
            command.Parameters.AddWithValue("$id", propertyId);
            command.ExecuteNonQuery();
        }

        internal static SqliteConnection CreateTestDatabase(out PropertyRepository repository)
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

        internal static Property CreateValidProperty()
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

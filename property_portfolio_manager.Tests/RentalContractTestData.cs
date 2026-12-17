using Microsoft.Data.Sqlite;
using property_portfolio_manager.Data;
using property_portfolio_manager.Data.Repositories;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Tests
{
    internal static class RentalContractTestData
    {
        internal static SqliteConnection CreateContractDatabase(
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

        internal static RentalContract CreateValidContract(long propertyId)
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
    }
}

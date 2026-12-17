using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Data.Repositories
{
    public sealed class RentalContractRepository
    {
        private const string DateFormat = "yyyy-MM-dd";
        private const string SelectContracts = """
            SELECT Id, PropertyId, TenantName, StartDate, PlannedEndDate,
                   ActualEndDate, MonthlyRentCents, DueDay
            FROM RentalContracts
            """;

        private readonly Func<SqliteConnection> _connectionFactory;

        public RentalContractRepository(
            Func<SqliteConnection>? connectionFactory = null)
        {
            _connectionFactory = connectionFactory ?? DatabaseConnectionFactory.Create;
        }

        public long Insert(RentalContract contract)
        {
            ArgumentNullException.ThrowIfNull(contract);

            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO RentalContracts (
                    PropertyId, TenantName, StartDate, PlannedEndDate,
                    ActualEndDate, MonthlyRentCents, DueDay
                )
                VALUES (
                    $propertyId, $tenantName, $startDate, $plannedEndDate,
                    $actualEndDate, $monthlyRentCents, $dueDay
                )
                RETURNING Id;
                """;

            AddContractParameters(command, contract);

            return (long)(command.ExecuteScalar()
                ?? throw new InvalidOperationException(
                    "The database did not return a rental contract ID."));
        }

        public RentalContract? GetById(long id)
        {
            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = SelectContracts + " WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadContract(reader) : null;
        }

        public IReadOnlyList<RentalContract> GetAll()
        {
            return GetContracts(null);
        }

        public IReadOnlyList<RentalContract> GetByPropertyId(long propertyId)
        {
            return GetContracts(propertyId);
        }

        private IReadOnlyList<RentalContract> GetContracts(long? propertyId)
        {
            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = SelectContracts;

            if (propertyId.HasValue)
            {
                command.CommandText += " WHERE PropertyId = $propertyId";
                command.Parameters.AddWithValue("$propertyId", propertyId.Value);
            }

            command.CommandText += " ORDER BY Id DESC;";

            using var reader = command.ExecuteReader();
            var contracts = new List<RentalContract>();
            while (reader.Read())
            {
                contracts.Add(ReadContract(reader));
            }

            return contracts;
        }

        public bool Update(RentalContract contract)
        {
            return Update(contract, requireMatchingEndDate: false);
        }

        internal bool UpdateIfEndDateMatches(RentalContract contract)
        {
            return Update(contract, requireMatchingEndDate: true);
        }

        private bool Update(RentalContract contract, bool requireMatchingEndDate)
        {
            ArgumentNullException.ThrowIfNull(contract);

            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE RentalContracts
                SET PropertyId = $propertyId,
                    TenantName = $tenantName,
                    StartDate = $startDate,
                    PlannedEndDate = $plannedEndDate,
                    ActualEndDate = $actualEndDate,
                    MonthlyRentCents = $monthlyRentCents,
                    DueDay = $dueDay
                WHERE Id = $id
                """;

            if (requireMatchingEndDate)
            {
                // SQLite IS compares two NULL values as equal.
                command.CommandText += " AND ActualEndDate IS $actualEndDate";
            }

            AddContractParameters(command, contract);
            command.Parameters.AddWithValue("$id", contract.Id);

            return command.ExecuteNonQuery() == 1;
        }

        internal bool TryClose(long id, DateOnly actualEndDate)
        {
            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE RentalContracts
                SET ActualEndDate = $actualEndDate
                WHERE Id = $id AND ActualEndDate IS NULL;
                """;
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue(
                "$actualEndDate", actualEndDate.ToString(DateFormat, CultureInfo.InvariantCulture));

            return command.ExecuteNonQuery() == 1;
        }

        public bool Delete(long id)
        {
            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM RentalContracts WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);

            // A linked payment must block deletion and propagate the SQLite error.
            return command.ExecuteNonQuery() == 1;
        }

        private static RentalContract ReadContract(SqliteDataReader reader)
        {
            return new RentalContract
            {
                Id = reader.GetInt64(0),
                PropertyId = reader.GetInt64(1),
                TenantName = reader.GetString(2),
                StartDate = ReadDate(reader, 3),
                PlannedEndDate = ReadDate(reader, 4),
                ActualEndDate = reader.IsDBNull(5) ? null : ReadDate(reader, 5),
                MonthlyRentCents = reader.GetInt64(6),
                DueDay = reader.GetInt32(7)
            };
        }

        private static DateOnly ReadDate(SqliteDataReader reader, int ordinal)
        {
            return DateOnly.ParseExact(
                reader.GetString(ordinal), DateFormat, CultureInfo.InvariantCulture);
        }

        private static void AddContractParameters(SqliteCommand command, RentalContract contract)
        {
            command.Parameters.AddWithValue("$propertyId", contract.PropertyId);
            command.Parameters.AddWithValue("$tenantName", contract.TenantName);
            command.Parameters.AddWithValue(
                "$startDate", contract.StartDate.ToString(DateFormat, CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue(
                "$plannedEndDate", contract.PlannedEndDate.ToString(DateFormat, CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue(
                "$actualEndDate",
                (object?)contract.ActualEndDate?.ToString(DateFormat, CultureInfo.InvariantCulture)
                    ?? DBNull.Value);
            command.Parameters.AddWithValue("$monthlyRentCents", contract.MonthlyRentCents);
            command.Parameters.AddWithValue("$dueDay", contract.DueDay);
        }
    }
}

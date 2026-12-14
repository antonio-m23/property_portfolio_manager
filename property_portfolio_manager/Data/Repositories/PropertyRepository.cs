
using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using property_portfolio_manager.Models;

namespace property_portfolio_manager.Data.Repositories
{
    public sealed class PropertyRepository
    {
        private const string SelectProperties = """
            SELECT Id, PropertyType, Address, City, AreaSqm, PurchaseDate,
                   PurchasePriceCents, AcquisitionCostsCents, ExpectedMonthlyRentCents
            FROM Properties
            """;

        private readonly Func<SqliteConnection> _connectionFactory;

        public PropertyRepository(
            Func<SqliteConnection>? connectionFactory = null)
        {
            _connectionFactory =
                connectionFactory ?? DatabaseConnectionFactory.Create;
        }

        public long Insert(Property property)
        {
            ArgumentNullException.ThrowIfNull(property);

            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO Properties (
                    PropertyType,
                    Address,
                    City,
                    AreaSqm,
                    PurchaseDate,
                    PurchasePriceCents,
                    AcquisitionCostsCents,
                    ExpectedMonthlyRentCents
                )
                VALUES (
                    $type,
                    $address,
                    $city,
                    $area,
                    $purchaseDate,
                    $purchasePrice,
                    $acquisitionCosts,
                    $expectedRent
                )
                RETURNING Id;
                """;

            AddPropertyParameters(command, property);

            return (long)(command.ExecuteScalar()
                ?? throw new InvalidOperationException(
                    "The database did not return a property ID."));
        }

        public Property? GetById(long id)
        {
            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = SelectProperties + " WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadProperty(reader) : null;
        }

        public IReadOnlyList<Property> GetAll()
        {
            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = SelectProperties + " ORDER BY Id DESC;";

            using var reader = command.ExecuteReader();
            var properties = new List<Property>();

            while (reader.Read())
            {
                properties.Add(ReadProperty(reader));
            }

            return properties;
        }

        public bool Update(Property property)
        {
            ArgumentNullException.ThrowIfNull(property);

            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE Properties
                SET PropertyType = $type,
                    Address = $address,
                    City = $city,
                    AreaSqm = $area,
                    PurchaseDate = $purchaseDate,
                    PurchasePriceCents = $purchasePrice,
                    AcquisitionCostsCents = $acquisitionCosts,
                    ExpectedMonthlyRentCents = $expectedRent
                WHERE Id = $id;
                """;

            AddPropertyParameters(command, property);
            command.Parameters.AddWithValue("$id", property.Id);

            return command.ExecuteNonQuery() == 1;
        }

        public bool Delete(long id)
        {
            using var connection = _connectionFactory();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Properties WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);

            // Only a missing row returns false. Foreign key violations must reach the caller.
            return command.ExecuteNonQuery() == 1;
        }

        private static Property ReadProperty(SqliteDataReader reader)
        {
            return new Property
            {
                Id = reader.GetInt64(0),
                PropertyType = (PropertyType)reader.GetInt32(1),
                Address = reader.GetString(2),
                City = reader.GetString(3),
                AreaSqm = reader.IsDBNull(4) ? null : reader.GetDouble(4),
                PurchaseDate = DateOnly.ParseExact(
                    reader.GetString(5), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                PurchasePriceCents = reader.GetInt64(6),
                AcquisitionCostsCents = reader.GetInt64(7),
                ExpectedMonthlyRentCents = reader.GetInt64(8)
            };
        }

        private static void AddPropertyParameters(SqliteCommand command, Property property)
        {
            command.Parameters.AddWithValue(
                "$type", (int)property.PropertyType);

            command.Parameters.AddWithValue(
                "$address", property.Address);

            command.Parameters.AddWithValue(
                "$city", property.City);

            command.Parameters.AddWithValue(
                "$area", (object?)property.AreaSqm ?? DBNull.Value);

            command.Parameters.AddWithValue(
                "$purchaseDate",
                property.PurchaseDate.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture));

            command.Parameters.AddWithValue(
                "$purchasePrice", property.PurchasePriceCents);

            command.Parameters.AddWithValue(
                "$acquisitionCosts", property.AcquisitionCostsCents);

            command.Parameters.AddWithValue(
                "$expectedRent", property.ExpectedMonthlyRentCents);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace SkyNex.AirlineManagement.Data
{
    public static class DatabaseInitializer
    {
        public static void Initialize()
        {
            try
            {
                using var db = new AirlineDbContext();
                bool databaseCreated = db.Database.EnsureCreated();
                var connection = db.Database.GetDbConnection();
                bool shouldCloseConnection = connection.State != ConnectionState.Open;

                if (shouldCloseConnection)
                    connection.Open();

                try
                {
                    using var transaction = connection.BeginTransaction();

                    try
                    {
                        MigrateLegacyFlights(connection, transaction);
                        EnsureUsersTable(connection, transaction);
                        EnsureUsersIsActiveColumn(connection, transaction);
                        EnsureUserAuthenticationColumns(connection, transaction);
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
                finally
                {
                    if (shouldCloseConnection)
                        connection.Close();
                }

                Console.WriteLine(databaseCreated
                    ? "SkyNex database created and initialized successfully."
                    : "SkyNex database checked and initialized successfully.");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "Failed to initialize or upgrade the SkyNex database.",
                    ex);
            }
        }

        private static void EnsureUsersTable(
            DbConnection connection,
            DbTransaction transaction)
        {
            Execute(connection, transaction,
                @"CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER NOT NULL CONSTRAINT PK_Users PRIMARY KEY AUTOINCREMENT,
                    FullName TEXT NOT NULL DEFAULT '',
                    Email TEXT NOT NULL DEFAULT '',
                    Role TEXT NOT NULL DEFAULT 'Staff',
                    IsActive INTEGER NOT NULL DEFAULT 1,
                    PasswordHash TEXT NOT NULL DEFAULT '',
                    AuthProvider TEXT NOT NULL DEFAULT 'Local',
                    GoogleSubject TEXT NULL
                );");
        }

        private static void MigrateLegacyFlights(
            DbConnection connection,
            DbTransaction transaction)
        {
            var columns = GetColumns(connection, transaction, "Flights");
            if (columns.Count == 0)
                return;

            // Older builds used Id, ArrivingTime and AircraftId. Rename the
            // first two columns to match the current Flight entity while
            // preserving the existing rows and primary key.
            if (columns.Contains("Id") && !columns.Contains("FlightId"))
            {
                Execute(connection, transaction,
                    "ALTER TABLE Flights RENAME COLUMN Id TO FlightId;");
                columns.Remove("Id");
                columns.Add("FlightId");
            }

            if (columns.Contains("ArrivingTime") && !columns.Contains("ArrivalTime"))
            {
                Execute(connection, transaction,
                    "ALTER TABLE Flights RENAME COLUMN ArrivingTime TO ArrivalTime;");
                columns.Remove("ArrivingTime");
                columns.Add("ArrivalTime");
            }

            if (!columns.Contains("AircraftRegistration"))
            {
                Execute(connection, transaction,
                    "ALTER TABLE Flights ADD COLUMN AircraftRegistration TEXT NOT NULL DEFAULT '';");
                columns.Add("AircraftRegistration");
            }

            // Preserve the old aircraft assignment as a registration string.
            if (columns.Contains("AircraftId") &&
                TableExists(connection, transaction, "Aircraft"))
            {
                var aircraftColumns = GetColumns(connection, transaction, "Aircraft");
                if (aircraftColumns.Contains("Id") &&
                    aircraftColumns.Contains("Registration"))
                {
                    Execute(connection, transaction,
                        @"UPDATE Flights
                          SET AircraftRegistration = COALESCE(
                              (SELECT Aircraft.Registration
                               FROM Aircraft
                               WHERE Aircraft.Id = Flights.AircraftId),
                              '')
                          WHERE (AircraftRegistration IS NULL
                                 OR TRIM(AircraftRegistration) = '')
                            AND AircraftId IS NOT NULL;");
                }
            }
        }

        private static void EnsureUsersIsActiveColumn(
            DbConnection connection,
            DbTransaction transaction)
        {
            var columns = GetColumns(connection, transaction, "Users");
            if (columns.Count > 0 && !columns.Contains("IsActive"))
            {
                Execute(connection, transaction,
                    "ALTER TABLE Users ADD COLUMN IsActive INTEGER NOT NULL DEFAULT 1;");
            }
        }

        private static void EnsureUserAuthenticationColumns(
            DbConnection connection,
            DbTransaction transaction)
        {
            var columns = GetColumns(connection, transaction, "Users");
            if (columns.Count == 0)
                return;

            if (!columns.Contains("PasswordHash"))
                Execute(connection, transaction,
                    "ALTER TABLE Users ADD COLUMN PasswordHash TEXT NOT NULL DEFAULT '';" );
            if (!columns.Contains("AuthProvider"))
                Execute(connection, transaction,
                    "ALTER TABLE Users ADD COLUMN AuthProvider TEXT NOT NULL DEFAULT 'Local';");
            if (!columns.Contains("GoogleSubject"))
                Execute(connection, transaction,
                    "ALTER TABLE Users ADD COLUMN GoogleSubject TEXT NULL;");
        }

        private static HashSet<string> GetColumns(
            DbConnection connection,
            DbTransaction transaction,
            string tableName)
        {
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"PRAGMA table_info('{tableName}');";

            using var reader = command.ExecuteReader();
            while (reader.Read())
                columns.Add(reader.GetString(1));

            return columns;
        }

        private static bool TableExists(
            DbConnection connection,
            DbTransaction transaction,
            string tableName)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText =
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "$name";
            parameter.Value = tableName;
            command.Parameters.Add(parameter);
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        }

        private static void Execute(
            DbConnection connection,
            DbTransaction transaction,
            string sql)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }
    }
}

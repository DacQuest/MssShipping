using DacQuest.DFX.Core;
using DacQuest.DFX.Core.Configuration;
using Mss.Common;
using Mss.Data.Pocos;
using Mss.Data.Repositories;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace Mss.Data
{
    // Static access to the OperationState table in the Archive database.
    // Keeps MicroOrm/Dapper inside Mss.Data, the same way MesInterface does.
    public static class OperationStateArchive
    {
        public static bool TryFetchOperationNames(out HashSet<string> operationNames)
        {
            // SQL Server's default collation is case-insensitive, so the list must be too
            operationNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (IDbConnection connection = _Connection)
                {
                    connection.Open();
                    OperationStateRepository repository = new OperationStateRepository(connection);
                    foreach (OperationState operationState in repository.FindAll())
                    {
                        operationNames.Add(operationState.OperationName);
                    }
                }
                return true;
            }
            catch (Exception x)
            {
                x.PublishSystemEvent($"{nameof(OperationStateArchive)}.{nameof(TryFetchOperationNames)}");
                return false;
            }
        }

        public static bool TryInsertOperationState(OperationState operationState)
        {
            try
            {
                using (IDbConnection connection = _Connection)
                {
                    connection.Open();
                    OperationStateRepository repository = new OperationStateRepository(connection);
                    return repository.Insert(operationState);
                }
            }
            catch (Exception x)
            {
                x.PublishSystemEvent($"{nameof(OperationStateArchive)}.{nameof(TryInsertOperationState)}");
                return false;
            }
        }

        // Returns false if the update threw or if no record matched the OperationName
        public static bool TryUpdateOperationState(OperationState operationState)
        {
            try
            {
                using (IDbConnection connection = _Connection)
                {
                    connection.Open();
                    OperationStateRepository repository = new OperationStateRepository(connection);
                    return repository.Update(operationState);
                }
            }
            catch (Exception x)
            {
                x.PublishSystemEvent($"{nameof(OperationStateArchive)}.{nameof(TryUpdateOperationState)}");
                return false;
            }
        }

        private static SqlConnection _Connection => new SqlConnection(
            XConfiguration.GetConnectionString(Constant.ArchiveConnectionStringName));

    }
}

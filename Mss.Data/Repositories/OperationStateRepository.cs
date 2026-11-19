using MicroOrm.Dapper.Repositories;
using MicroOrm.Dapper.Repositories.SqlGenerator;
using Mss.Data.Pocos;
using System.Data;

namespace Mss.Data.Repositories
{
    public class OperationStateRepository : DapperRepository<OperationState>
    {
        public OperationStateRepository(IDbConnection connection)
            : base(connection)
        {
        }

        public OperationStateRepository(IDbConnection connection, ISqlGenerator<OperationState> sqlGenerator)
            : base(connection, sqlGenerator)
        {
        }
    }
}

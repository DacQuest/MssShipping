using System;
using MicroOrmTable = System.ComponentModel.DataAnnotations.Schema.TableAttribute;
using MicroOrmKey = System.ComponentModel.DataAnnotations.KeyAttribute;
using MicroOrmIdentity = MicroOrm.Dapper.Repositories.Attributes.IdentityAttribute;
using MicroOrmColumn = System.ComponentModel.DataAnnotations.Schema.ColumnAttribute;
using MicroOrmLeftJoin = MicroOrm.Dapper.Repositories.Attributes.Joins.LeftJoinAttribute;
using MicroOrmInnerJoin = MicroOrm.Dapper.Repositories.Attributes.Joins.InnerJoinAttribute;
using MicroOrmRightJoin = MicroOrm.Dapper.Repositories.Attributes.Joins.RightJoinAttribute;
using MicroOrmCrossJoin = MicroOrm.Dapper.Repositories.Attributes.Joins.CrossJoinAttribute;
using MicroOrmNotMapped = System.ComponentModel.DataAnnotations.Schema.NotMappedAttribute;

namespace Mss.Data.Pocos
{
    [MicroOrmTable("OperationState")]
    public class OperationState
    {
        // Natural key; not an identity column, so MicroOrm includes it on Insert
        [MicroOrmKey]
        public string OperationName { get; set; } = string.Empty;

        public string FriendlyName { get; set; } = string.Empty;

        // XOperationStateMessageData.StatusText (the view's "Status" column)
        public string Status { get; set; } = string.Empty;

        public string State { get; set; } = string.Empty;

        public string ExtendedState { get; set; } = string.Empty;

        // XOperationStateMessageData.DetailsAsString (the view's Details dialog)
        public string Details { get; set; } = string.Empty;

        public DateTime UpdatedOn { get; set; }
    }
}

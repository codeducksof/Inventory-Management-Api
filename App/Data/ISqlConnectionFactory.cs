using Microsoft.Data.SqlClient;

namespace InventoryManagementApi.Data;

public interface ISqlConnectionFactory
{
    SqlConnection Create();
}

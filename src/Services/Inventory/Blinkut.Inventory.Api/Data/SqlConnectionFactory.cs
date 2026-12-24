using System.Data;
using Microsoft.Data.SqlClient;

namespace Blinkut.Inventory.Api.Data;

public sealed class SqlConnectionFactory(IConfiguration configuration)
{
    public IDbConnection Create()
    {
        var cs = configuration.GetConnectionString("Inventory")
            ?? throw new InvalidOperationException("ConnectionStrings:Inventory is missing.");
        return new SqlConnection(cs);
    }
}

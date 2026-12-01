using ErpMes.Testing.Database;
using Xunit;

namespace ErpMes.Application.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class DatabaseCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "Database";
}

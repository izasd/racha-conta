namespace RachaConta.IntegrationTests.Infraestrutura;

/// <summary>
/// As classes de teste desta coleção compartilham a mesma API e o mesmo contêiner do PostgreSQL.
/// Cada teste cria as próprias contas e grupos, então eles não dependem uns dos outros.
/// </summary>
[CollectionDefinition(Nome)]
public class ColecaoDaApi : ICollectionFixture<ApiFactory>
{
    public const string Nome = "API com PostgreSQL";
}

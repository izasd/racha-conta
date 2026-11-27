namespace RachaConta.Api.Grupos;

public static class RegrasDeGrupo
{
    /// <summary>Devolve o nome sem espaços nas pontas, ou nulo se estiver vazio ou longo demais.</summary>
    public static string? NormalizarNome(string? nome)
    {
        var normalizado = nome?.Trim();

        return normalizado is { Length: > 0 and <= Group.TamanhoMaximoNome } ? normalizado : null;
    }
}

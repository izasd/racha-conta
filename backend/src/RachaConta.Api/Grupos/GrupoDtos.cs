namespace RachaConta.Api.Grupos;

public record CriarGrupoRequest(string? Nome);

public record GrupoResumoResponse(Guid Id, string Nome, int QuantidadeDeMembros);

/// <summary>Membros não veem o e-mail uns dos outros: o convite é um link que pode circular.</summary>
public record MembroResponse(Guid Id, string Nome, DateTime EntrouEm);

public record GrupoResponse(
    Guid Id, string Nome, string CodigoConvite, Guid CriadoPorId, DateTime CriadoEm, List<MembroResponse> Membros);

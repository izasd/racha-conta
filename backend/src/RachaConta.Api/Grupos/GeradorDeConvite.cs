using System.Security.Cryptography;

namespace RachaConta.Api.Grupos;

public static class GeradorDeConvite
{
    private const string Alfabeto = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    /// <summary>
    /// Sorteia um código de <see cref="Group.TamanhoCodigoConvite"/> letras e números. São cerca
    /// de 3 × 10²¹ combinações: ninguém adivinha o convite de um grupo, e a chance de dois grupos
    /// sortearem o mesmo código é desprezível (o índice único do banco impede que passe batido).
    /// </summary>
    /// <remarks>
    /// Gerador criptograficamente seguro: ao contrário de Random, não dá para prever os
    /// próximos códigos a partir dos já gerados.
    /// </remarks>
    public static string Gerar() => RandomNumberGenerator.GetString(Alfabeto, Group.TamanhoCodigoConvite);
}

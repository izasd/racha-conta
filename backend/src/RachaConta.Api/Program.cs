using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Atividades;
using RachaConta.Api.Dados;
using RachaConta.Api.Despesas;
using RachaConta.Api.Grupos;
using RachaConta.Api.Hospedagem;
using RachaConta.Api.Limites;
using RachaConta.Api.Pagamentos;
using RachaConta.Api.Saldos;
using RachaConta.Api.Usuarios;

var builder = WebApplication.CreateBuilder(args);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Todos os erros (validação, 401, 404, 409, 500...) saem no formato ProblemDetails (RFC 9457).
builder.Services.AddProblemDetails();

// Em Development o padrão é lançar exceção quando o corpo da requisição é inválido
// (JSON malformado, corpo vazio), o que o UseExceptionHandler transformaria em 500.
// Assim a resposta é 400 em qualquer ambiente, como já acontece em produção.
builder.Services.Configure<RouteHandlerOptions>(opcoes => opcoes.ThrowOnBadRequest = false);

// Enums saem como texto no JSON ("tipoDivisao": "igual"), não como números.
builder.Services.ConfigureHttpJsonOptions(opcoes =>
    opcoes.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

// Aceita também o formato de URL (postgresql://...) dos serviços de PostgreSQL gerenciado.
var connectionString = ConexaoDoBanco.Normalizar(builder.Configuration.GetConnectionString("RachaConta")
    ?? throw new InvalidOperationException("A connection string 'RachaConta' não foi configurada."));
builder.Services.AddDbContext<AppDbContext>(opcoes => opcoes.UseNpgsql(connectionString));

// Hash de senha do ASP.NET Core Identity: PBKDF2 com HMAC-SHA512, salt aleatório e 100 mil iterações.
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

// Login com JWT (configuração na seção "Jwt").
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAutenticacaoJwt(builder.Configuration);

// Apaga as contas de visitante com mais de 24 horas.
builder.Services.AddHostedService<LimpezaDeVisitantes>();

// Limites de requisições por janela de tempo (ver Limites/LimitesDeRequisicao.cs).
builder.Services.AddLimitesDeRequisicao();

// Verificação de saúde para a hospedagem: a API está de pé e consegue falar com o banco.
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

// IP de quem acessa e HTTPS repassados pelo proxy da hospedagem (ver Hospedagem/ProxyReverso.cs).
builder.Services.AddProxyReverso(builder.Configuration);

var app = builder.Build();

// Nos contêineres, o banco é atualizado aqui, antes de a API começar a atender.
await app.AplicarMigracoesSeConfiguradoAsync();

app.UseProxyReverso();

// Exceções não tratadas viram 500 e respostas de erro sem corpo (ex.: 401, rota
// inexistente) ganham um corpo ProblemDetails.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Arquivos do site Angular, quando ele é publicado junto com a API (ver Hospedagem/SiteAngular.cs).
app.UseSiteAngular();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapAuthEndpoints();
app.MapGrupoEndpoints();
app.MapDespesaEndpoints();
app.MapSaldoEndpoints();
app.MapPagamentoEndpoints();
app.MapAtividadeEndpoints();

// Responde 200 ("Healthy") ou 503 ("Unhealthy"), sem exigir login.
app.MapHealthChecks("/api/saude");

app.MapSiteAngular();

await app.RunAsync();

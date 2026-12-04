# RachaConta

[![CI](https://github.com/izasd/racha-conta/actions/workflows/ci.yml/badge.svg)](https://github.com/izasd/racha-conta/actions/workflows/ci.yml)

Divisor de despesas em grupo, no estilo Splitwise: cada pessoa lança o que pagou, o app calcula quanto cada uma deve ou tem a receber e sugere o menor número de pagamentos para todo mundo ficar quite. Feito com **ASP.NET Core (.NET 10)**, **PostgreSQL** e **Angular**.

**Acesse: https://racha-conta-e6ma.onrender.com**. Para testar sem criar conta, use **Entrar como visitante**: a conta já vem com um grupo de exemplo, uma viagem para Floripa com quatro pessoas, e é apagada depois de 24 horas.

> A hospedagem é gratuita: depois de 15 minutos sem acesso o servidor dorme, e a primeira visita pode levar cerca de um minuto.

![Entrando como visitante, lançando uma despesa dividida por valor e registrando o pagamento sugerido](docs/telas/demo.gif)

## O que dá para fazer

- Criar uma conta e entrar, ou entrar como visitante com um grupo de exemplo.
- Criar grupos e chamar a turma com um link de convite.
- Lançar despesas divididas de três jeitos: igual, por valor ou por porcentagem. Enquanto a pessoa digita, o formulário mostra a parte de cada um e quanto falta (ou passa) para fechar o total.
- Ver o saldo de cada pessoa no grupo e, na lista de grupos, o total que você deve e que te devem.
- Seguir as sugestões de quem paga quem e registrar os pagamentos, que entram no saldo e no extrato do grupo.
- Editar e excluir despesas.

![Aba de saldos: o saldo de cada pessoa e os pagamentos que deixam todo mundo quite](docs/telas/saldos.png)

<details>
<summary>Tema escuro (segue a preferência do sistema) e celular</summary>

![Página do grupo no tema escuro](docs/telas/escuro.png)

![Página do grupo no celular](docs/telas/celular.png)

</details>

## Como funciona

```mermaid
flowchart LR
    navegador["Navegador"] --> app
    subgraph app ["ASP.NET Core: um único serviço"]
        site["Site Angular<br>/"]
        api["API<br>/api/"]
    end
    api --> dominio["RachaConta.Domain<br>divisão, saldos e simplificação"]
    api --> banco[("PostgreSQL")]
```

- **Regras de dinheiro separadas.** A divisão das despesas, o cálculo dos saldos e a simplificação das dívidas ficam no projeto `RachaConta.Domain`, que não depende do banco nem do ASP.NET Core. Assim essas regras são testadas sozinhas, com milhares de casos sorteados.
- **Um endereço só.** A API também serve o site Angular: qualquer caminho fora de `/api` abre o site, inclusive o link de convite (`/convite/...`). Como site e API estão no mesmo endereço, não é preciso CORS.
- **Saldos sempre atuais.** Os saldos não ficam guardados numa tabela que poderia ficar desatualizada: são calculados a partir das despesas e dos pagamentos a cada consulta.
- **Edições ao mesmo tempo.** Duas pessoas editando a mesma despesa ao mesmo tempo não misturam as partes: a edição trava a linha da despesa (`SELECT ... FOR UPDATE`) até terminar.
- **Cada grupo é só dos membros.** O login usa token JWT, e as senhas são guardadas com hash PBKDF2. Quem não é do grupo recebe `404`, a mesma resposta de um grupo que não existe.
- **Visitantes temporários.** As contas de visitante são apagadas depois de 24 horas, junto com os grupos delas. Para nada mais apontar para elas, visitantes não entram em outros grupos e ninguém entra nos grupos deles.
- **Limites contra abuso.** São no máximo 10 logins ou cadastros por minuto por IP e 10 contas de visitante por hora por IP. Acima disso a resposta é `429`, com o cabeçalho `Retry-After`.
- **Erros padronizados.** Todos os erros seguem o formato ProblemDetails (RFC 9457), com a mensagem de cada campo inválido, por exemplo "As partes somam R$ 90,00, R$ 10,00 a menos que o total da despesa (R$ 100,00)."

## Decisões técnicas

### Dinheiro em centavos, num `long`

Todo valor em dinheiro é guardado e calculado em centavos inteiros: R$ 12,50 vira `1250`.

Com `float` ou `double`, que guardam números em binário, 0,10 não tem representação exata: `0.1 + 0.2` dá `0.30000000000000004`. Somando muitas despesas, o erro aparece na tela. O `decimal` do C# resolveria a precisão, mas com centavos inteiros todas as regras viram contas de inteiros, que não arredondam:

- a soma das partes de uma despesa é comparada com o total usando `==`;
- o banco guarda `bigint`, e o JSON leva números inteiros;
- o site, em JavaScript, onde o `number` comum também é de ponto flutuante, faz as mesmas contas sem erro, porque inteiros são exatos até 2^53.

Uma despesa pode ter no máximo R$ 10 milhões (1 bilhão de centavos), o que deixa qualquer soma muito longe do limite do `long`. A soma dos saldos usa `checked`, para que um estouro dê erro em vez de virar um número negativo. As porcentagens seguem a mesma ideia: são guardadas em pontos-base, também inteiros (1 = 0,01%; 10000 = 100%).

### Para onde vai o centavo que sobra

R$ 100,00 dividido igualmente por 3 não dá R$ 33,33 para cada um: a soma seria R$ 99,99, e um centavo sumiria. A regra é sempre fazer as partes somarem exatamente o total, e escolher quem fica com a sobra de um jeito previsível:

- **Divisão igual:** cada pessoa recebe a divisão inteira (`total / n`), e os centavos que sobram (`total % n`) vão, um para cada, para os primeiros participantes em ordem de Id. R$ 100,00 por 3 dá 33,34 + 33,33 + 33,33. A ordem é a dos Ids, e não a da lista enviada, para o resultado ser o mesmo a cada cálculo.
- **Por porcentagem:** cada parte é arredondada para baixo, e os centavos que sobram vão para quem perdeu mais no arredondamento (o método do maior resto), com empate decidido pelo Id. R$ 99,99 com 66,67% e 33,33% dá 6.666,33 e 3.332,67 centavos: arredondando para baixo sobra 1 centavo, que vai para quem perdeu 0,67, e o resultado é R$ 66,66 + R$ 33,33. A primeira versão dava a sobra aos primeiros Ids, como na divisão igual. Um teste com mil divisões sorteadas achou um caso em que alguém cuja parte era exata ganhava um centavo a mais.
- **Por valor:** cada pessoa informa a sua parte, e elas precisam somar o total. Se não somarem, a API diz quanto falta ou passa, e o formulário mostra isso enquanto a pessoa digita.

O site mostra a prévia da divisão com as mesmas regras da API. Os Ids são comparados como texto, que, no formato padrão e em minúsculas, dá a mesma ordem do `Guid.CompareTo` do .NET. A API confere tudo de novo ao salvar.

A tabela das partes guarda sempre o valor final de cada pessoa, em centavos, qualquer que seja a forma de divisão. Assim o cálculo dos saldos não precisa saber como cada despesa foi dividida.

### Como a simplificação funciona, e onde ela erra

O saldo de cada pessoa é **o que ela pagou − a parte dela nas despesas + os pagamentos que fez − os pagamentos que recebeu**. Positivo, ela tem a receber; negativo, ela deve. A soma dos saldos de um grupo é sempre zero, e há um teste que confere isso em 500 grupos sorteados.

Para sugerir quem paga quem, o app usa um algoritmo guloso: enquanto alguém tiver saldo diferente de zero, **o maior devedor paga ao maior credor** o menor dos dois valores. Cada pagamento zera pelo menos uma pessoa, então um grupo de *n* pessoas nunca precisa de mais de *n − 1* pagamentos. Se A deve R$ 30 a B e B deve R$ 30 a C, a sugestão é A pagar R$ 30 direto a C, em vez de dois pagamentos. Os empates são decididos pelo Id, para as sugestões não mudarem de uma consulta para outra.

**O limite:** o guloso nem sempre acha o menor número de pagamentos. Com saldos de A −400, B −300, C −300, D +600 e E +400, ele começa com A pagando 400 a D e termina com 4 pagamentos:

| Guloso (4 pagamentos) | Mínimo (3 pagamentos) |
| --- | --- |
| A paga 400 a D | A paga 400 a E |
| B paga 300 a E | B paga 300 a D |
| C paga 200 a D | C paga 300 a D |
| C paga 100 a E | |

O mínimo aparece quando o grupo se divide em partes cujos saldos somam zero (A com E; B e C com D). Achar a melhor divisão é um problema NP-difícil: o tempo cresce exponencialmente com o número de pessoas. Para um grupo de amigos, o guloso é rápido, fácil de explicar, sempre zera todo mundo e raramente faz mais pagamentos que o necessário. Um teste guarda esse exemplo, e outro confere, em mil grupos sorteados, que as sugestões sempre zeram todos os saldos, com no máximo *n − 1* pagamentos, e que só quem deve paga e só quem tem a receber recebe.

## Tecnologias

| Parte | Tecnologia |
| --- | --- |
| API | ASP.NET Core Minimal APIs (.NET 10), autenticação JWT, rate limiting do próprio ASP.NET Core |
| Banco | PostgreSQL com Entity Framework Core 10 e migrations |
| Site | Angular 22 (componentes standalone e signals) |
| Testes | xUnit, Testcontainers (PostgreSQL de verdade em contêiner) e Vitest |
| Entrega | Docker, GitHub Actions e deploy no Render, com o banco no Neon |

## Como rodar

### Com Docker (um comando)

Precisa só do Docker:

```bash
docker compose up --build
```

O site abre em http://localhost:8082. As tabelas são criadas quando a API inicia, e **Entrar como visitante** funciona também aqui.

### Para desenvolver

Precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download), do Node.js 22 (22.22.3 ou mais novo) e do Docker.

```bash
# 1. Banco de dados (PostgreSQL na porta 5434)
docker compose up -d db

# 2. API em http://localhost:5294 (na pasta backend)
dotnet tool install --global dotnet-ef --version "10.*"   # só na primeira vez
dotnet ef database update --project src/RachaConta.Api
dotnet run --project src/RachaConta.Api

# 3. Site em http://localhost:4200, que repassa /api para a API (na pasta frontend)
npm ci
npm start
```

O arquivo [`RachaConta.Api.http`](backend/src/RachaConta.Api/RachaConta.Api.http) tem exemplos de todas as requisições da API.

### Testes

São 383 testes:

| Parte | Testes | O que cobrem |
| --- | --- | --- |
| Backend, unidade | 176 | Divisão, saldos e simplificação (inclusive com milhares de casos sorteados), validações, JWT e o grupo de exemplo |
| Backend, integração | 48 | A API inteira com um PostgreSQL de verdade: login, grupos, despesas, saldos, pagamentos, edições ao mesmo tempo, visitantes, limites e hospedagem |
| Frontend | 159 | Formatação e leitura de valores, a prévia da divisão com as mesmas regras da API e as páginas |

```bash
# Na pasta backend: testes de unidade e de integração (os de integração precisam do Docker)
dotnet test

# Na pasta frontend
npx ng test --watch=false
```

O GitHub Actions roda os testes, o build do site e o build da imagem Docker a cada push, e o Render só publica um commit depois que eles passam.

## Rotas da API

| Método | Rota | O que faz | Login |
| --- | --- | --- | --- |
| POST | `/api/auth/registrar` | Cria uma conta | Não |
| POST | `/api/auth/login` | Confere e-mail e senha e devolve um token JWT | Não |
| POST | `/api/auth/visitante` | Cria uma conta temporária com o grupo de exemplo | Não |
| GET | `/api/auth/eu` | Dados de quem está logado | Sim |
| POST | `/api/grupos` | Cria um grupo; quem cria já entra nele | Sim |
| GET | `/api/grupos` | Grupos de quem está logado, com o saldo dele em cada um | Sim |
| POST | `/api/grupos/entrar/{codigoConvite}` | Entra num grupo pelo código do convite | Sim |
| GET | `/api/grupos/{id}` | Detalhes do grupo e o saldo de cada membro | Membro |
| POST | `/api/grupos/{id}/despesas` | Lança uma despesa (divisão igual, por valor ou por porcentagem) | Membro |
| GET | `/api/grupos/{id}/despesas` | Despesas do grupo, com a parte de cada um | Membro |
| GET, PUT, DELETE | `/api/grupos/{id}/despesas/{despesaId}` | Lê, edita ou exclui uma despesa | Membro |
| GET | `/api/grupos/{id}/saldos` | Saldo de cada membro | Membro |
| GET | `/api/grupos/{id}/sugestoes` | Pagamentos que deixam todo mundo quite | Membro |
| POST | `/api/grupos/{id}/pagamentos` | Registra um pagamento entre dois membros | Membro |
| GET | `/api/grupos/{id}/atividades` | Despesas e pagamentos, do mais recente para o mais antigo | Membro |
| GET | `/api/saude` | Diz se a API está no ar e falando com o banco | Não |

## Estrutura do repositório

```
backend/
  src/RachaConta.Domain/                regras de dinheiro: divisão, saldos e simplificação
  src/RachaConta.Api/                   API: Usuarios, Grupos, Despesas, Saldos, Pagamentos,
                                        Atividades, Limites, Hospedagem, Dados e Migrations
  tests/RachaConta.Tests/               testes de unidade
  tests/RachaConta.IntegrationTests/    testes de integração com PostgreSQL (Testcontainers)
frontend/                               site Angular
docs/telas/                             GIF e capturas de tela deste README
Dockerfile                              imagem com a API e o site
docker-compose.yml                      aplicação completa com PostgreSQL
render.yaml                             configuração do deploy no Render
.github/workflows/ci.yml                testes e builds a cada push
```

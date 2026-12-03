# Arquivix.Nfse (.NET)

**SDK em .NET 8+ para a API do [Arquivix Notas](https://notas.arquivix.com).** Cadastre empresas, calcule impostos, emita notas, acompanhe por webhook e baixe PDF e XML. English: [README.md](README.md).

Situação: a NFS-e está em produção. NF-e, NFC-e e CT-e funcionam por enquanto só em homologação (teste); a produção vem em breve. Regimes: MEI e Simples Nacional. Pix: estático pela chave da empresa, sem conciliação automática; a nota é marcada como paga à mão.

Contrato: OpenAPI 0.4.0, 138 operações, cópia em [`spec/openapi.json`](spec/openapi.json). Toda operação tem método, e o teste de cobertura confere. A lista completa de recursos e métodos está no [README.md](README.md).

## Instalação

```bash
dotnet add package Arquivix.Nfse
```

## Primeiros passos

Comece com uma chave `arquivix_test_...`: as notas emitidas com ela não têm valor fiscal.

```csharp
using Arquivix.Nfse;

using var client = new ArquivixClient(new ArquivixOptions { ApiKey = "arquivix_test_..." }); // ou ARQUIVIX_API_KEY

var page = await client.Companies.ListAsync(limit: 10);
```

## Faturamento do ano e limite do MEI

```csharp
var resumo = await client.Companies.RevenueSummaryAsync(companyId, year: 2026);
if (resumo.IsSuccess)
    Console.WriteLine($"{resumo.Value.PercentualUsado}% ({resumo.Value.Faixa})");
// resumo.Value.Excesso ("ate_20", "acima_20" ou null), ExcessoEfeito, AvisoAnoAnterior (MEI acima do limite; os três nulos fora do MEI)
// FaturadoAno, LimiteVigente, ProjecaoAno, PorMes (12 meses), TopClientes, TopServicos
```

Soma as NFS-e autorizadas do ano pela data de competência e compara com o limite do regime. Sem o ano, usa o ano corrente. `faixa` vale `ok`, `atencao` (a partir de 80% do limite), `passou` ou nulo quando não há limite.

## NF-e, NFC-e e CT-e (homologação)

```csharp
await client.Companies.GetNfeSettingsAsync(companyId, check: "sefaz");
await client.Invoices.ValidateAsync(nfeBody, includeXml: true);   // simulação, nada é emitido
await client.Invoices.CreateNfeAsync(nfeBody, idempotencyKey: "pedido-1");
await client.Invoices.NumberGapsAsync("nfe", companyId);
await client.Cte.ReadinessAsync(companyId);
```

Uma chave de produção recebe `NFE_PRODUCTION_DISABLED` enquanto a produção não for liberada.

## Sugestão de código de serviço

`ServiceCodes.SuggestAsync` (`GET /service-codes/suggest`) sugere códigos nacionais de serviço (cTribNac) para uma descrição em palavras do dia a dia.

```csharp
var s = await client.ServiceCodes.SuggestAsync("criação de sites", companyId);
// s.Value.Candidatos[0].CTribNac, Descricao, Confianca; s.Value.AvisoMei para empresa MEI
```

## Receber por Pix

Cadastre a chave Pix da empresa uma vez: toda nota autorizada passa a levar um Pix estático (BR Code) do valor líquido. O Pix é estático, pela chave da empresa: não há conciliação automática, e a nota é marcada como paga à mão. Chave que não é o CNPJ da empresa exige `declaredByOwner: true`.

```csharp
await client.Companies.SetPixKeyAsync(empresaId, new SetPixKeyParams(PixKeyTypes.Cnpj, "12345678000195"));
var pix = (await client.Invoices.PixAsync(notaId)).Data!; // pix.CopiaECola, pix.Amount
await client.Invoices.MarkPaidAsync(notaId); // PaidAt; UnmarkPaidAsync undoes it
```

## Preferências de e-mail

```csharp
await client.EmailPreferences.UpdateAsync(dasMeiReminder: false);
```

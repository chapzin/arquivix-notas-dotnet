# Changelog

## Unreleased

### Docs

- README (en/pt-BR), AI agents (MCP) section: 24 tools now return a preview with `confirmation_token` first; `schedule_update`, `schedule_cancel`, `nfe_correct` and `nfe_settings_update` joined the list. Another token or changed arguments return `CONFIRMATION_INVALID`. Third-party text in MCP results is listed in `_meta["arquivix/untrusted_fields"]`; treat it as data. MCP-only change: REST contract and SDK code unchanged.
- README (en/pt-BR): "First invoice in 5 steps" block for MCP agents. Call `company_fiscal_status` first and follow its new `next_step` (`{ code, message, tools }`, `null` only when nothing is pending; codes `company_blocked`, `company_setup_incomplete`, `certificate_missing`, `certificate_expired`, `invoice_in_review`, `service_code_missing`, `ready_first_invoice`; not in `company_list`/`company_get`; NFS-e only). Also fixes a missing comma in the confirmation paragraph.

## 0.9.0 (2026-12-17)

REST contract unchanged (0.8.0, 150 operations).

### Added

- Webhook signature with timestamp, `ArquivixWebhooks.VerifySignatureV1(rawBody, timestamp, signature, secret, tolerance, now)` and `DefaultTolerance`. The verifier checks `X-Arquivix-Timestamp` and `X-Arquivix-Signature-V1: v1=<hex>`, the HMAC-SHA256 of `<timestamp>.<raw body>`. It rejects a timestamp more than 5 minutes (300 s, adjustable) away from the clock in either direction, a header outside `v1=` + 64 lowercase hex, and compares in constant time. Tested with the shared vector (`whsec_test_123`, timestamp `1797528000`).

### Deprecated

- `ArquivixWebhooks.VerifySignature` (`[Obsolete]`): `X-Arquivix-Signature: sha256=<hex>` signs the body only, with no timestamp, so it does not stop replays. The API keeps sending it until 2027-06-30; move to the v1 verifier.

### Docs

- README (en and pt-BR): the AI agents (MCP) section now covers the three ways to connect: sign in with the account (OAuth), the API key in the `Authorization: Bearer` or `X-API-Key` header (never in the URL; start with the test key) and the local program `npx -y arquivix-notas-mcp`. Server name `arquivix`; config for each assistant at <https://notas.arquivix.com/en/connect>.
- README (en and pt-BR): the AI agents (MCP) section now says the agent confirms an action with `confirm: true` plus the `confirmation_token` from the preview, after the person's yes (MCP server change of 2026-12-17; REST contract 0.8.0 and types unchanged).
- README (en and pt-BR): the webhook verification example uses the v1 verifier; the pt-BR README gains that section.

## 0.8.0 (2026-12-04)

Follows the public API contract of `spec/openapi.json` (150 operations; `info.version` 0.8.0). Every change is additive.

### Added

- `IntegrationConnections.UpdateAsync(id, issueOnPayment)` (`PATCH /integrations/connections/{id}`): `false` (the default for a new connection) marks as paid the authorized NFS-e already issued and never issues; `true` issues an invoice per paid sale. Turning it on in live answers `409 ERROR_INTEGRATION_ISSUE_ON_PAYMENT_LOCKED` (Test only for now, Production coming soon). `IntegrationConnectionCreateParams.IssueOnPayment` too.
- `IntegrationConnection.IssueOnPayment` and `.CredentialHints` (last 4 characters of each secret you gave, null when shorter than 12; a secret is never returned whole).
- `IntegrationOperation.PaymentMatch` (`matched`, `already_paid`, `ambiguous`, `unmatched`, `undone` or null; an open string) and `.PaidInvoiceId`.
- `client.IntegrationPayments.ListUnmatchedAsync(environment, limit)` (`GET /integrations/payments/unmatched`): payments that marked no invoice, typed `IntegrationUnmatchedPayment` with `Candidates` (`IntegrationPaymentCandidate`).
- `IntegrationOperations.MatchPaymentAsync(id, invoiceId)` (`POST /integrations/operations/{id}/match`). `IntegrationPaymentErrorCodes`: `409 ERROR_INTEGRATION_ISSUE_ON_PAYMENT_LOCKED`, `ERROR_PAYMENT_NOT_PENDING`, `ERROR_PAYMENT_INVOICE_INVALID`, `ERROR_PAYMENT_INVOICE_ALREADY_PAID`, `ERROR_OPERATION_IS_PAYMENT` (`Resolve` and `CompleteCustomer` of a payment).

### Changed

- `spec/openapi.json` follows the API contract 0.8.0.

## 0.7.0 (2026-12-04)

Follows the public API contract of `spec/openapi.json` (147 operations; `info.version` 0.7.0). Every change is additive.

### Added

- Due date and reminder per NFS-e: `Invoices.SetPaymentTermsAsync(id, dueDate, reminder)` returns the `Invoice`; codes in `PaymentTermsErrorCodes` (`PUT /invoices/{id}/payment-terms`, body `{dueDate, reminder}`, both required and nullable: null removes the date or follows the company reminder). Errors `409 ERROR_INVOICE_NOT_PAYABLE` and `422 ERROR_PAYMENT_DUE_DATE_INVALID`.
- `Invoice.PaymentDueDate` (YYYY-MM-DD) and `Invoice.PaymentReminder` (true, false or null).
- `InvoiceListParams.Payment` (`receivable`, `viewed`, `paid`; NFS-e only) and `InvoiceOverviewCounts.Receivable`.
- `InvoicePix.Unavailable` (`InvoicePixUnavailable`: `Code`, `Message`): why a note goes without a Pix when the amount the customer pays is in doubt.
- INSS withholding of the service tax profiles (Simples Nacional Anexo IV): `InssWithholding`, `InssWithholdingService` and `InssWithholdingWaiver` on `ServiceTaxProfile` and on the create and update params.
- `RevenueSummary.ProximoDas` (`RevenueNextDas?`): the next DAS-MEI of a MEI (`Vencimento` YYYY-MM-DD, `Competencia` YYYY-MM, `AdiadoPor` `sábado` | `domingo` | `feriado nacional` | null). Null outside the MEI.
- `RevenueSummary.LimiteBase` (`producao`): the limit fields count only production (`live`) notes.
- `ExplainedError.Tela` (panel screen to fix it) and `ExplainedError.OndeCorrigir`; `Acao` may be `falar_com_suporte`.

### Changed

- The vendored contract follows the API again (`info.version` 0.7.0, 147 operations): `MunicipalityAgreement` status may be `no_national_issuer` (the municipality is not set up for the national issuers, E0039), and the descriptions of the calculation `pendencias` and of the agreement status were updated. The SDK keeps any status it does not know yet as it came. The contract notes `spec/CHANGELOG.md` and `spec/README.md` were added.

### Fixed

- `BillingErrorCodes.NoPlanAssigned`, `CompanyErrorCodes.DpsNumberBelowCurrent` and `ImportErrorCodes.PackageTooLarge` now hold the code the API answers, with the `ERROR_` prefix (`ERROR_NO_PLAN_ASSIGNED`, `ERROR_DPS_NUMBER_BELOW_CURRENT`, `ERROR_PACKAGE_TOO_LARGE`); comparing `Error.Code` with the old values never matched.
- Docs and XML comments cite error codes with the `ERROR_` prefix.

### Docs

- README: "AI agents (MCP)" section with the one-line connection for Claude Code and Cursor, a sample prompt and the link to the prompt recipes.

## 0.6.0 (2026-12-03)

Follows the public API contract of `spec/openapi.json` (146 operations; `info.version` 0.6.0).

### Added

- Payment reminder: `Companies.GetPaymentReminderAsync|SetPaymentReminderAsync` (`/companies/{id}/payment-reminder`), `PaymentReminder`, `SetPaymentReminderParams` (`ReplyTo = null` sends an explicit null).
- Push: `Devices.RegisterAsync|DeleteAsync` (`/devices`) and `NotificationPreferences.GetAsync|UpdateAsync` (`/notification-preferences`). They need a person's session; an API key gets `403 ERROR_USER_REQUIRED`.
- Imported NFS-e, read only: `ExternalInvoices.ListAsync|IterateAsync|GetAsync` (`/external-invoices`, filters `companyId`, `direction`, `year`), `ExternalInvoice`.
- `Invoices.OverviewAsync(period, source)` and `InvoiceOverview.Source`.
- `Companies.RevenueSummaryAsync(id, year, origem)`, `RevenueSummary.Origem|FaturadoPorOrigem`.
- `PaymentReminderErrorCodes`, `PushErrorCodes`, `ExternalInvoiceErrorCodes`: `ERROR_PAYMENT_REMINDER_DAYS_INVALID`, `ERROR_PAYMENT_REMINDER_REPLY_TO_INVALID`, `ERROR_DEVICE_NOT_FOUND`, `ERROR_USER_REQUIRED`, `ERROR_EXTERNAL_INVOICE_READ_ONLY`.

### Changed

- `InvoiceOverview.RecentInvoices` is now a list of `OverviewRecentInvoice`: the overview mixes full NFS-e with short NF-e/NFC-e and imported lines (amount as decimal text, possibly null). Fields outside the common ones are in `Extra`.
- `OverviewAsync` and `RevenueSummaryAsync` got a new optional parameter before the `CancellationToken`: a caller that passed the token by position must name it (`ct:`) and recompile.

## 0.5.0 (2026-12-03)

Follows the public API contract of `spec/openapi.json` (138 operations, 51 webhook events; `info.version` 0.5.0).

### Added

- Revenue summary: `excesso` (`ate_20`, `acima_20` or null), `excesso_efeito` and `aviso_ano_anterior` (Portuguese text or null) for a MEI above the limit (LC 123/2006, art. 18-A, §7º); all three are null outside the MEI.
- Pix, static by the company key, with no automatic reconciliation (a note is marked paid by hand): `Companies.GetPixKeyAsync|SetPixKeyAsync|DeletePixKeyAsync` (`/companies/{id}/pix-key`), `Invoices.PixAsync|MarkPaidAsync|UnmarkPaidAsync` (`GET /invoices/{id}/pix`, `POST` and `DELETE /invoices/{id}/paid`).
- E-mail preferences (`GET`/`PUT /email-preferences`, `dasMeiReminder`): `EmailPreferences.GetAsync|UpdateAsync`.
- Invoice fields: `Invoice.ViewedAt|PaidAt|ExplainedError`, `InvoiceOverviewCounts.Viewed|Paid`, `InvoiceCalculation.Pendencias`.
- Webhook event `nfse.invoice.viewed`.

### Changed

- `ServiceCodes.SuggestAsync` is part of the contract now; it is no longer a preview.

## 0.4.0

SDK for the API contract 0.4.0 (129 operations, vendored at `spec/openapi.json`).

### Added

- `Companies.RevenueSummaryAsync(id, year)` (`companies_revenueSummary`): revenue of the year against the MEI or Simples Nacional limit, typed as `RevenueSummary`.
- NF-e and NFC-e (homologação): `Companies.GetNfeSettingsAsync/UpdateNfeSettingsAsync`, `Invoices.CreateNfeAsync`, `ValidateAsync`, `GetByExternalIdAsync`, `ResubmitAsync`, `CorrectAsync`, `DiscardAsync`, `SyncAsync`, `EventXmlAsync`, `PdfAsync(id, layout)`, `NumberingAsync`, `NumberGapsAsync`, `CreateInutilizationAsync`, `ListInutilizationsAsync`, `InutilizationXmlAsync`.
- CT-e (homologação): `client.Cte` with readiness, create, list, iterate, get, resubmit, cancel, correct, discard, sync, events, event XML, PDF and XML.
- `Certificates.ProcuradorAsync`, `DpsSequence.CheckAsync/ConfirmAsync`, `IntegrationOperations.ListPendingAsync/GetAsync/IgnoreAsync/ResolveAsync`.
- New filters: `InvoiceListParams.Type/Origin`, `ScheduleListParams.Type`, `Schedules.ListRunsAsync(..., type)`, `ServiceFavorites.ListAsync(companyId, kind)`, `WebhookDeliveryListParams.InvoiceId/DocumentId/EventType/Status`.
- `WebhookEvents.All` has the 50 events of the contract.
- Preview: `client.ServiceCodes.SuggestAsync(q, companyId)` (`GET /service-codes/suggest`), outside the coverage table until it enters the published contract.
- README.pt-BR.md; README install line fixed to `Arquivix.Nfse`.

### Notes

- NF-e and CT-e documents are returned as `JsonElement`; the small schemas are typed records.

## 0.3.0

SDK for the API contract 0.3.0 (94 operations, vendored at `spec/openapi.json`; also at <https://notas.arquivix.com/openapi.json>).

### Breaking

- `Invoices.CreateAsync` now returns `Result<InvoiceCreateResult>`: read `.Invoice` for an immediate invoice or `.Schedule` when `Options.Type` is `SCHEDULE` or `RECURRING` (the API answers a schedule, not an invoice).
- Plan slugs are `free`, `solo`, `equipe`, `empresa`, `escala` (`developer`, `growth`, `scale`, `volume` are gone). Treat the slug as an open string.
- `CreditBalance`: removed `TenantId`, `OverageUnits`, `OverageAmountCents`; added `PlanRemaining`, `AvulsoBalance`. `Balance` and `HardLimit` are `int`.
- `BillingUsage`: removed `OverageUnits`, `OverageAmountCents`; added `AvulsoBalance`. `BillingSubscription` gained `StripePortalAvailable`, `StripeSubscription`, `PixSubscription`. `GET /billing/plan` answers `404 ERROR_NO_PLAN_ASSIGNED` without a plan.
- `CreditTransaction.Amount` is `int`; new `Metadata`.
- `InvoiceCustomerInput.TaxId` is optional (use `Foreign` for a customer outside Brazil).
- `WebhookTestResult` is now `{ Sent, Error, StatusCode }`; `WebhookDelivery.ResponseBody` is a `string`.
- `Invoices.SendEmailAsync(id, idempotencyKey, email, ct)`: the new `email` parameter comes before `ct`.
- A test key can no longer reach live webhooks (`Webhook.Environment`), and webhook URLs that resolve to private networks are refused (API behavior, documented).

### Contract fixes

- Public plan prices: `Plans.ListAsync` (`GET /plans`, new `cycle` parameter) and `Plans.GetAsync` (`GET /plans/{slug}`) need no API key and are part of the contract (`PlanPrice`: `Slug`, `Name`, `MonthlyAllowance`, `BasePriceCents`, `MonthlyEquivalentCents`, `ChargeTotalCents`, `Currency`; it replaces `PlanQuote`). `Plans.GetAsync(slug, cycle, ct)`: `cycle` comes before `ct`.
- `PackageSummary.Total` (`InvoicePackage.SummaryAsync`) is a `string` decimal such as `"1234.50"`, no longer a number.
- `CompanyUpdateParams.TaxId` is removed: the CNPJ cannot be changed.
- `InvoiceCalculation.Classification`, `Applicability` and `Calculation` are `JsonElement?` (may be null). Company, invoice email/cancellation/portal fields and `Webhook.Environment` accept null.
- `InvoiceBatchError.Details` is an array of issues or an object. `NfseNumber`, `DpsNumber` and `DpsSequence.LastNumber` are 64-bit integers.
- `Invoices.SendEmailAsync` and `Imports.EmitAsync` send no body when there is nothing to send.

### Added


- Customers (`Customers.SearchAsync/IterateAsync/GetAsync/UpdateAsync/DeleteAsync`), `Cnpj.LookupAsync`, `ServiceFavorites`.
- `AccountantPackage`, `InvoicePackage` (summary and ZIP download), `DpsSequence`, `FiscalProfiles`, `ServiceTaxProfiles`, `FiscalPortal.StatusAsync`.
- `Schedules` (list, get, update, pause, resume, cancel, runs).
- `Imports` (multipart upload, list, get, emit, rows, update row, discard, CSV template and errors).
- `Integrations`, `IntegrationConnections`, `IntegrationOperations`.
- `Invoices.SubstituteAsync`, `OverviewAsync`, `ReviewAsync`; `InvoiceListParams.CustomerTaxId`; optional email destination on `SendEmailAsync`.
- `Credits.PreviewPurchaseAsync` (`GET /credits/purchase/preview?units=N`).
- Invoice fields: `SubstitutesInvoiceId`, `SubstitutionDescription`, `PortalFlag`, `PurchaseOrder`, `Notes`, recurrence options, foreign customers; company `MunicipalityAgreement`, `SimplesRate`, `SimplesIssRate`, `Warnings`.
- Webhook event `nfse.invoice.taker_rejected` (12 events).
- `OpenApiCoverageTests`: fails when an operation of `spec/openapi.json` has no method.
- CI checks formatting (`dotnet format --verify-no-changes`).

### Notes

- `Plans` (public price catalog) is not part of the 0.3.0 contract; it is kept unchanged.

## 0.2.0

Companies, certificates, invoices (batch, cancel), webhooks, credits, billing, plans and health.

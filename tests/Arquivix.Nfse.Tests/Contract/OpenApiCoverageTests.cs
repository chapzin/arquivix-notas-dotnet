using System.Reflection;
using System.Text.Json;

namespace Arquivix.Nfse.Tests.Contract;

/// <summary>
/// Loads the vendored contract (<c>spec/openapi.json</c>) and asserts that every operationId is implemented.
/// When the API contract changes, copy the new file to <c>spec/openapi.json</c>: a new operation fails
/// this test until it gets a method here.
/// </summary>
public class OpenApiCoverageTests
{
    /// <summary>operationId to (Client.Resource.Method, "VERB /path").</summary>
    private static readonly Dictionary<string, (string Method, string Route)> Implemented = new()
    {
        ["accountantPackage_get"] = ("AccountantPackage.GetAsync", "GET /companies/{companyId}/accountant-package"),
        ["accountantPackage_listSends"] = ("AccountantPackage.ListSendsAsync", "GET /companies/{companyId}/accountant-package/sends"),
        ["accountantPackage_send"] = ("AccountantPackage.SendAsync", "POST /companies/{companyId}/accountant-package/send"),
        ["accountantPackage_update"] = ("AccountantPackage.UpdateAsync", "PUT /companies/{companyId}/accountant-package"),
        ["billing_getPlan"] = ("Billing.PlanAsync", "GET /billing/plan"),
        ["billing_getUsage"] = ("Billing.UsageAsync", "GET /billing/usage"),
        ["certificates_list"] = ("Certificates.ListAsync", "GET /companies/{companyId}/certificates"),
        ["certificates_revoke"] = ("Certificates.RemoveAsync", "DELETE /companies/{companyId}/certificates/{certId}"),
        ["certificates_upload"] = ("Certificates.UploadAsync", "POST /companies/{companyId}/certificates"),
        ["cnpj_lookup"] = ("Cnpj.LookupAsync", "GET /cnpj/{cnpj}"),
        ["companies_create"] = ("Companies.CreateAsync", "POST /companies"),
        ["companies_delete"] = ("Companies.RemoveAsync", "DELETE /companies/{id}"),
        ["companies_get"] = ("Companies.GetAsync", "GET /companies/{id}"),
        ["companies_list"] = ("Companies.ListAsync", "GET /companies"),
        ["companies_update"] = ("Companies.UpdateAsync", "PATCH /companies/{id}"),
        ["credits_getBalance"] = ("Credits.BalanceAsync", "GET /credits"),
        ["credits_listHistory"] = ("Credits.HistoryAsync", "GET /credits/history"),
        ["credits_listPlans"] = ("Credits.PlansAsync", "GET /credits/plans"),
        ["credits_previewPurchase"] = ("Credits.PreviewPurchaseAsync", "GET /credits/purchase/preview"),
        ["customers_delete"] = ("Customers.DeleteAsync", "DELETE /customers/{taxId}"),
        ["customers_get"] = ("Customers.GetAsync", "GET /customers/{taxId}"),
        ["customers_search"] = ("Customers.SearchAsync", "GET /customers"),
        ["customers_update"] = ("Customers.UpdateAsync", "PATCH /customers/{taxId}"),
        ["dpsSequence_get"] = ("DpsSequence.GetAsync", "GET /companies/{id}/dps-sequence"),
        ["dpsSequence_set"] = ("DpsSequence.SetAsync", "PUT /companies/{id}/dps-sequence"),
        ["fiscalPortal_status"] = ("FiscalPortal.StatusAsync", "GET /fiscal-portal/status"),
        ["fiscalProfiles_approve"] = ("FiscalProfiles.ApproveAsync", "POST /companies/{id}/fiscal-profile/{profileId}/approve"),
        ["fiscalProfiles_list"] = ("FiscalProfiles.ListAsync", "GET /companies/{id}/fiscal-profile"),
        ["fiscalProfiles_upsert"] = ("FiscalProfiles.UpsertAsync", "PUT /companies/{id}/fiscal-profile"),
        ["health_live"] = ("Health.LiveAsync", "GET /health/live"),
        ["imports_discard"] = ("Imports.DiscardAsync", "DELETE /imports/{id}"),
        ["imports_downloadErrors"] = ("Imports.DownloadErrorsAsync", "GET /imports/{id}/errors.csv"),
        ["imports_downloadTemplate"] = ("Imports.DownloadTemplateAsync", "GET /imports/template"),
        ["imports_emit"] = ("Imports.EmitAsync", "POST /imports/{id}/emit"),
        ["imports_get"] = ("Imports.GetAsync", "GET /imports/{id}"),
        ["imports_list"] = ("Imports.ListAsync", "GET /imports"),
        ["imports_listRows"] = ("Imports.ListRowsAsync", "GET /imports/{id}/rows"),
        ["imports_start"] = ("Imports.StartAsync", "POST /imports"),
        ["imports_updateRow"] = ("Imports.UpdateRowAsync", "PATCH /imports/{id}/rows/{line}"),
        ["integrationConnections_activate"] = ("IntegrationConnections.ActivateAsync", "POST /integrations/connections/{id}/activate"),
        ["integrationConnections_create"] = ("IntegrationConnections.CreateAsync", "POST /integrations/connections"),
        ["integrationConnections_disconnect"] = ("IntegrationConnections.DisconnectAsync", "POST /integrations/connections/{id}/disconnect"),
        ["integrationConnections_get"] = ("IntegrationConnections.GetAsync", "GET /integrations/connections/{id}"),
        ["integrationConnections_list"] = ("IntegrationConnections.ListAsync", "GET /integrations/connections"),
        ["integrationConnections_listEvents"] = ("IntegrationConnections.ListEventsAsync", "GET /integrations/connections/{id}/events"),
        ["integrationConnections_listOperations"] = ("IntegrationConnections.ListOperationsAsync", "GET /integrations/connections/{id}/operations"),
        ["integrationConnections_listRules"] = ("IntegrationConnections.ListRulesAsync", "GET /integrations/connections/{id}/rules"),
        ["integrationConnections_pause"] = ("IntegrationConnections.PauseAsync", "POST /integrations/connections/{id}/pause"),
        ["integrationConnections_replaceRules"] = ("IntegrationConnections.ReplaceRulesAsync", "PUT /integrations/connections/{id}/rules"),
        ["integrationConnections_updateCredentials"] = ("IntegrationConnections.UpdateCredentialsAsync", "PUT /integrations/connections/{id}/credentials"),
        ["integrationConnections_validate"] = ("IntegrationConnections.ValidateAsync", "POST /integrations/connections/{id}/validate"),
        ["integrationOperations_completeCustomer"] = ("IntegrationOperations.CompleteCustomerAsync", "PATCH /integrations/operations/{id}/customer"),
        ["integrationOperations_retry"] = ("IntegrationOperations.RetryAsync", "POST /integrations/operations/{id}/retry"),
        ["integrationOperations_matchPayment"] = ("IntegrationOperations.MatchPaymentAsync", "POST /integrations/operations/{id}/match"),
        ["integrationConnections_update"] = ("IntegrationConnections.UpdateAsync", "PATCH /integrations/connections/{id}"),
        ["integrationPayments_listUnmatched"] = ("IntegrationPayments.ListUnmatchedAsync", "GET /integrations/payments/unmatched"),
        ["integrations_listProviders"] = ("Integrations.ListProvidersAsync", "GET /integrations/providers"),
        ["invoicePackage_download"] = ("InvoicePackage.DownloadAsync", "GET /companies/{companyId}/invoice-package"),
        ["invoicePackage_summary"] = ("InvoicePackage.SummaryAsync", "GET /companies/{companyId}/invoice-package/summary"),
        ["invoices_calculate"] = ("Invoices.CalculateAsync", "POST /invoices/calculate"),
        ["invoices_cancel"] = ("Invoices.CancelAsync", "POST /invoices/{id}/cancel"),
        ["invoices_create"] = ("Invoices.CreateAsync", "POST /invoices"),
        ["invoices_createBatch"] = ("Invoices.CreateBatchAsync", "POST /invoices/batches"),
        ["invoices_createDownloadUrl"] = ("Invoices.DownloadUrlAsync", "POST /invoices/{id}/download-url"),
        ["invoices_downloadPdf"] = ("Invoices.PdfAsync", "GET /invoices/{id}/pdf"),
        ["invoices_downloadXml"] = ("Invoices.XmlAsync", "GET /invoices/{id}/xml"),
        ["invoices_get"] = ("Invoices.GetAsync", "GET /invoices/{id}"),
        ["invoices_list"] = ("Invoices.ListAsync", "GET /invoices"),
        ["invoices_listEvents"] = ("Invoices.EventsAsync", "GET /invoices/{id}/events"),
        ["invoices_overview"] = ("Invoices.OverviewAsync", "GET /invoices/overview"),
        ["invoices_review"] = ("Invoices.ReviewAsync", "POST /invoices/review"),
        ["invoices_sendEmail"] = ("Invoices.SendEmailAsync", "POST /invoices/{id}/email"),
        ["invoices_substitute"] = ("Invoices.SubstituteAsync", "POST /invoices/{id}/substitute"),
        ["plans_get"] = ("Plans.GetAsync", "GET /plans/{slug}"),
        ["plans_list"] = ("Plans.ListAsync", "GET /plans"),
        ["schedules_cancel"] = ("Schedules.CancelAsync", "POST /schedules/{id}/cancel"),
        ["schedules_get"] = ("Schedules.GetAsync", "GET /schedules/{id}"),
        ["schedules_list"] = ("Schedules.ListAsync", "GET /schedules"),
        ["schedules_listRuns"] = ("Schedules.ListRunsAsync", "GET /schedules/{id}/runs"),
        ["schedules_pause"] = ("Schedules.PauseAsync", "POST /schedules/{id}/pause"),
        ["schedules_resume"] = ("Schedules.ResumeAsync", "POST /schedules/{id}/resume"),
        ["schedules_update"] = ("Schedules.UpdateAsync", "PATCH /schedules/{id}"),
        ["serviceFavorites_create"] = ("ServiceFavorites.CreateAsync", "POST /companies/{companyId}/service-favorites"),
        ["serviceFavorites_delete"] = ("ServiceFavorites.DeleteAsync", "DELETE /companies/{companyId}/service-favorites/{favoriteId}"),
        ["serviceFavorites_list"] = ("ServiceFavorites.ListAsync", "GET /companies/{companyId}/service-favorites"),
        ["serviceTaxProfiles_approve"] = ("ServiceTaxProfiles.ApproveAsync", "POST /companies/{id}/service-tax-profiles/{serviceId}/approve"),
        ["serviceTaxProfiles_create"] = ("ServiceTaxProfiles.CreateAsync", "POST /companies/{id}/service-tax-profiles"),
        ["serviceTaxProfiles_delete"] = ("ServiceTaxProfiles.DeleteAsync", "DELETE /companies/{id}/service-tax-profiles/{serviceId}"),
        ["serviceTaxProfiles_list"] = ("ServiceTaxProfiles.ListAsync", "GET /companies/{id}/service-tax-profiles"),
        ["serviceTaxProfiles_update"] = ("ServiceTaxProfiles.UpdateAsync", "PATCH /companies/{id}/service-tax-profiles/{serviceId}"),
        ["webhookDeliveries_list"] = ("Webhooks.Deliveries.ListAsync", "GET /webhooks/deliveries"),
        ["webhookDeliveries_retry"] = ("Webhooks.Deliveries.RetryAsync", "POST /webhooks/deliveries/{id}/retry"),
        ["webhookDeliveries_stats"] = ("Webhooks.Deliveries.StatsAsync", "GET /webhooks/deliveries/stats"),
        ["webhooks_create"] = ("Webhooks.CreateAsync", "POST /webhooks"),
        ["webhooks_delete"] = ("Webhooks.RemoveAsync", "DELETE /webhooks/{id}"),
        ["webhooks_list"] = ("Webhooks.ListAsync", "GET /webhooks"),
        ["webhooks_test"] = ("Webhooks.TestAsync", "POST /webhooks/{id}/test"),
        ["certificates_procurador"] = ("Certificates.ProcuradorAsync", "GET /companies/{companyId}/certificates/procurador"),
        ["companies_getNfeSettings"] = ("Companies.GetNfeSettingsAsync", "GET /companies/{id}/nfe-settings"),
        ["companies_getPixKey"] = ("Companies.GetPixKeyAsync", "GET /companies/{id}/pix-key"),
        ["companies_setPixKey"] = ("Companies.SetPixKeyAsync", "PUT /companies/{id}/pix-key"),
        ["companies_deletePixKey"] = ("Companies.DeletePixKeyAsync", "DELETE /companies/{id}/pix-key"),
        ["emailPreferences_get"] = ("EmailPreferences.GetAsync", "GET /email-preferences"),
        ["emailPreferences_update"] = ("EmailPreferences.UpdateAsync", "PUT /email-preferences"),
        ["companies_getPaymentReminder"] = ("Companies.GetPaymentReminderAsync", "GET /companies/{id}/payment-reminder"),
        ["companies_setPaymentReminder"] = ("Companies.SetPaymentReminderAsync", "PUT /companies/{id}/payment-reminder"),
        ["devices_register"] = ("Devices.RegisterAsync", "POST /devices"),
        ["devices_delete"] = ("Devices.DeleteAsync", "DELETE /devices/{id}"),
        ["notificationPreferences_get"] = ("NotificationPreferences.GetAsync", "GET /notification-preferences"),
        ["notificationPreferences_update"] = ("NotificationPreferences.UpdateAsync", "PUT /notification-preferences"),
        ["externalInvoices_list"] = ("ExternalInvoices.ListAsync", "GET /external-invoices"),
        ["externalInvoices_get"] = ("ExternalInvoices.GetAsync", "GET /external-invoices/{id}"),
        ["invoices_getPix"] = ("Invoices.PixAsync", "GET /invoices/{id}/pix"),
        ["invoices_markPaid"] = ("Invoices.MarkPaidAsync", "POST /invoices/{id}/paid"),
        ["invoices_setPaymentTerms"] = ("Invoices.SetPaymentTermsAsync", "PUT /invoices/{id}/payment-terms"),
        ["invoices_unmarkPaid"] = ("Invoices.UnmarkPaidAsync", "DELETE /invoices/{id}/paid"),
        ["serviceCodes_suggest"] = ("ServiceCodes.SuggestAsync", "GET /service-codes/suggest"),
        ["companies_revenueSummary"] = ("Companies.RevenueSummaryAsync", "GET /companies/{id}/revenue-summary"),
        ["companies_updateNfeSettings"] = ("Companies.UpdateNfeSettingsAsync", "PUT /companies/{id}/nfe-settings"),
        ["cte_cancel"] = ("Cte.CancelAsync", "POST /cte/{id}/cancel"),
        ["cte_correct"] = ("Cte.CorrectAsync", "POST /cte/{id}/correction"),
        ["cte_create"] = ("Cte.CreateAsync", "POST /cte"),
        ["cte_discard"] = ("Cte.DiscardAsync", "POST /cte/{id}/discard"),
        ["cte_downloadEventXml"] = ("Cte.EventXmlAsync", "GET /cte/{id}/events/{eventId}/xml"),
        ["cte_downloadPdf"] = ("Cte.PdfAsync", "GET /cte/{id}/pdf"),
        ["cte_downloadXml"] = ("Cte.XmlAsync", "GET /cte/{id}/xml"),
        ["cte_get"] = ("Cte.GetAsync", "GET /cte/{id}"),
        ["cte_list"] = ("Cte.ListAsync", "GET /cte"),
        ["cte_listEvents"] = ("Cte.EventsAsync", "GET /cte/{id}/events"),
        ["cte_readiness"] = ("Cte.ReadinessAsync", "GET /cte/readiness"),
        ["cte_resubmit"] = ("Cte.ResubmitAsync", "PUT /cte/{id}"),
        ["cte_sync"] = ("Cte.SyncAsync", "POST /cte/{id}/sync"),
        ["dpsSequence_check"] = ("DpsSequence.CheckAsync", "POST /companies/{id}/dps-sequence/check"),
        ["dpsSequence_confirm"] = ("DpsSequence.ConfirmAsync", "POST /companies/{id}/dps-sequence/confirm"),
        ["integrationOperations_get"] = ("IntegrationOperations.GetAsync", "GET /integrations/operations/{id}"),
        ["integrationOperations_ignore"] = ("IntegrationOperations.IgnoreAsync", "POST /integrations/operations/{id}/ignore"),
        ["integrationOperations_listPending"] = ("IntegrationOperations.ListPendingAsync", "GET /integrations/operations"),
        ["integrationOperations_resolve"] = ("IntegrationOperations.ResolveAsync", "POST /integrations/operations/{id}/resolve"),
        ["invoices_correct"] = ("Invoices.CorrectAsync", "POST /invoices/{id}/corrections"),
        ["invoices_createInutilization"] = ("Invoices.CreateInutilizationAsync", "POST /invoices/inutilizations"),
        ["invoices_discard"] = ("Invoices.DiscardAsync", "POST /invoices/{id}/discard"),
        ["invoices_downloadEventXml"] = ("Invoices.EventXmlAsync", "GET /invoices/{id}/events/{eventId}/xml"),
        ["invoices_downloadInutilizationXml"] = ("Invoices.InutilizationXmlAsync", "GET /invoices/inutilizations/{id}/xml"),
        ["invoices_getByExternalId"] = ("Invoices.GetByExternalIdAsync", "GET /invoices/external/{externalId}"),
        ["invoices_listInutilizations"] = ("Invoices.ListInutilizationsAsync", "GET /invoices/inutilizations"),
        ["invoices_numberGaps"] = ("Invoices.NumberGapsAsync", "GET /invoices/number-gaps"),
        ["invoices_numbering"] = ("Invoices.NumberingAsync", "GET /invoices/numbering"),
        ["invoices_resubmit"] = ("Invoices.ResubmitAsync", "PUT /invoices/{id}"),
        ["invoices_sync"] = ("Invoices.SyncAsync", "POST /invoices/{id}/sync"),
        ["invoices_validate"] = ("Invoices.ValidateAsync", "POST /invoices/validate"),
    };

    private static Dictionary<string, string> LoadSpec(out string version)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "spec", "openapi.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        version = doc.RootElement.GetProperty("info").GetProperty("version").GetString()!;
        var routes = new Dictionary<string, string>();
        foreach (var pathItem in doc.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in pathItem.Value.EnumerateObject())
            {
                if (operation.Name == "parameters")
                {
                    continue;
                }

                routes[operation.Value.GetProperty("operationId").GetString()!] =
                    $"{operation.Name.ToUpperInvariant()} {pathItem.Name}";
            }
        }

        return routes;
    }

    [Fact]
    public void The_vendored_contract_is_0_6_0()
    {
        LoadSpec(out var version);
        Assert.Equal("0.8.0", version);
    }

    [Fact]
    public void Every_operation_of_the_contract_has_a_method()
    {
        var spec = LoadSpec(out _);

        Assert.Empty(spec.Keys.Except(Implemented.Keys).OrderBy(x => x));
        Assert.Empty(Implemented.Keys.Except(spec.Keys).OrderBy(x => x));
        Assert.Equal(150, spec.Count);
    }

    [Fact]
    public void Each_mapped_route_matches_the_contract()
    {
        var spec = LoadSpec(out _);

        foreach (var (operationId, entry) in Implemented)
        {
            Assert.True(spec[operationId] == entry.Route, $"{operationId}: contract says {spec[operationId]}");
        }
    }

    [Fact]
    public void Each_mapped_method_exists_on_the_client()
    {
        foreach (var (operationId, entry) in Implemented)
        {
            var parts = entry.Method.Split('.');
            var type = typeof(ArquivixClient);
            foreach (var part in parts[..^1])
            {
                var property = type.GetProperty(part, BindingFlags.Public | BindingFlags.Instance);
                Assert.True(property is not null, $"{operationId}: no property {part} on {type.Name}");
                type = property!.PropertyType;
            }

            var method = type.GetMethod(parts[^1], BindingFlags.Public | BindingFlags.Instance);
            Assert.True(method is not null, $"{operationId}: no method {entry.Method}");
        }
    }
}

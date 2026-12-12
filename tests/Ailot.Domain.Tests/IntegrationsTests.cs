namespace Ailot.Domain.Tests;

public class IntegrationsTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ApiClient_Constructor_GeneratesKey()
    {
        var client = new ApiClient("Glazov AI", "Glazov AI", NowUtc);

        Assert.StartsWith("ail_", client.ApiKey, StringComparison.Ordinal);
        Assert.True(client.IsActive);
        Assert.Contains("…", client.MaskedKey);
    }

    [Fact]
    public void ApiClient_RotateKey_ChangesKey()
    {
        var client = new ApiClient("Glazov AI", "Glazov AI", NowUtc);
        var before = client.ApiKey;

        client.RotateKey();

        Assert.NotEqual(before, client.ApiKey);
    }

    [Fact]
    public void WebhookSubscription_RequiresHttps()
    {
        Assert.Throws<ArgumentException>(() =>
            new WebhookSubscription(Guid.NewGuid(), "http://company.ru/hook", "lead.created", NowUtc));
    }

    [Fact]
    public void WebhookSubscription_Constructor_StoresEvents()
    {
        var subscription = new WebhookSubscription(Guid.NewGuid(), "https://company.ru/hook", "lead.created, pilot.status_changed", NowUtc);

        Assert.Contains("lead.created", subscription.Events);
        Assert.True(subscription.IsActive);
    }

    [Fact]
    public void WebhookDelivery_Constructor_StoresPayload()
    {
        var delivery = new WebhookDelivery(Guid.NewGuid(), "lead.created", "{\"event\":\"lead.created\"}", "доставлено (демо)", NowUtc);

        Assert.Contains("lead.created", delivery.Payload);
        Assert.Equal("доставлено (демо)", delivery.Status);
    }

    [Fact]
    public void CrmConnection_ConnectAndSync()
    {
        var connection = new CrmConnection(CrmProvider.Bitrix24, "Битрикс24", NowUtc);

        connection.Connect(NowUtc.AddMinutes(1));
        Assert.Equal(CrmConnectionStatus.Connected, connection.Status);

        connection.MarkSynced(NowUtc.AddMinutes(2));
        Assert.Equal(NowUtc.AddMinutes(2), connection.LastSyncAtUtc);
    }

    [Fact]
    public void CrmConnection_Labels()
    {
        Assert.Equal("amoCRM", CrmConnection.ProviderLabel(CrmProvider.AmoCrm));
        Assert.Equal("1С", CrmConnection.ProviderLabel(CrmProvider.OneC));
        Assert.Equal("подключено", CrmConnection.StatusLabel(CrmConnectionStatus.Connected));
        Assert.Equal("отключено", CrmConnection.StatusLabel(CrmConnectionStatus.Disconnected));
    }

    [Fact]
    public void CrmSyncLog_Constructor_StoresItems()
    {
        var log = new CrmSyncLog(Guid.NewGuid(), "Передано 3 лида", 3, NowUtc);

        Assert.Equal(3, log.Items);
    }

    [Fact]
    public void CrmSyncLog_NegativeItems_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CrmSyncLog(Guid.NewGuid(), "Синк", -1, NowUtc));
    }
}

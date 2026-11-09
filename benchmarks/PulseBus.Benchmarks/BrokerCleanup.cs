using RabbitMQ.Client;

namespace PulseBus.Benchmarks;

// Deletes what each run created, so later runs do not get copies of the messages.
public static class BrokerCleanup
{
    public static async Task RunAsync(BenchSettings settings, RunNames names, string library)
    {
        var factory = new ConnectionFactory
        {
            HostName = settings.Host,
            Port = settings.Port,
            UserName = settings.User,
            Password = settings.Password
        };

        await using var connection = await factory.CreateConnectionAsync();

        if (library == "PulseBus")
        {
            await TryAsync(connection, ch => ch.QueueDeleteAsync(names.PulseBusQueue));
        }
        else
        {
            await TryAsync(connection, ch => ch.QueueDeleteAsync(names.MassTransitQueue));
            await TryAsync(connection, ch => ch.ExchangeDeleteAsync(names.MassTransitQueue));
        }
    }

    // A failed delete closes the channel, so every operation gets its own channel.
    private static async Task TryAsync(IConnection connection, Func<IChannel, Task> action)
    {
        try
        {
            await using var channel = await connection.CreateChannelAsync();
            await action(channel);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  (cleanup warning: {ex.Message})");
        }
    }
}

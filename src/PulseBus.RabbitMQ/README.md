# PulseBus.RabbitMQ

![PulseBus.RabbitMQ Banner](https://raw.githubusercontent.com/ffamaximus/PulseBus/refs/heads/main/Banner.PNG)

A RabbitMQ provider for PulseBus, the minimalistic, extensible, and provider-agnostic messaging abstraction for .NET.

## ✨ Features

*   **Asynchronous Producer and Consumer**: Efficient and asynchronous message handling.
*   **Resilient Connection Handling**: Robust connection management to ensure message delivery.
*   **Manual ACK/NACK**: Granular control over message acknowledgment.
*   **Middleware Pipeline**: Extend and customize message processing.
*   **Idempotency Support**: Prevents duplicate message processing.
*   **Retry Policies**: Configure automatic retries for failed messages.
*   **Metadata & Headers**: Full support for message metadata and custom headers.
*   **Fully Compatible with PulseBus Core**: Seamless integration with the PulseBus ecosystem.

## 📦 Installation

Install the `PulseBus.RabbitMQ` NuGet package:

```bash
dotnet add package PulseBus.RabbitMQ
```

## 🚀 Usage

### Configure PulseBus with RabbitMQ

From `appsettings.json` (section `PulseBus:RabbitMq`):

```json
{ "PulseBus": { "RabbitMq": { "Host": "localhost", "Username": "guest", "Password": "guest" } } }
```

```csharp
services.AddPulseBus(configuration, bus => bus
    .UseRabbitMq()      // reads "PulseBus:RabbitMq"; or .UseRabbitMq(o => { o.Host = "localhost"; ... })
    .AddListeners());   // discovers [Queue] listeners and starts them with the host
```

Options: `Host`, `Port`, `Username`, `Password`, `VirtualHost` (default `/`), `UseTls`, `PublisherConfirms` (default `true`),
`MaxPublishChannels` (default `8`), `Exchange` (optional publish/subscribe) and `ExchangeType` (default `topic`).
Listener settings (`PulseBus:Listeners`) are shared by every provider; see the main PulseBus README.

### Publish a Message

```csharp
await bus.PublishAsync("user.created", new UserCreated { Id = 1 });
```

### Consume a Message

With a listener class (recommended):

```csharp
[Queue("user.created")]
[Prefetch(16)]
[Retry(3, 5)]
[DeadLetter("user.created.dlq")]
public class UserCreatedListener : IMessageHandler<UserCreated>
{
    public Task HandleAsync(UserCreated msg, IMessageContext ctx)
    {
        Console.WriteLine($"User created: {msg.Id}");
        return Task.CompletedTask;   // acked automatically on success
    }
}
```

Or inline:

```csharp
await bus.SubscribeAsync<UserCreated>("user.created", async (msg, ctx) =>
{
    Console.WriteLine($"User created: {msg.Id}");
});
```

## 💖 Support

This project is developed and maintained by **Andrés Mariño**. If you find this library useful, consider supporting its continued development:

- **Bitcoin (BTC):** `bc1p9zqgxghkjhauruhsza9n382e6kp5tpj4xtzu2csv4mypsdtdc4tqvdyg86`
- **Ko-fi:** [![Support Me](https://img.shields.io/badge/Ko--fi-Support%20Me-red?style=flat-square&logo=ko-fi)](https://ko-fi.com/andresdev21)

---

## 📄 License

This project is licensed under the MIT License.

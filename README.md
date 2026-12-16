![PulseBus Banner](https://raw.githubusercontent.com/ffamaximus/PulseBus/refs/heads/main/Banner.PNG)


# 🚌 PulseBus

[![NuGet Version](https://img.shields.io/nuget/v/PulseBus.svg)](https://www.nuget.org/packages/PulseBus/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-blue.svg)

**Fast. Minimal. Universal.**

PulseBus is a lightweight, provider-agnostic messaging abstraction for .NET, designed to unify message publishing and consuming across multiple providers with a focus on **Clean Architecture** and **High Performance**.

---

## 📑 Table of Contents
- [Features](#-features)
- [Installation](#-installation)
- [Quick Start](#-quick-start)
- [Usage](#-usage)
  - [Publishing](#publishing)
  - [Subscribing](#subscribing)
- [Architecture](#-architecture)
- [Supported Providers](#-supported-providers)
- [Support](#-support)
- [License](#-license)

---

## 🚀 Features

- **Unified API:** Single interface to interact with RabbitMQ, SQS, Kafka, etc.
- **Middleware Pipeline:** Extensible pipeline similar to ASP.NET Core.
- **Flexible Serialization:** JSON (System.Text.Json) out of the box; plug any format (MessagePack, Protobuf…) by implementing `IMessageSerializer`.
- **Resilience:** Built-in retry policies and idempotency support.
- **Lightweight:** Zero external dependencies in the core (`PulseBus` package).
- **Extensible:** Easily add new providers through a plugin-based design.

---

## 📦 Installation

Install the base package via NuGet:

```bash
dotnet add package PulseBus
```

Then, add the provider you need:

| Provider | NuGet Package |
| :--- | :--- |
| **RabbitMQ** | `dotnet add package PulseBus.RabbitMQ` |
| **AWS SQS** | `dotnet add package PulseBus.SQS` |
| **Azure Queue** | `dotnet add package PulseBus.AzureQueue` |
| **Kafka** | `dotnet add package PulseBus.Kafka` |

---

## 🧩 Quick Start

Register PulseBus in your dependency injection container (`Program.cs`). Pick **configuration file** or **code** — both work, can be mixed (code overrides the file) and look **the same for every provider**: the `PulseBus` section holds one sub-section per provider (`RabbitMq`, …) plus `Listeners`, shared by all of them.

**From `appsettings.json`:**

```json
{
  "PulseBus": {
    "RabbitMq": {
      "Host": "localhost",
      "Port": 5672,
      "Username": "guest",
      "Password": "guest",
      "VirtualHost": "/"
    }
  }
}
```

```csharp
using PulseBus.Extensions;
using PulseBus.RabbitMQ.Extensions;

builder.Services.AddPulseBus(builder.Configuration, bus => bus
    .UseRabbitMq()      // reads "PulseBus:RabbitMq"
    .AddListeners());   // finds and starts every [Queue] listener in your app (any provider)
```

**In code:**

```csharp
builder.Services.AddPulseBus(bus => bus
    .UseRabbitMq(options =>
    {
        options.Host = "localhost";
        options.Port = 5672;
        options.Username = "guest";
        options.Password = "guest";
        options.VirtualHost = "/";
        options.UseTls = false;
    })
    .AddListeners());
```

### RabbitMQ options

| Option | Default | Description |
| :--- | :--- | :--- |
| `Host`, `Port`, `Username`, `Password`, `UseTls` | — / 5672 | Connection settings. |
| `VirtualHost` | `/` | Virtual host to connect to. When several apps share one broker, give each app its own vhost (and its own user with permissions only on it). |
| `PublisherConfirms` | `true` | The broker confirms every publish. A message that cannot be routed (its queue does not exist) makes `PublishAsync` throw instead of being lost silently. |
| `MaxPublishChannels` | `8` | Channels reused concurrently for publishing. |
| `Exchange` | _(empty)_ | **Optional publish/subscribe.** Empty: point-to-point (message goes to the queue named like the topic). Set (e.g. `"myapp.events"`): messages are published to this exchange and every listener queue gets its own copy. |
| `ExchangeType` | `topic` | Exchange type when `Exchange` is set (`*` and `#` patterns supported). |

---

## 💻 Usage

### Publishing
Send messages asynchronously to any configured bus:

```csharp
private readonly IMessageBus _messageBus;

public UserService(IMessageBus messageBus)
{
    _messageBus = messageBus;
}

await _messageBus.PublishAsync("user.requested", new UserRequested
{
    Email = "andres@example.com",
    Name = "Andrés"
});
```

Message id, correlation id and the W3C `traceparent` are generated or propagated automatically
(publishing from inside a handler keeps the incoming correlation id). To set them yourself:

```csharp
await _messageBus.PublishAsync("post.published", evt, new PublishOptions
{
    MessageId = evt.EventId.ToString(),
    CorrelationId = correlationId,
    Headers = { ["tenant"] = tenantId }
});
```

For tracing, add `.AddSource(PulseBusDiagnostics.SourceName)` to your OpenTelemetry tracer.

### Subscribing
Define listeners with attributes. With `AddListeners()` they are discovered and started with the app — no manual subscription:

```csharp
using PulseBus.Attributes;

[Queue("user.requested")]
[Retry(3, 5)]          // 3 executions in total, 5 seconds apart
[Prefetch(16)]
[DeadLetter("user.requested.dlq")]
public class UserRequestedListener : IMessageHandler<UserRequested>   // the interface is optional
{
    private readonly AppDbContext _db;   // scoped services are fine: one DI scope per message

    public UserRequestedListener(AppDbContext db) => _db = db;

    public Task HandleAsync(UserRequested message, IMessageContext context)
    {
        Console.WriteLine($"Processing {message.Email}");
        return Task.CompletedTask;
    }
}
```

- The listener does not need to be registered in DI (it is created per message, with its dependencies injected).
- `IMessageHandler<T>` is optional: a public `Task HandleAsync(T message, IMessageContext context)` works too. The signature is checked at startup.
- The message is acknowledged automatically when the handler succeeds; calling `context.AcknowledgeAsync()` yourself is also safe.
- If the handler fails (after retries) the error is logged and the message goes to the `[DeadLetter]` queue, if any.
- Without a host (console app) subscribe manually: `await bus.SubscribeListenerAsync<UserRequestedListener, UserRequested>(serviceProvider);` (same settings as `AddListeners()`).

### Publish/subscribe (optional)
With `Exchange` set, several services can receive the same event, each in its own queue:

```csharp
[Queue("feed.post-published", Topic = "post.published")]
public class FeedListener : IMessageHandler<PostPublished> { ... }

[Queue("search.post-published", Topic = "post.published")]
public class SearchIndexListener : IMessageHandler<PostPublished> { ... }
```

Without `Topic`, the queue subscribes to its own name, so `PublishAsync("user.requested", ...)` keeps reaching `[Queue("user.requested")]` exactly as in point-to-point mode.

### Listener settings: same for every provider
Listener settings live in the core, not in the provider, so they are written the same way whether the
bus runs on RabbitMQ or on any other provider. Precedence: **configuration / code > attributes > convention**.
Anything set in an attribute can be overridden per environment, and a listener can be configured without attributes at all:

```json
"PulseBus": {
  "RabbitMq": { "Host": "localhost" },
  "Listeners": {
    "UserRequestedListener": { "Prefetch": 64, "RetryAttempts": 5, "RetryDelaySeconds": 10 },
    "SearchIndexListener":   { "Enabled": false }
  }
}
```

Or in code (runs after the file, so it wins):

```csharp
builder.Services.AddPulseBus(builder.Configuration, bus => bus
    .UseRabbitMq()
    .ConfigureListener<UserRequestedListener>(l => l.Prefetch = 64)
    .AddListeners());
```

| Key | Attribute | Convention |
| :--- | :--- | :--- |
| `Queue` | `[Queue("name")]` | message type name |
| `Topic` | `[Queue("name", Topic = "...")]` | queue name |
| `Prefetch` | `[Prefetch(n)]` | provider default |
| `DeadLetter` | `[DeadLetter("name")]` | none |
| `RetryAttempts`, `RetryDelaySeconds` | `[Retry(attempts, delaySeconds)]` | no retry |
| `Enabled` | — | `true` |

Each provider translates these settings to its broker. When a broker cannot honour one (for example
a `Topic` without publish/subscribe support) the app **fails at startup with a clear message** instead
of misbehaving at runtime. RabbitMQ supports all of them (`Topic` requires `Exchange`).

### Serialization
Messages are serialized as **JSON with System.Text.Json** unless you choose otherwise — nothing to configure.
Property names are written as declared and read case-insensitively (camelCase producers are understood too).

```csharp
// Custom JSON options (naming policy, converters…)
bus.ConfigureJson(json => json.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);

// Any other format: implement IMessageSerializer (Serialize<T> / Deserialize<T>)
bus.UseSerializer(new MyMessagePackSerializer());
```

A message that cannot be deserialized throws `SerializationException`: it is logged, **not retried**, and
goes to the `[DeadLetter]` queue if one is configured.

---
## 🔧 Middlewares
Add middlewares while configuring the bus (`PulseBus.Extensions` package):

```csharp
using PulseBus.Extensions.Extensions;

builder.Services.AddPulseBus(builder.Configuration, bus =>
{
    bus.UseRabbitMq();
    bus.AddDefaultExtensions();   // JSON + exponential retry + in-memory idempotency + logging
    // or pick them one by one:
    // bus.UseExponentialRetry();      // RetryMiddleware with exponential backoff
    // bus.UseInMemoryIdempotency();   // skips duplicated MessageIds
    // bus.UseLogging();               // LoggingMiddleware
    bus.AddListeners();
});
```

A listener with its own `[Retry]` (or `RetryAttempts` in configuration) uses that policy **instead of** the global retry, so retries never multiply.

Custom middleware:
```csharp
public class LoggingMiddleware : IMessageMiddleware
{
    public async Task InvokeAsync(MiddlewareContext context, MiddlewareDelegate next)
    {
        Console.WriteLine($"Processing ... {context.Envelope.MessageId}");
        await next(context);
    }
}
```


---

## 🧱 Architecture

PulseBus is built on solid interfaces that allow you to decouple your business logic from the messaging infrastructure:

*   `IMessageBus`: Main entry point.
*   `IMessageProducer` / `IMessageConsumer`: Transport abstractions.
*   `IMessageMiddleware`: For logging, validation, or telemetry.
*   `IIdempotencyStore`: Integrated duplicate control.

---

## 💖 Support

This project is developed and maintained by **Andrés Mariño**. If you find this library useful, consider supporting its continued development:

- **Bitcoin (BTC):** `bc1p9zqgxghkjhauruhsza9n382e6kp5tpj4xtzu2csv4mypsdtdc4tqvdyg86`
- **Ko-fi:** [![Support Me](https://img.shields.io/badge/Ko--fi-Support%20Me-red?style=flat-square&logo=ko-fi)](https://ko-fi.com/andresdev21)

---

## 📝 License

This project is licensed under the **MIT License**. See the [LICENSE](LICENSE) file for details.

---

Made with ❤️ for the .NET community

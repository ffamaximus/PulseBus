# Benchmark: PulseBus vs MassTransit (RabbitMQ)

Compara las dos librerías sobre el mismo RabbitMQ, el mismo mensaje y la misma configuración.

## Ejecutar

```bash
docker compose -f benchmarks/docker-compose.yml up -d
dotnet run -c Release -f net11.0 --project benchmarks/PulseBus.Benchmarks   # o -f net10.0
```

Opciones (todas opcionales):

| Opción | Por defecto | Qué es |
| :--- | :--- | :--- |
| `--messages` | 50000 | Mensajes del escenario de throughput |
| `--payload` | 256 | Tamaño del payload en bytes |
| `--publish-concurrency` | 16 | Publicaciones simultáneas |
| `--consumer-concurrency` | 1 | Mensajes procesados a la vez por MassTransit (ver "Concurrencia del consumidor") |
| `--prefetch` | 100 | Prefetch de ambos consumidores |
| `--runs` | 3 | Corridas medidas (más una de calentamiento que se descarta) |
| `--latency-rate` / `--latency-seconds` | 1000 / 10 | Ritmo y duración del escenario de latencia |
| `--library` | all | `all`, `pulsebus` o `masstransit` |
| `--scenario` | all | `all`, `throughput` o `latency` |
| `--host` `--port` `--user` `--password` | localhost 5672 bench bench | Conexión a RabbitMQ |

El resultado se imprime en consola y se guarda en `results/benchmark-<fecha>.md` junto al ejecutable.

## Qué se mide

- **Throughput:** se publican N mensajes con concurrencia fija.
  - *Publish:* mensajes por segundo hasta que el broker confirmó el último.
  - *End-to-end:* mensajes por segundo hasta que el consumidor recibió el último.
  - *Allocated KB/msg* y recolecciones de GC del proceso, que contiene tanto al publicador como al consumidor.
- **Latencia:** un solo publicador a ritmo fijo, sin acumular cola. Mide el tiempo entre el envío y la recepción (p50, p95, p99, máximo). Ambos extremos están en el mismo proceso, así que se usa el mismo reloj.
- Cada corrida usa colas nuevas que se borran al terminar. El orden de las librerías se alterna en cada corrida y se reporta la mediana.

## Mismas condiciones para las dos

| | PulseBus | MassTransit |
| :--- | :--- | :--- |
| Versión | este repo (1.2.x) | 8.5.12 (última Apache-2.0) |
| Cliente RabbitMQ | RabbitMQ.Client 7.2.2 | RabbitMQ.Client 7.2.2 |
| Publisher confirms | sí | sí (por defecto) |
| Mensajes persistentes, cola durable | sí | sí |
| Publicación | exchange `topic` + binding | exchange por tipo de mensaje + binding |
| Serialización | System.Text.Json | System.Text.Json (con su sobre/envelope, por defecto) |
| Consumidor | registrado Scoped, un scope por mensaje | `AddConsumer` (Scoped) |
| Prefetch | `--prefetch` | `--prefetch` |
| Runtime | .NET 10 o .NET 11 (`-f`), Server GC, Release | igual |

Cada una se usa con su configuración por defecto salvo lo indicado. MassTransit agrega un sobre JSON con metadatos y PulseBus no; esa diferencia es parte de lo que se compara.

### Concurrencia del consumidor
Hoy el consumidor de PulseBus procesa **un mensaje a la vez por cola** (el valor por defecto de RabbitMQ.Client).
MassTransit, por defecto, procesa tantos mensajes en paralelo como su prefetch. Para comparar en igualdad,
el benchmark fija MassTransit en `--consumer-concurrency 1`. Correr con `--consumer-concurrency 100`
muestra la ventaja de MassTransit cuando el handler hace trabajo real; es una mejora pendiente en PulseBus.

## Leer los resultados con cuidado
- Corre en Release, con la máquina sin otras cargas, y siempre con el broker local para las dos librerías.
- Los handlers no hacen trabajo: se mide el costo de la librería, no el de la aplicación.
- Una sola máquina corre el broker, el publicador y el consumidor; los números absolutos dependen del equipo.
  Lo que importa es la comparación en la misma corrida.

## Resultados guardados
- [.NET 10 y .NET 11 (2026-12-12)](results/1.2-net10-net11.md)

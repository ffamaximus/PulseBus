# Versionado y publicación de PulseBus

Todos los paquetes `PulseBus.*` se compilan y publican **juntos y con la misma versión**, y esa versión
sale **siempre del tag de git** ([MinVer](https://github.com/adamralph/minver)), tanto en compilaciones
locales como en CI y en el release. Nadie escribe números de versión a mano.

| Commit | Versión de todos los paquetes |
| :--- | :--- |
| Con tag `v1.2.0` | `1.2.0` |
| 3 commits después de `v1.2.0` | `1.3.0-alpha.0.3` (mínimo `1.3` fijado con `MinVerMinimumMajorMinor`; nunca se confunde con una publicada) |
| Con tag `v1.3.0-preview.1` | `1.3.0-preview.1` |
| Sin ningún tag todavía | `1.3.0-alpha.0.N` |

## Dónde vive cada cosa

| Archivo | Qué controla |
| :--- | :--- |
| `PulseBus.slnx` | Solución única con todos los proyectos (`dotnet build PulseBus.slnx`). |
| `Directory.Build.props` | Configuración de MinVer (prefijo `v`, versión mínima), frameworks (net8/9/10/11) y metadatos NuGet comunes. |
| `Directory.Packages.props` | Versiones de **todas** las dependencias externas (Microsoft.Extensions.*, RabbitMQ.Client, EF Core) y MinVer. |
| `.github/workflows/ci.yml` | Compila, prueba y empaqueta en cada push/PR a `main` (versión prerelease calculada por MinVer, no se publica). |
| `.github/workflows/release.yml` | Publica en NuGet cuando se sube un tag `vX.Y.Z`. |

Los proyectos referencian a los demás con `ProjectReference`, así que al empaquetar, por ejemplo,
`PulseBus.RabbitMQ 1.2.0` depende de `PulseBus 1.2.0`: nunca se mezclan versiones.

## Publicar una versión

1. Mezclar todo en `main` y esperar el CI en verde.
2. Crear y subir el tag desde el commit de `main`:
   ```bash
   git checkout main && git pull
   git tag v1.2.0
   git push origin v1.2.0
   ```
3. El workflow **Release**:
   - valida que el tag sea SemVer y que el commit esté en `main`;
   - compila, prueba y empaqueta todos los paquetes (MinVer les da la versión del tag) y verifica que
     cada `.nupkg` tenga exactamente esa versión;
   - publica en nuget.org (con símbolos `.snupkg`) y crea el GitHub Release con los paquetes adjuntos.
4. No hay nada que actualizar después: el siguiente commit ya compila como `1.2.1-alpha.0.1`.

### Prerelease
`git tag v1.3.0-preview.1 && git push origin v1.3.0-preview.1` publica todos los paquetes como
prerelease (NuGet solo los instala si se piden explícitamente) y marca el GitHub Release como prerelease.

### Reglas
- Una versión publicada en NuGet **no se puede reemplazar** (solo ocultar con *unlist*). Si algo sale mal,
  se publica la siguiente versión (`v1.2.1`); no se reutiliza el tag.
- SemVer: cambio que rompe compatibilidad → mayor (`2.0.0`); funcionalidad nueva compatible → menor
  (`1.3.0`); solo correcciones → parche (`1.2.1`).
- Si un tag falla antes de publicar (por ejemplo, el build), se borra el tag, se corrige y se vuelve a crear:
  `git tag -d v1.2.0 && git push origin :refs/tags/v1.2.0`.
- Un commit lleva un solo tag de versión. El workflow falla si algún paquete no queda con la versión del tag.
- Para compilar se necesita el historial de git con los tags (`git fetch --tags`). Sin `.git` (por ejemplo,
  desde un .zip) MinVer avisa y usa `1.3.0-alpha.0`.

## Qué paquetes se publican
Los que tienen `IsPackable` en `true` (por defecto). Por ahora `PulseBus.Outbox` y `PulseBus.Saga` tienen
`IsPackable=false` hasta que estén listos; cuando lo estén, basta quitar esa línea de su `.csproj`.

## Configuración única en GitHub y NuGet (Trusted Publishing)
El workflow no usa una API key fija: pide a NuGet una llave temporal (1 hora) mediante OIDC.

1. En **nuget.org** → tu usuario → **Trusted Publishing** → *Add policy*:
   - Repository Owner: `ffamaximus`
   - Repository: `PulseBus`
   - Workflow File: `release.yml`
   - Environment: vacío
2. En **GitHub** → repo `PulseBus` → *Settings* → *Secrets and variables* → *Actions* → nuevo secreto
   `NUGET_USER` con tu **nombre de usuario de nuget.org** (no el correo).
3. La política queda activa de forma permanente después de la primera publicación exitosa (en repos
   privados empieza como temporal por 7 días).

> Alternativa con API key clásica: crear el secreto `NUGET_API_KEY`, quitar el paso *NuGet login* y usar
> `--api-key ${{ secrets.NUGET_API_KEY }}` en *Push to NuGet*.

## Compilar localmente
```bash
dotnet build PulseBus.slnx -c Release          # genera los .nupkg en bin/Release con la versión de MinVer
dotnet pack  PulseBus.slnx -c Release -o artifacts
```

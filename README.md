# social-service

Capa social de Peaker: seguimientos, bloqueos, feed, kudos, comentarios, clubes, moderación y
notificaciones (fase 6.1). PostgreSQL 16 (`peaker_social`). Ver `.claude/docs/DESIGN.md` §7bis y
`.claude/docs/REQUIREMENTS.md` §9ter.

Hoy es el **andamiaje** (P1): persistencia, outbox, mensajería, JWT con audiencia `peaker-social`,
health checks, Swagger, la lápida de `UserDeleted` y `GET /api/social/me/export`. Los casos de uso de
negocio llegan a partir de P2a (`REQUIREMENTS.md` §13).

## Puesta en marcha local

La cadena de conexión **no se versiona** (`ARCHITECTURE.md` §11, regla innegociable 8):
`appsettings.json` la deja vacía. Dentro de Docker la aporta
`services-deployment/config/social-service.env` mediante `ConnectionStrings__SocialDatabase`.

Fuera de Docker se carga esa misma variable desde el `.env`, sin copiar la contraseña a ningún
sitio. Sirve tanto para `dotnet run` como para `dotnet ef`:

```powershell
cd ..\services-deployment
. .\scripts\Use-DevDatabase.ps1 social      # bash: source ./scripts/use-dev-database.sh social
```

`dotnet user-secrets` es una alternativa válida para `dotnet run`, pero **`dotnet ef` la ignora**:
`SocialDbContextFactory` tiene prioridad sobre el host de la API y solo lee la variable de entorno.

El esquema no se aplica en el arranque (`ARCHITECTURE.md` §12). Fuera de Docker:

```bash
dotnet ef database update \
  --project SocialService/SocialService.Infrastructure \
  --startup-project SocialService/SocialService.API
```

`dotnet run` escucha en `http://localhost:8085`, el mismo puerto que publica el contenedor.

## Tests

```bash
cd SocialService
dotnet test
```

Los de integración levantan PostgreSQL y RabbitMQ con Testcontainers: hace falta Docker en marcha.

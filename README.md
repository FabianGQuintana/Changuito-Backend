# Changuito - Backend

API del comparador de precios **Changuito**.

## Sobre la app

Changuito ayuda a los usuarios a **comparar precios de productos entre distintos comercios** y a organizar sus compras.

- Los usuarios arman **listas de compras** con productos.
- Cada producto tiene un **historial de precios** por comercio (retail), y los usuarios pueden **reportar** precios incorrectos.
- Hay **categorías oficiales** del sistema y **categorías personalizadas** que crea cada usuario para agrupar productos.
- Los comercios tienen direcciones, horarios y **reseñas**.
- Hay roles de usuario (TODO: indicar cuáles, por ejemplo Admin y Usuario).

## Stack técnico

- .NET (TODO: versión)
- Entity Framework Core con **PostgreSQL** (Npgsql)
- Arquitectura en capas: `Domain`, `Infrastructure`, `API` (TODO: agregar `Application` si existe)

## Estructura del proyecto

```
src/
  ChanguitoApp.Domain          Entidades y enums (sin dependencias)
  ChanguitoApp.Application     DTOs, validators, mappers, interfaces y servicios
  ChanguitoApp.Infrastructure  DbContext, configuraciones EF, repositorios, seguridad y migraciones
  ChanguitoApp.API             Program.cs, controllers, middleware y configuración
tests/
  ChanguitoApp.UnitTests       Tests unitarios
```

## Requisitos

- SDK de .NET (TODO: versión)
- PostgreSQL y pgAdmin 4
- Herramienta de EF Core: `dotnet tool install --global dotnet-ef`

## Puesta en marcha

1. Clonar el repositorio y hacer pull de la rama principal.
2. Crear una **base de datos vacía** en pgAdmin 4.
3. Configurar la cadena de conexión con User Secrets, desde la carpeta de la API:
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=TU_DB;Username=postgres;Password=TU_PASSWORD"
   ```
4. Aplicar las migraciones:
   ```bash
   dotnet ef database update --project src/ChanguitoApp.Infrastructure --startup-project src/ChanguitoApp.API
   ```
5. Ejecutar la API:
   ```bash
   dotnet run --project src/ChanguitoApp.API
   ```

> Nunca subas contraseñas al repositorio. La cadena de conexión va solo en User Secrets.

## Base de datos

- Entidades configuradas con Fluent API (`IEntityTypeConfiguration`), una por entidad, en `Infrastructure/Persistence/Configurations`.
- Las relaciones se definen una sola vez, en la entidad que tiene la clave foránea.
- Borrado: `Restrict` por defecto; `Cascade` solo en tablas intermedias e ítems de lista.
- Los enums se guardan como texto.
- Los precios guardan historial: siempre se agrega un precio nuevo, no se actualiza uno existente.
- Las fechas se guardan en UTC.

## Migraciones

Quien modifique una entidad:

```bash
dotnet ef migrations add NombreDeLaMigracion --project src/ChanguitoApp.Infrastructure --startup-project src/ChanguitoApp.API
dotnet ef database update --project src/ChanguitoApp.Infrastructure --startup-project src/ChanguitoApp.API
```

Reglas del equipo:
- Quien cambia las entidades crea y commitea la migración; los demás hacen pull y `database update`.
- No editar ni borrar migraciones ya compartidas.

## Convención de commits

Conventional Commits, por ejemplo `feat(database): configure PostgreSQL connection`.

## Estado y próximos pasos

- [x] Entidades, configuraciones y conexión a PostgreSQL
- [x] Migración inicial
- [ ] Repositorio genérico, repositorios y UnitOfWork
- [ ] DTOs, servicios y controllers
- [ ] Autenticación y autorización

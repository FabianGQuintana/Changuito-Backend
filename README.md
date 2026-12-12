# Changuito - Backend

API del comparador de precios **Changuito**.

## Sobre la app

Changuito ayuda a los usuarios a **comparar precios de productos entre distintos comercios** y a organizar sus compras.

- Los usuarios arman **listas de compras** con productos.
- Cada producto tiene un **historial de precios** por comercio (retail), y los usuarios pueden **reportar** precios incorrectos.
- Hay **categorías oficiales** del sistema y **categorías personalizadas** que crea cada usuario para agrupar productos.
- Los comercios tienen direcciones, horarios y **reseñas**.
- Los datos de productos y precios se cargan **automáticamente** desde la base pública SEPA (Precios Claros), solo para Corrientes.

## Roles

| Rol | Qué puede hacer |
|---|---|
| Sin sesión (anónimo) | Consultar comercios, productos, precios, categorías, direcciones, horarios y mapa. Comparar una lista armada en el momento. |
| Usuario | Todo lo anterior, más guardar y comparar sus propias listas, reportar precios incorrectos, crear categorías personalizadas y dejar reseñas. |
| Admin | Todo lo anterior, más escribir el catálogo (categorías oficiales, productos, comercios, precios), resolver reportes, ver cualquier lista y ejecutar o consultar las importaciones. |

## Stack técnico

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core 10 con **PostgreSQL** (Npgsql 10.x)
- Autenticación con JWT (JwtBearer) y contraseñas con hash BCrypt
- Tareas en segundo plano con `BackgroundService` (sin Hangfire en el MVP)
- Swagger para probar los endpoints
- Tests con xUnit
- Arquitectura en capas: `Domain`, `Application`, `Infrastructure`, `API`

## Estructura del proyecto

```
src/
  ChanguitoApp.Domain          Entidades y enums (sin dependencias)
  ChanguitoApp.Application     DTOs, validators, mappers manuales, interfaces y servicios
  ChanguitoApp.Infrastructure  DbContext, configuraciones EF, repositorios, UnitOfWork, seguridad e importación SEPA
  ChanguitoApp.API             Program.cs, controllers, middleware y configuración
tests/
  ChanguitoApp.UnitTests       Tests unitarios
```

Dependencias entre capas: `API` → `Application` e `Infrastructure`; `Infrastructure` → `Application` → `Domain`. `Domain` no depende de nada.

## Requisitos

- SDK de .NET 10
- PostgreSQL y pgAdmin 4
- Herramienta de EF Core: `dotnet tool install --global dotnet-ef`

## Puesta en marcha

1. Clonar el repositorio y hacer pull de la rama `development`.
2. Crear una **base de datos vacía** en pgAdmin 4.
3. Configurar la cadena de conexión con User Secrets, desde la raíz del repo:
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=TU_DB;Username=postgres;Password=TU_PASSWORD" --project src/ChanguitoApp.API
   ```
4. Aplicar las migraciones:
   ```bash
   dotnet ef database update --project src/ChanguitoApp.Infrastructure --startup-project src/ChanguitoApp.API
   ```
5. Ejecutar la API:
   ```bash
   dotnet run --project src/ChanguitoApp.API
   ```
6. Abrir Swagger en la URL que muestre la consola (normalmente `/swagger`).
7. Ejecutar los tests:
   ```bash
   dotnet test
   ```

> Nunca subas contraseñas ni claves al repositorio. La cadena de conexión y cualquier secreto (por ejemplo la clave del JWT) van solo en User Secrets.

## Configuración

Se define en `appsettings.json` (valores no secretos) y en User Secrets (secretos). Las claves principales:

| Clave | Para qué sirve |
|---|---|
| `ConnectionStrings:DefaultConnection` | Conexión a PostgreSQL (solo User Secrets) |
| `Import:Schedule:DailyAtUtc` | Hora UTC de la importación diaria (por defecto `07:00`, equivale a las 04:00 de Argentina) |
| `Import:Sepa:Localities` | Lista de ciudades para limitar la importación (ej. `["Corrientes"]`). Vacía = toda la provincia de Corrientes |
| `Import:Sepa:LocalZipPath` | Ruta de un zip SEPA ya descargado para pruebas. Vacía = baja el último zip publicado |

## Base de datos

- Entidades configuradas con Fluent API (`IEntityTypeConfiguration`), una por entidad, en `Infrastructure/Persistence/Configurations`.
- Las relaciones se definen una sola vez, en la entidad que tiene la clave foránea.
- Borrado: `Restrict` por defecto; `Cascade` solo en tablas intermedias e ítems de lista.
- Los enums se guardan como texto.
- Los precios guardan historial: siempre se agrega un precio nuevo, no se actualiza uno existente.
- Las fechas se guardan en UTC.
- Baja lógica (soft delete) en las entidades que la soportan, mediante `SoftDeleteToggleAsync` en los repositorios.
- El acceso a datos pasa por repositorios y `IUnitOfWork`; los servicios no usan el `DbContext` directamente.

## Migraciones

Quien modifique una entidad:

```bash
dotnet ef migrations add NombreDeLaMigracion --project src/ChanguitoApp.Infrastructure --startup-project src/ChanguitoApp.API
dotnet ef database update --project src/ChanguitoApp.Infrastructure --startup-project src/ChanguitoApp.API
```

Reglas del equipo:
- Quien cambia las entidades crea y commitea la migración; los demás hacen pull y `database update`.
- No editar ni borrar migraciones ya compartidas.
- Si dos personas crean migraciones a la vez, la segunda debe borrar la suya **antes de compartirla**, hacer pull y volver a generarla.

## Carga automática de productos y precios (SEPA)

Fuente: **Precios Claros – base SEPA**, Secretaría de Comercio de la Nación ([datos.produccion.gob.ar](https://datos.produccion.gob.ar/dataset/sepa-precios)), licencia **CC BY 4.0**. El frontend tiene que mostrar esa atribución en el pie.

- Se importan **solo las sucursales de Corrientes** (`sucursales_provincia = AR-W`). Los comercios sin sucursales ahí se saltean sin leer sus productos. Para limitar a una ciudad, completar `Import:Sepa:Localities` (ej. `["Corrientes"]`).
- Corre sola todos los días a las 04:00 de Argentina (`Import:Schedule:DailyAtUtc = 07:00`) y a pedido con `POST /api/imports/sepa/run` (solo Admin, responde 202).
- Para probar con un zip ya descargado, poné su ruta en User Secrets: `dotnet user-secrets set "Import:Sepa:LocalZipPath" "C:/ruta/sepa_jueves.zip" --project src/ChanguitoApp.API`. Si está vacío, baja el último zip publicado.
- Cada sucursal es un `Retail` (`ExternalId = SEPA:comercio-bandera-sucursal`) con su `Address` y `Schedule`.
- El matching de productos es por EAN. Los que vienen sin EAN y no coinciden por nombre + marca + unidad quedan en `RetailProducts` sin `ProductId` para que un admin los asocie.
- Solo se agrega un `Price` cuando cambia el valor o la presentación (el historial no crece si el precio es el mismo).
- Cada corrida deja su resumen en `ImportRuns`.
- **Frecuencia:** SEPA publica un zip por día, así que la carga es diaria. Antes de descargar se compara la versión publicada (URL + fecha) con la última corrida exitosa: si no cambió, la corrida queda como `Skipped` sin procesar nada. Para forzarla: `POST /api/imports/sepa/run?force=true`.
- **Disponibilidad:** si un producto no vino en la última carga de un comercio, se considera que ese comercio ya no lo tiene y no cuenta en la comparación.

Endpoints de importación (todos solo Admin):

| Método y ruta | Qué hace |
|---|---|
| `POST /api/imports/sepa/run` | Dispara la importación (202). Con `?force=true` ignora el chequeo de versión |
| `GET /api/imports/runs` | Lista el resumen de cada corrida |
| `GET /api/imports/unmatched` | Lista productos sin asociar a un `Product` |
| `PATCH /api/imports/unmatched/{id}` | Asocia un producto sin matchear a un `Product` existente |

## Mapa y comparador

**Acceso en el MVP:** consultar comercios, productos, precios, categorías, direcciones, horarios, el mapa y comparar una lista armada en el momento es **libre, sin sesión**. La sesión solo se pide para guardar y comparar las listas propias del usuario. Escribir el catálogo y las importaciones es solo Admin.

- `GET /api/retails/map?chain=` devuelve los comercios con latitud y longitud para los marcadores del mapa.
- `GET /api/shoppinglists/{id}/comparison` compara una lista guardada (solo su dueño o un Admin) y `POST /api/comparisons` compara una lista armada en el momento (`{ "items": [{ "productId": "...", "amount": 2 }] }`).
- Por cada comercio devuelve el total, el % de cobertura, los productos que tiene con su precio y fecha, y los que le faltan. Además indica `bestCompleteRetailId` (el más barato con la lista completa), `cheapestRetailId` (el total más bajo aunque le falten productos), `bestCoverageRetailId` y `warnings` en texto para mostrar, por ejemplo cuando el más barato no tiene toda la lista.

## Reportes de precios

Un usuario autenticado puede reportar un precio incorrecto sugiriendo un nuevo valor. Un Admin revisa el reporte y lo aprueba o rechaza.

- `POST /api/reports` (autenticado): crea un reporte. Body: `{ "priceId": "guid", "newValue": 123.45, "description": "opcional" }`. Valida que el precio exista y que el mismo usuario no tenga ya un reporte `Pending` para ese precio (si lo hay, responde `409 Conflict`).
- `GET /api/reports` (autenticado): lista reportes. El usuario común ve solo los suyos; el Admin ve todos. Filtros opcionales: `status` (`Pending`, `Aprove`, `Rejected`), `page` (default 1), `pageSize` (default 20, máx 100).
- `GET /api/reports/pending` (solo Admin): cola de reportes pendientes.
- `GET /api/reports/history?status=Aprove|Rejected` (solo Admin): historial de reportes resueltos.
- `GET /api/reports/{id}` (autenticado): detalle de un reporte propio (o cualquiera si es Admin).
- `PATCH /api/reports/{id}/resolve` (solo Admin): resuelve un reporte. Body: `{ "status": "Aprove" | "Rejected", "resolutionNote": "opcional" }`.
  - Al **aprobar** (`Aprove`) se crea un **nuevo** registro en `Prices` con el valor sugerido (el historial no se modifica nunca), dentro de una transacción.
  - Al **rechazar** (`Rejected`) no se crea precio; solo se registra la resolución.
  - Se guarda quién resolvió (`ResolvedByUserId`) y cuándo (`ResolvedAtUtc`, UTC).
  - Si el reporte ya fue resuelto, responde `409 Conflict`.
- También existen `POST /api/reports/{id}/resolve` y `PUT /api/reports/{id}` como alias de resolución para compatibilidad.

## Convenciones de código

- Controllers: `[ApiController]`, `[Route("api/[controller]")]`, reciben el servicio por inyección y no contienen lógica de negocio.
- Mappers manuales como métodos de extensión (`ToResponseDto`, `ToEntity`, `UpdateEntity`). No se usa AutoMapper.
- Validaciones con validators en `Application`.
- Autorización con `[Authorize(Roles = "Admin")]` en los endpoints de escritura del catálogo.

## Convención de commits y ramas

Conventional Commits, por ejemplo `feat(database): configure PostgreSQL connection`. Tipos usados: `feat`, `fix`, `refactor`, `docs`, `test`, `chore`.

- `main`: versión estable.
- `development`: integración del trabajo del equipo.
- `feature/<nombre>`: una rama por funcionalidad, que se integra a `development` por pull request.

## Estado y próximos pasos

- [x] Entidades, configuraciones y conexión a PostgreSQL
- [x] Migración inicial
- [x] Repositorio genérico, repositorios y UnitOfWork
- [x] DTOs, servicios y controllers
- [x] Autenticación y autorización (JWT, roles Admin y Usuario)
- [x] Importación SEPA (rama `feature/import-sepa`)
- [x] Mapa y comparador
- [x] Tests unitarios (`UnitNormalizer`, `EanHelper`, `ProductMatcher`, regla de no duplicar precio)
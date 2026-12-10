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

## Carga automática de productos y precios (SEPA)

Fuente: **Precios Claros – base SEPA**, Secretaría de Comercio de la Nación ([datos.produccion.gob.ar](https://datos.produccion.gob.ar/dataset/sepa-precios)), licencia **CC BY 4.0**. El frontend tiene que mostrar esa atribución en el pie.

- Se importan **solo las sucursales de Corrientes** (`sucursales_provincia = AR-W`). Los comercios sin sucursales ahí se saltean sin leer sus productos. Para limitar a una ciudad, completar `Import:Sepa:Localities` (ej. `["Corrientes"]`).
- Corre sola todos los días a las 04:00 de Argentina (`Import:Schedule:DailyAtUtc = 07:00`) y a pedido con `POST /api/imports/sepa/run` (solo Admin, responde 202).
- Para probar con un zip ya descargado, poné su ruta en User Secrets: `dotnet user-secrets set "Import:Sepa:LocalZipPath" "C:/ruta/sepa_jueves.zip" --project src/ChanguitoApp.API`. Si está vacío, baja el último zip publicado.
- Cada sucursal es un `Retail` (`ExternalId = SEPA:comercio-bandera-sucursal`) con su `Address` y `Schedule`.
- El matching de productos es por EAN. Los que vienen sin EAN y no coinciden por nombre + marca + unidad quedan en `RetailProducts` sin `ProductId` para que un admin los asocie (`GET /api/imports/unmatched`, `PATCH /api/imports/unmatched/{id}`).
- Solo se agrega un `Price` cuando cambia el valor o la presentación (el historial no crece si el precio es el mismo).
- Cada corrida deja su resumen en `ImportRuns` (`GET /api/imports/runs`).
- **Frecuencia:** SEPA publica un zip por día, así que la carga es diaria. Antes de descargar se compara la versión publicada (URL + fecha) con la última corrida exitosa: si no cambió, la corrida queda como `Skipped` sin procesar nada. Para forzarla: `POST /api/imports/sepa/run?force=true`.
- **Disponibilidad:** si un producto no vino en la última carga de un comercio, se considera que ese comercio ya no lo tiene y no cuenta en la comparación.

## Mapa y comparador

**Acceso en el MVP:** consultar comercios, productos, precios, categorías, direcciones, horarios, el mapa y comparar una lista armada en el momento es **libre, sin sesión**. La sesión solo se pide para guardar y comparar las listas propias del usuario. Escribir el catálogo y las importaciones es solo Admin.

- `GET /api/retails/map?chain=` devuelve los comercios con latitud y longitud para los marcadores del mapa.
- `GET /api/shoppinglists/{id}/comparison` compara una lista guardada (solo su dueño o un Admin) y `POST /api/comparisons` compara una lista armada en el momento (`{ "items": [{ "productId": "...", "amount": 2 }] }`).
- Por cada comercio devuelve el total, el % de cobertura, los productos que tiene con su precio y fecha, y los que le faltan. Además indica `bestCompleteRetailId` (el más barato con la lista completa), `cheapestRetailId` (el total más bajo aunque le falten productos), `bestCoverageRetailId` y `warnings` en texto para mostrar, por ejemplo cuando el más barato no tiene toda la lista.

## Convención de commits

Conventional Commits, por ejemplo `feat(database): configure PostgreSQL connection`.

## Estado y próximos pasos

- [x] Entidades, configuraciones y conexión a PostgreSQL
- [x] Migración inicial
- [ ] Repositorio genérico, repositorios y UnitOfWork
- [ ] DTOs, servicios y controllers
- [ ] Autenticación y autorización

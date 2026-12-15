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
| `Import:UncategorizedCategoryName` | Categoría de los productos que ninguna regla clasifica (por defecto `Sin categorizar`) |
| `Import:CategoryRules` | Reglas ordenadas de autocategorización por palabras clave y marcas, en `categoryrules.json` (ver [Categorización de productos](#categorización-de-productos)) |
| `Import:BrandInference` | Inferencia por marca cuando ninguna regla coincide: `Enabled`, `MinProducts` (por defecto 4) y `MinShare` (por defecto 0.8) |
| `Import:WordInference` | Inferencia por palabras del nombre cuando tampoco alcanza la marca: `Enabled`, `MinOccurrences` (por defecto 8) y `MinShare` (por defecto 0.9) |
| `Import:AutoCategorizeAfterImport` | Al terminar cada importación, categorizar lo que quedó sin categoría (por defecto `true`) |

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

## Categorización de productos

Los productos nuevos que trae SEPA se clasifican solos en tres pasos, de más a menos preciso:

1. **Reglas** de `src/ChanguitoApp.API/categoryrules.json` (sección `Import:CategoryRules`). Es un archivo aparte de `appsettings.json` porque tiene más de 1.500 palabras clave.
2. **Inferencia por marca**: si ninguna regla coincide, se usa la categoría donde ya está la mayoría de los productos de esa marca (al menos `MinProducts` productos y `MinShare` del total). Aprende tanto de lo que categorizó un admin como de lo que clasificaron las reglas. Las marcas genéricas o de cadenas que venden de todo (Sin marca, Genérico, Carrefour, Dia, Check...) nunca se usan.

3. **Inferencia por palabras**: cada palabra del nombre que aparece en al menos `MinOccurrences` productos categorizados, y en `MinShare` de ellos dentro de la misma categoría, vota por esa categoría ("panty" → Indumentaria, "chardonay" → Bebidas con Alcohol). Gana la más votada; si hay empate no se decide. Se ignoran números, envases, colores y tamaños.

Durante la carga se aplican las reglas y la marca producto por producto. Al terminar, con todo ya cargado, se vuelve a pasar por los tres pasos lo que quedó en `Sin categorizar` (`Import:AutoCategorizeAfterImport`). Si ese paso falla, la carga igual queda bien y se registra en el log.

Si nada de eso alcanza, el producto queda en `Sin categorizar` para que un admin lo ordene. Medido contra la base SEPA de Corrientes (47.193 productos): las reglas clasifican el 85,5 %, con la marca se llega al 87,8 % y con las palabras al 88,8 %.

- Cada regla tiene `CategoryName`, `Keywords` y `Brands`. Las reglas se evalúan **en orden** y gana la primera que coincide. Una misma categoría puede tener varias reglas en distintas posiciones; el archivo está ordenado en tres bloques:
  - **Precisión** al principio: frases de comida o higiene que contienen palabras de bazar o ropa ("pan de molde", "toalla femenina", "body splash").
  - **No alimentos** (mascotas, bebés, electro, indumentaria, librería y juguetería, ferretería, perfumería, limpieza, hogar) antes que alimentos, porque los nombres de objetos suelen mencionar comidas ("Vela Coco Vainilla", "Molde Budín").
  - **Respaldo** al final: palabras genéricas o abreviadas ("bolsa", "caja", "ber", "col") que solo deciden si nada más específico coincidió.
- Primero se buscan las palabras clave en el **nombre** del producto. Recién si ninguna coincide se usa la **marca exacta**, porque marcas como Arcor o Marolio venden de todo.
- Se ignoran tildes y mayúsculas. Una palabra clave coincide por palabra completa (`sal` no coincide con "salsa"); si termina en `*` coincide por prefijo (`galletit*` cubre "galletita" y "galletitas").
- Si la categoría de una regla no existe, se crea automáticamente. Las categorías existentes se reconocen sin tildes ni mayúsculas (la regla "Lácteos" usa la categoría "Lacteos").
- Cuidado con las palabras cortas: en SEPA "Pet" es el envase, "Bot" es botella y "Org" es orgánico. Por eso esas abreviaturas no están como palabras clave.
- Los cambios en `categoryrules.json` se toman al reiniciar la API.

Endpoints:

| Método y ruta | Acceso | Qué hace |
|---|---|---|
| `GET /api/products?search=&brand=&categoryId=&uncategorizedOnly=` | Libre | Lista productos con filtros opcionales. `search` busca texto en el nombre o un EAN exacto |
| `POST /api/products/bulk-categorize` | Admin | Mueve muchos productos a una categoría, por `productIds` y/o por filtro (`nameContains`, `brand`, `onlyUncategorized`). Con `dryRun: true` solo cuenta cuántos coinciden |
| `POST /api/products/auto-categorize?dryRun=true` | Admin | Re-clasifica los productos que siguen en `Sin categorizar`. Por defecto es una simulación que devuelve el resumen por categoría con ejemplos; con `dryRun=false` aplica los cambios en una transacción. Usa los mismos tres pasos que la importación (`inferredByBrand` e `inferredByWords` indican cuántos se resolvieron por marca y por palabras) |

Flujo sugerido al cambiar las reglas: llamar a `auto-categorize` con `dryRun=true`, revisar los ejemplos y después ejecutarlo con `dryRun=false`. Lo que quede sin categorizar se ordena con `bulk-categorize`.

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

## Gestión de usuarios (Admin)

- `PATCH /api/users/{id}/role` (solo Admin): cambia el rol de un usuario. Body: `{ "role": 1 | 2 }` (valor numérico del enum: `1` = `Admin`, `2` = `User`; no acepta el nombre como texto).
  - `200`: rol actualizado (devuelve el usuario).
  - `404`: usuario o rol inexistente.
  - `403`: quien llama no es Admin.
  - `409`: un Admin intenta quitarse su propio rol, o el cambio dejaría al sistema sin ningún Admin.

## Despliegue en Railway

El `Dockerfile` de la raíz construye la API. En Railway: crear un servicio PostgreSQL, crear el servicio de la API desde este repositorio y cargar estas variables:

| Variable | Valor |
|---|---|
| `ConnectionStrings__DefaultConnection` | `Host=${{Postgres.PGHOST}};Port=${{Postgres.PGPORT}};Database=${{Postgres.PGDATABASE}};Username=${{Postgres.PGUSER}};Password=${{Postgres.PGPASSWORD}}` |
| `Jwt__SecretKey` | Clave aleatoria de al menos 32 caracteres |
| `Database__MigrateOnStartup` | `true` |
| `PORT` | `8080` |

`Postgres` es el nombre del servicio de base de datos; si se llama distinto, ajustar las referencias. Después, generar el dominio público del servicio apuntando al puerto `8080` y usar esa URL como `API_URL` en el frontend.

El primer administrador se crea registrando un usuario y cambiando su rol en la base:

```sql
UPDATE "Users" SET "RoleId" = (SELECT "Id" FROM "Roles" WHERE "NameRol" = 'Admin') WHERE "Email" = 'correo@ejemplo.com';
```

Swagger solo está disponible en el entorno `Development`.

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
- [x] Categorización automática de productos por reglas y recategorización masiva (rama `feature/product-categorization`)

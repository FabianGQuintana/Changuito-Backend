# Mejoras futuras

Pendientes identificados durante la implementación de la capa de servicios y seguridad.
No forman parte del alcance actual.

## Seguridad

- **Refresh tokens**: hoy solo existe access token de corta duración. Implementar refresh token
  con rotación, revocación y almacenamiento seguro (hash en base de datos).
- **Rate limiting** en `/api/auth/login` y `/api/auth/register` para mitigar fuerza bruta.
- **Confirmar los orígenes CORS con el equipo de frontend**: hoy `Cors:AllowedOrigins` está vacío
  por defecto (CORS deshabilitado). Agregar los orígenes definitivos en `appsettings.json`
  (producción) o `appsettings.Development.json` (desarrollo), sin tocar código.
- **Bloqueo temporal de cuenta** tras intentos fallidos de login.

## Arquitectura

- **Mover los proyectos a `src/`**: dejar `Backend/src/ChanguitoApp.API`,
  `Backend/src/ChanguitoApp.Application`, etc., y actualizar la solución y los `.csproj`.
- **`UpdateProductCustomCategoryDto`**: evaluar si hace falta para modificar un vínculo existente;
  hoy solo se crea/restaura y se elimina.
- **Paginación en listados**: se resolverá del lado del frontend; no se considera cambio de backend.

## Pruebas

- **Tests de integración** contra PostgreSQL (contenedores) para repositorios y migraciones.
- **Tests de API** de extremo a extremo (login, autorización por rol y owner, ProblemDetails).
- **Tests de arquitectura** que validen la regla de dependencias (Domain ← Application ←
  Infrastructure/API) y que ningún controlador acceda a repositorios directamente.

## Funcionalidad

- **Panel de administración (dashboard Admin)**: interfaz y endpoints de gestión para las
  operaciones exclusivas de Admin ya expuestas en la capa de servicios: usuarios, roles,
  categorías, productos, precios, comercios (retails), direcciones, horarios y reportes.
- Flujo para que el Admin resuelva reportes (`Pending` → `Resolved`/`Rejected`) con historial.

## Datos y seed

- **Riesgo del seed de roles**: `RoleConfiguration.HasData` inserta `Admin` y `User` con Ids fijos.
  En una base con filas previas en `Roles` puede chocar con el índice único de `NameRol`.
  Para desarrollo, recrear la base y aplicar migraciones.
- **Migración `SeedRoles`**: también elimina la columna obsoleta `Age` de `Users` (drift de modelo).
  Revisar en entornos con datos antes de aplicar.
- **User Secrets**: `Jwt:SecretKey` debe configurarse por entorno
  (`dotnet user-secrets set "Jwt:SecretKey" "<clave-de-al-menos-32-caracteres>"`).
  La aplicación falla al arrancar si falta.

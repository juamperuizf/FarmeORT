# Instalación, datos de prueba y colección de Postman

Guía para instalar y probar **FarmeORT - Batallas de Aura** (Obligatorio 1, Diseño de Aplicaciones 2).

## 1. Contenido de esta carpeta

| Archivo | Descripción |
| --- | --- |
| `FarmeOrt_BaseVacia.sql` | Crea la base `FarmeOrt` con todo el esquema y el administrador por defecto. Sin otros datos. |
| `FarmeOrt_BaseConDatosDePrueba.sql` | Igual que el anterior y además carga un escenario de demostración (usuarios, skills, torneos en todos los estados, batallas y ranking). |
| `FarmeOrt.postman_collection.json` | Colección de Postman con todos los endpoints de la API y sus pruebas automáticas. |
| `Instalacion.md` | Esta guía. |

Los dos scripts SQL son **idempotentes**: se pueden ejecutar más de una vez. Hay que elegir **uno** de los dos.

## 2. Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download) (el repositorio fija la versión en `global.json`).
- SQL Server 2019 o superior: instalación local, Express o un contenedor de Docker.
- [Postman](https://www.postman.com/downloads/) para ejecutar la colección.
- Opcional: la herramienta `dotnet-ef` (`dotnet tool install --global dotnet-ef`) si se prefiere crear la base con migraciones.

## 3. Crear la base de datos

### Opción A: scripts SQL (recomendada)

Desde SQL Server Management Studio o Azure Data Studio, abrir y ejecutar `FarmeOrt_BaseVacia.sql` **o** `FarmeOrt_BaseConDatosDePrueba.sql`.

Desde la línea de comandos:

```bash
sqlcmd -S localhost -U sa -P "<contraseña>" -C -b -i Datos/FarmeOrt_BaseVacia.sql
```

Para empezar de nuevo se elimina la base (`DROP DATABASE FarmeOrt;`) y se vuelve a ejecutar el script elegido.

Si no hay un SQL Server instalado, se puede levantar uno con Docker:

```bash
docker run -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD="<contraseña segura>" -p 1433:1433 --name farmeort-sql -d mcr.microsoft.com/mssql/server:2022-latest
```

### Opción B: migraciones de Entity Framework

Con la cadena de conexión configurada (sección 4), desde la raíz del repositorio:

```bash
dotnet ef database update --project DataAccess --startup-project WebApi
```

Crea el esquema completo y el administrador por defecto, igual que `FarmeOrt_BaseVacia.sql`.

## 4. Configuración de la API

`WebApi/appsettings.json` trae la cadena de conexión y la clave JWT **vacías** a propósito: los valores reales no se versionan. Se configuran con variables de entorno (o con un `appsettings.Development.json` local, que Git ignora).

PowerShell:

```powershell
$env:ConnectionStrings__FarmeOrt = "Server=localhost,1433;Database=FarmeOrt;User Id=sa;Password=<contraseña>;TrustServerCertificate=True"
$env:Jwt__Key = "<clave secreta de al menos 32 caracteres>"
```

Bash:

```bash
export ConnectionStrings__FarmeOrt="Server=localhost,1433;Database=FarmeOrt;User Id=sa;Password=<contraseña>;TrustServerCertificate=True"
export Jwt__Key="<clave secreta de al menos 32 caracteres>"
```

Alternativa con archivo local `WebApi/appsettings.Development.json` (ignorado por Git):

```json
{
  "ConnectionStrings": { "FarmeOrt": "Server=localhost,1433;Database=FarmeOrt;User Id=sa;Password=<contraseña>;TrustServerCertificate=True" },
  "Jwt": { "Key": "<clave secreta de al menos 32 caracteres>" }
}
```

Si falta alguno de los dos valores, la API no arranca e indica cuál (`Connection string 'FarmeOrt' is not configured.` o `Jwt:Key is not configured.`).

## 5. Compilar, probar y ejecutar

Desde la raíz del repositorio:

```bash
dotnet build -c Release
dotnet test
dotnet run --project WebApi --launch-profile http
```

La API queda disponible en `http://localhost:5076` (perfil `https`: `https://localhost:7020`, requiere `dotnet dev-certs https --trust`).

La aplicación ya compilada en modo Release también se entrega en la carpeta `Aplicación` (sección 9), para ejecutarla sin compilar.

## 6. Usuarios disponibles

El **administrador por defecto** existe en ambas bases (lo crea la migración `AddDefaultAdministrator` cuando no hay un administrador activo):

| Rol | Email | Contraseña |
| --- | --- | --- |
| Administrador | `admin@FarmeOrt.test` | `admin.FarmeOrt2026` |

Son credenciales de demostración para evaluar en forma local; la base guarda solamente su hash PBKDF2.

La base **con datos de prueba** agrega estos usuarios, todos con la contraseña `FarmeOrt.Test2026!`:

| Rol | Email | Nickname |
| --- | --- | --- |
| Organizador | `valentina.suarez@farmeort.test` | `valesuarez` |
| Organizador | `martin.techera@farmeort.test` | `martintech` |
| Jugador | `lucia.fernandez@farmeort.test` | `luciaf` |
| Jugador | `santiago.rodriguez@farmeort.test` | `santir` |
| Jugador | `camila.pereira@farmeort.test` | `camip` |
| Jugador | `mateo.gonzalez@farmeort.test` | `mateog` |
| Jugador | `sofia.martinez@farmeort.test` | `sofiam` |
| Jugador | `joaquin.silva@farmeort.test` | `joaquins` |
| Jugador | `valeria.costa@farmeort.test` | `valec` |
| Jugador | `nicolas.ferreira@farmeort.test` | `nicof` |

`tomas.alvarez@farmeort.test` es un usuario dado de baja (inactivo) y no puede iniciar sesión.

### Escenario cargado en `FarmeOrt_BaseConDatosDePrueba.sql`

| Torneo | Estado | Contenido |
| --- | --- | --- |
| `COPAPRIMAVERA` | Abierto | 5 inscripciones aceptadas y 1 cancelada; exige la skill *Llama de Aura*. |
| `RELAMPAGO01` | En curso | Ronda 1: una batalla en arbitraje y otra resuelta; exige la skill *Rayo Sonico*. |
| `FUNDADORES26` | Finalizado | Dos rondas completas; campeón `mateog`. |
| `INVIERNO2026` | Cancelado | Con inscripciones canceladas. |
| `VERANO2026` | Abierto | Sin inscripciones. |

Hay 7 skills (una de ellas inactiva, *Antigua Senda*) con sus declaraciones por jugador, y el ranking sale de las batallas resueltas.

## 7. Colección de Postman

1. En Postman: **Import** y elegir `FarmeOrt.postman_collection.json`.
2. Levantar la API (sección 5) con la base ya creada.
3. Si la API no escucha en `http://localhost:5076`, cambiar únicamente la variable de colección **`baseUrl`** (pestaña *Variables* de la colección).
4. Ejecutar la colección completa con el **Collection Runner**, en el orden en que está (21 carpetas, 650 requests, más de 1200 verificaciones).

Cómo está parametrizada:

- `baseUrl`: URL base de la API en todas las requests.
- `adminEmail` y `adminPassword`: credenciales del administrador por defecto.
- Los tokens (`adminToken`, `org1Token`, `p1Token`, ...) se obtienen en las requests de login y se envían en el header `Authorization: Bearer` de cada request mediante la autorización de tipo *Bearer Token* con la variable correspondiente. En las batallas, el token de cada turno (`actorToken`) se calcula según a quién le toca jugar.

Detalles a tener en cuenta:

- La primera carpeta genera un identificador único por corrida (`runId`) con el que se nombran los usuarios, skills y torneos que crea la colección. Por eso **no depende de los datos de prueba**: funciona igual sobre la base vacía y sobre la base con datos, y se puede ejecutar varias veces seguidas sobre la misma base.
- Las carpetas siguen las funcionalidades de la letra (1.1 a 1.10 y 2.1 a 2.6). Las marcadas con (\*) (1.5 Inscripción, 1.8 Lanzar una skill, 1.9 Fallar una batalla, 2.2 Catálogo de skills y 2.5 Generar rondas y finalizar el torneo) incluyen casos elaborados: valores inválidos y límites, tipos de datos erróneos, vacíos, nulos, campos omitidos o redundantes, body vacío `{}`, JSON mal formado, Content-Type no soportado y reglas de negocio (altas duplicadas, bajas de elementos inexistentes, estados incorrectos, permisos por rol).
- Los tokens vencen a los 60 minutos. Si se ejecuta una request suelta después de ese tiempo, repetir el login correspondiente (o volver a correr la colección completa).
- Cada request incluye sus propias pruebas (`pm.test`): al correr la colección todas deben figurar como superadas.

## 8. Problemas frecuentes

| Síntoma | Causa y solución |
| --- | --- |
| `CREATE INDEX failed because the following SET options have incorrect settings: 'QUOTED_IDENTIFIER'` | Se usó un cliente que arranca con `QUOTED_IDENTIFIER` apagado. Los scripts de esta carpeta ya lo activan; si se ejecutan por partes, agregar `SET QUOTED_IDENTIFIER ON;`. |
| La API no arranca con `... is not configured.` | Falta la cadena de conexión o la clave JWT (sección 4). |
| `SSL Provider ... certificate chain was issued by an authority that is not trusted` | Agregar `TrustServerCertificate=True` a la cadena de conexión (como en los ejemplos). |
| Todas las requests devuelven 401 | Los tokens vencieron o no se ejecutó el login: volver a correr la colección desde el inicio. |

## 9. Ejecutar la aplicación compilada (carpeta `Aplicación`)

La carpeta `Aplicación`, en la raíz del repositorio, contiene la API ya compilada en modo Release para Windows x64. Sirve para ejecutarla sin compilar el código.

Requisitos: el [runtime de ASP.NET Core 10](https://dotnet.microsoft.com/download) (o el SDK de .NET 10) y una base creada con uno de los scripts de la sección 3.

1. Configurar la cadena de conexión y la clave JWT con variables de entorno (sección 4). En modo Release la API **no lee** `appsettings.Development.json`, así que las variables son obligatorias.

   PowerShell:

   ```powershell
   $env:ConnectionStrings__FarmeOrt = "Server=localhost,1433;Database=FarmeOrt;User Id=sa;Password=<contraseña>;TrustServerCertificate=True"
   $env:Jwt__Key = "<clave secreta de al menos 32 caracteres>"
   ```

2. Ejecutar la aplicación desde la raíz del repositorio:

   ```powershell
   dotnet "Aplicación/WebApi.dll" --urls http://localhost:5076
   ```

   También se puede abrir `Aplicación/WebApi.exe` con las mismas variables definidas.

3. Comprobar que responde: `http://localhost:5076/api/ranking` devuelve `[]` con la base vacía. Después se puede ejecutar la colección de Postman (sección 7), que usa esa misma dirección.

Para volver a generar la carpeta a partir del código, desde la raíz del repositorio:

```powershell
dotnet publish WebApi/WebApi.csproj -c Release -r win-x64 --no-self-contained -p:SatelliteResourceLanguages=en -o "Aplicación"
```

El archivo `appsettings.Development.json` (configuración local, ignorado por Git) no debe incluirse en esa carpeta.

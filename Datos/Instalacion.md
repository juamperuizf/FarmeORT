# Instalación, datos de prueba y colección de Postman

Guía para instalar y probar **FarmeORT - Batallas de Aura** (Obligatorio 2, Diseño de Aplicaciones 2).

## 1. Contenido de esta carpeta

| Archivo | Descripción |
| --- | --- |
| `FarmeOrt_BaseVacia.sql` | Crea la base `FarmeOrt` con todo el esquema, el administrador por defecto y la regla de ELO *Estándar* (K = 32). Sin otros datos. |
| `FarmeOrt_BaseConDatosDePrueba.sql` | Igual que el anterior y además carga un escenario de demostración (usuarios, reglas de ELO, skills, torneos en todos los estados, batallas, ranking y auditoría). |
| `FarmeOrt.postman_collection.json` | Colección de Postman con todos los endpoints de la API y sus pruebas automáticas. |
| `Instalacion.md` | Esta guía. |

Los dos scripts SQL son **idempotentes**: se pueden ejecutar más de una vez. Hay que elegir **uno** de los dos. Están guardados en UTF-8 con BOM (el nombre de la regla *Estándar* lleva tilde); SQL Server Management Studio, Azure Data Studio y `sqlcmd` lo reconocen sin configuración adicional.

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

Si ya existe una base creada con los scripts de la primera entrega, `FarmeOrt_BaseVacia.sql` la actualiza: agrega las reglas de ELO, la suspensión de torneos y la auditoría, y asigna la regla *Estándar* a los torneos existentes. Para cargar el escenario nuevo de `FarmeOrt_BaseConDatosDePrueba.sql` hay que eliminar antes esa base, porque el script no vuelve a insertar datos cuando los usuarios de prueba ya existen.

Si no hay un SQL Server instalado, se puede levantar uno con Docker:

```bash
docker run -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD="<contraseña segura>" -p 1433:1433 --name farmeort-sql -d mcr.microsoft.com/mssql/server:2022-latest
```

### Opción B: migraciones de Entity Framework

Con la cadena de conexión configurada (sección 4), desde la raíz del repositorio:

```bash
dotnet ef database update --project src/DataAccess --startup-project src/WebApi
```

Crea el esquema completo, el administrador por defecto y la regla *Estándar*, igual que `FarmeOrt_BaseVacia.sql`.

## 4. Configuración de la API

`src/WebApi/appsettings.json` trae la cadena de conexión y la clave JWT **vacías** a propósito: los valores reales no se versionan. Se configuran con variables de entorno (o con un `appsettings.Development.json` local, que Git ignora).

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

Si ya tenías un archivo local en `WebApi/appsettings.Development.json`, movelo a `src/WebApi/appsettings.Development.json`.

Alternativa con archivo local `src/WebApi/appsettings.Development.json` (ignorado por Git):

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
dotnet run --project src/WebApi --launch-profile http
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

El escenario se generó usando la propia API, así que el ELO, el ranking y la auditoría los calculó la aplicación.

| Torneo | Estado | Contenido |
| --- | --- | --- |
| `LIGAAURA` | En curso | 8 jugadores, regla *Competitiva*, exige *Rayo Sonico*. Fue suspendido y reanudado. Ronda 1: una batalla resuelta por arbitraje, otra por abandono, una en arbitraje (la puede fallar `valesuarez`) y una pendiente en la que le toca lanzar a `luciaf`. |
| `RELAMPAGO01` | Suspendido | 4 jugadores, exige *Llama de Aura*, con su motivo de suspensión. Una batalla resuelta y otra pendiente, que no cuenta como turno mientras el torneo siga suspendido. Lo puede reanudar `martintech`. |
| `FUNDADORES26` | Finalizado | Dos rondas completas; campeón `mateog`. |
| `INVIERNO2026` | Cancelado | Con inscripciones canceladas. |
| `COPAPRIMAVERA` | Abierto | Regla cambiada de *Estándar* a *Amistosa*; exige *Llama de Aura*; 5 inscripciones aceptadas y 1 cancelada. |
| `VERANO2027` | Abierto | Regla *Exhibicion* (K = 0), sin inscripciones. |

Reglas de ELO: *Estándar* (K = 32), *Competitiva* (K = 48), *Amistosa* (K = 16) y *Exhibicion* (K = 0).

Hay 10 skills (una de ellas inactiva, *Antigua Senda*), con sus declaraciones por jugador. *Viento Cortante* y *Muro de Piedra* se crearon con el importador `json` y *Eco Sombrio* con el importador `xml`.

La auditoría registra las altas, modificaciones y cambios de estado de esas skills y torneos. Los registros tienen la fecha y hora en que se generó el escenario (11/11/2026). Para verlos en la pantalla de auditoría hay que elegir un rango que incluya ese día, porque la pantalla propone por defecto los últimos 7 días.

## 7. Colección de Postman

1. En Postman: **Import** y elegir `FarmeOrt.postman_collection.json`.
2. Levantar la API (sección 5) con la base ya creada.
3. Si la API no escucha en `http://localhost:5076`, cambiar únicamente la variable de colección **`baseUrl`** (pestaña *Variables* de la colección).
4. Ejecutar la colección completa con el **Collection Runner**, en el orden en que está (24 carpetas, 727 requests, más de 1300 verificaciones).

Cómo está parametrizada:

- `baseUrl`: URL base de la API en todas las requests.
- `adminEmail` y `adminPassword`: credenciales del administrador por defecto.
- Los tokens (`adminToken`, `org1Token`, `p1Token`, ...) se obtienen en las requests de login y se envían en el header `Authorization: Bearer` de cada request mediante la autorización de tipo *Bearer Token* con la variable correspondiente. En las batallas, el token de cada turno (`actorToken`) se calcula según a quién le toca jugar.

Detalles a tener en cuenta:

- La primera carpeta genera un identificador único por corrida (`runId`) con el que se nombran los usuarios, skills y torneos que crea la colección. Por eso **no depende de los datos de prueba**: funciona igual sobre la base vacía y sobre la base con datos, y se puede ejecutar varias veces seguidas sobre la misma base.
- Las carpetas siguen las funcionalidades de la letra (1.1 a 1.10 y 2.1 a 2.9). Las marcadas con (\*) (1.5 Inscripción, 1.8 Lanzar una skill, 1.9 Fallar una batalla, 2.2 Catálogo de skills y 2.5 Generar rondas y finalizar el torneo) incluyen casos elaborados: valores inválidos y límites, tipos de datos erróneos, vacíos, nulos, campos omitidos o redundantes, body vacío `{}`, JSON mal formado, Content-Type no soportado y reglas de negocio (altas duplicadas, bajas de elementos inexistentes, estados incorrectos, permisos por rol).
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

`Aplicación` contiene la API publicada en Release para Windows x64 y el frontend Angular compilado en `Aplicación/Frontend/`. Podés ejecutar ambos directamente desde esa carpeta.

### API publicada

Se necesita el [runtime de ASP.NET Core 10](https://dotnet.microsoft.com/download) (o el SDK de .NET 10) y una base creada con uno de los scripts de la sección 3.

1. Con SQL Server en ejecución, abrir PowerShell en la raíz del repositorio. Completar la conexión y la clave JWT con los valores de la máquina que aloja la API (sección 4). El entorno `Production` usa la configuración del paquete y las variables de entorno de esa terminal.

   ```powershell
   $env:ConnectionStrings__FarmeOrt = 'Server=localhost,1433;Database=FarmeOrt;User Id=sa;Password=<contraseña>;TrustServerCertificate=True'
   $env:Jwt__Key = '<clave secreta de al menos 32 caracteres>'
   $env:Cors__AllowedOrigins__0 = 'http://localhost:4200'
   $env:DOTNET_ENVIRONMENT = 'Production'
   ```

2. Entrar a la carpeta publicada y arrancar la API desde la misma terminal:

   ```powershell
   Set-Location -LiteralPath '.\Aplicación'
   dotnet .\WebApi.dll --urls http://localhost:5076
   ```

3. Con la terminal abierta, visitar `http://localhost:5076/api/tournaments` en el navegador. La API debe devolver una lista JSON. Con la base vacía devuelve `[]`.

### Frontend compilado

1. Con [Node.js 24 y npm](https://nodejs.org/) disponibles, abrir una segunda terminal PowerShell en la raíz del repositorio y servir los archivos entregados:

   ```powershell
   npx.cmd --yes serve@14 -s '.\Aplicación\Frontend' -l tcp://localhost:4200
   ```

   La primera ejecución descarga `serve` si hace falta. Dejar ambas terminales abiertas.
2. Abrir `http://localhost:4200` y consultar **Torneos** o **Ranking**. Iniciar sesión con el [administrador de prueba](#6-usuarios-disponibles) y entrar a **Skills → Importar skills**. En el selector deben aparecer `json` y `xml`.
3. Al terminar, detener cada servidor con `Ctrl+C` en su terminal.

El `config.json` incluido en `Aplicación/Frontend/` apunta a `http://localhost:5076/api`. Si la API se aloja en otra dirección, actualizar `apiUrl` en ese archivo conservando el sufijo `/api`. Configurar CORS con el origen exacto del sitio Angular. Para publicar en internet, seguir la [sección de Cloudflare](GuiaInstalacionFrontend.md#5-publicar-en-internet-con-cloudflare).

### Volver a publicar la API

Desde la raíz del repositorio:

```powershell
dotnet publish src/WebApi/WebApi.csproj -c Release -r win-x64 --no-self-contained -p:SatelliteResourceLanguages=en '-p:DefaultExcludesInProjectFolder=appsettings.*.json' -o "Aplicación"
```

Los valores locales de conexión y JWT se configuran en la máquina que ejecuta la API.

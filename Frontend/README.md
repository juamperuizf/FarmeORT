# FarmeORT — frontend

SPA Angular 21, standalone, Angular Material y CSS con BEM. Este primer incremento permite consultar torneos públicos por nombre/estado y el ranking global con límite de resultados. La API sigue siendo responsable de visibilidad, filtros y reglas del negocio.

## Requisitos

- Node 24.x y npm. Entorno comprobado: Node 24.22.2 y npm 11.19.1.
- Backend y SQL configurados según [Datos/Instalacion.md](../Datos/Instalacion.md).
- En PowerShell se puede usar `npm.cmd` para ejecutar los comandos siguientes.

## Desarrollo

Desde esta carpeta:

```powershell
npm.cmd ci
npm.cmd start
```

Desde otra terminal, en la raíz del repositorio:

```powershell
dotnet run --project WebApi --launch-profile http
```

Abrir `http://localhost:4200`. La raíz redirige a `/tournaments`; `/ranking` muestra la clasificación global. La API local utiliza `http://localhost:5076`.

La URL base se configura en `src/environments/environment.development.ts` para desarrollo y en `src/environments/environment.ts` para producción. Incluye `/api`. Los clientes HTTP usan esos archivos; no contienen credenciales SQL ni claves JWT.

El backend habilita CORS para `http://localhost:4200` mediante `Cors:AllowedOrigins` en `WebApi/appsettings.json`. Para un despliegue con otro origen, configurar esa lista en el servidor con el esquema, host y puerto reales del frontend, sin barra final. Ejemplo de origen: `http://192.0.2.10:8080` (dirección ilustrativa). Cambiar esta configuración requiere reiniciar la API. CORS no reemplaza la autenticación ni los filtros.

## Compilación y formato

```powershell
npm.cmd run build
npm.cmd run format:check
```

El build de producción genera `dist/farmeort-web/browser/`, que contiene `index.html`, bundles y `web.config`. Las dependencias, caché y compilados se excluyen de Git; `package-lock.json` se versiona para reproducir la instalación.

La aplicación se generó con `--skip-tests` y los generadores conservan esa opción. No se incorporó un framework de E2E ni pruebas Angular. La comprobación incluye build estricto, formato y recorridos manuales contra la API; las pruebas .NET siguen en los proyectos existentes.

## Despliegue IIS

Seguir la guía docente de OB2. Para esta versión de Angular, `ng build --configuration production` equivale al antiguo `ng build --prod` de la guía; `npm.cmd run build` utiliza esa configuración por defecto.

1. Configurar la dirección real de WebApi en `environment.ts` y compilar. Desde otra PC, `localhost` apunta a esa PC, no al servidor.
2. Copiar el contenido de `dist/farmeort-web/browser/` al directorio del sitio IIS elegido según la guía.
3. Instalar URL Rewrite en IIS antes de usar la regla de `web.config`. Esta permite abrir o recargar rutas como `/ranking` sin buscar un archivo físico con ese nombre.
4. Configurar en WebApi el origen real del frontend mediante `Cors:AllowedOrigins` y comprobar el acceso desde la segunda máquina.

La guía también explica editar la URL en el JS compilado durante la defensa. Ese procedimiento se conserva como referencia docente; modificar environments y recompilar permite preparar y comprobar la URL desde sus fuentes. El ensayo real de IIS y dos máquinas se registra por separado; un build exitoso no lo demuestra.

## Organización y límites

- `shell`: navegación y distribución general.
- `features/tournaments` y `features/ranking`: páginas y servicios HTTP de cada concepto, con DTO TypeScript que reflejan el JSON actual.
- `platform/http`: estado de colección e interpretación de los errores `Notification`/model binding consumidos por ambas páginas.
- `shared/ui/query-status`: presentación de carga, vacío y error; recibe datos y emite reintento, sin HTTP ni reglas del dominio.

Las consultas se ejecutan al entrar, buscar, limpiar o reintentar; no hay polling ni caché global. RxJS `switchMap` cancela la suscripción anterior al cambiar filtros, y `AsyncPipe` gestiona el ciclo de vida de la vista. El reintento conserva la consulta aplicada.

El resto del frontend se agrega en los siguientes incrementos: autenticación, administración, fechas/skills en filtros de torneos, detalle/cuadro, ranking por torneo y competencia. Las fechas mostradas son informativas; esta UI no provoca transiciones automáticas.

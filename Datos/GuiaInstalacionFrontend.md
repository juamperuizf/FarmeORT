# Guía de instalación del frontend

Para ejecutar el frontend ya compilado que acompaña la entrega, seguir [Frontend compilado](Instalacion.md#frontend-compilado). Los pasos de esta guía describen la instalación desde el código fuente y las opciones de despliegue.

## 1. Requisitos

- Node.js 24.x y npm, según `Frontend/package.json`.
- API y SQL Server configurados siguiendo [Instalacion.md](Instalacion.md).
- Para publicar en internet con Cloudflare (sección 5): una cuenta gratuita de Cloudflare y `cloudflared`. Wrangler, la herramienta de Cloudflare, se instala con `npm ci`.
- Para publicar en Windows con IIS (sección 6): IIS con URL Rewrite y la API publicada según la guía de despliegue docente.

Los comandos siguientes usan PowerShell. Los scripts npm utilizan la versión de Angular CLI del proyecto; no requieren instalar Angular CLI globalmente.

## 2. Instalar las dependencias

Desde la raíz del repositorio:

```powershell
cd Frontend
npm.cmd ci
```

## 3. Configurar la conexión con la API

La dirección de la API, incluyendo el sufijo `/api`, se define en dos lugares:

- El archivo del entorno, que queda compilado dentro del JavaScript:
  - Desarrollo: `Frontend/src/environments/environment.development.ts`.
  - Producción: `Frontend/src/environments/environment.ts`.
- `Frontend/public/config.json`, que se copia tal cual al compilar. La aplicación lo lee al arrancar y, si tiene un `apiUrl`, lo usa en lugar del valor compilado. Así se puede cambiar la dirección en el sitio ya publicado, editando ese archivo, sin volver a compilar. Si el archivo falta o no es válido, se usa el valor compilado.

Ejemplo para una API local, en ambos lugares:

```typescript
apiUrl: 'http://localhost:5076/api'
```

```json
{ "apiUrl": "http://localhost:5076/api" }
```

En la configuración de WebApi, establecer `Cors:AllowedOrigins` con el origen del frontend: esquema, host y puerto, sin ruta ni barra final. Incorporar esta propiedad conservando los demás valores de configuración. Para el servidor de desarrollo:

```json
{
  "Cors": {
    "AllowedOrigins": ["http://localhost:4200"]
  }
}
```

Reiniciar la API después de cambiar su configuración. Las credenciales SQL y la clave JWT se configuran exclusivamente en el backend, según [Instalacion.md](Instalacion.md).

## 4. Ejecutar en desarrollo

En una terminal situada en la raíz del repositorio, iniciar la API:

```powershell
dotnet run --project src/WebApi --launch-profile http
```

En otra terminal, situada en `Frontend`, iniciar Angular:

```powershell
npm.cmd start
```

Abrir `http://localhost:4200`. Para comprobar la instalación, acceder a `/tournaments` y `/ranking` y verificar que las consultas a la API no presentan errores de conexión. Mantener ambas terminales abiertas; `Ctrl+C` detiene cada servidor.

## 5. Publicar en internet con Cloudflare

El frontend se publica en Cloudflare (Workers, solo archivos estáticos). La API y SQL Server siguen en la computadora donde se ejecutan, y un túnel de Cloudflare publica la API con `https`. Hacen falta tres terminales abiertas a la vez: la de la API, la del túnel y la del frontend.

1. **API en ejecución.** Iniciar SQL Server y la API según [Instalacion.md](Instalacion.md), con la API escuchando en `http://localhost:5076`. Dejar esa terminal abierta.
2. **Túnel de la API.** Con `cloudflared` instalado (`winget install --id Cloudflare.cloudflared`), en otra terminal:

   ```powershell
   cloudflared tunnel --url http://localhost:5076
   ```

   Aparece una dirección `https://<palabras>.trycloudflare.com`. Comprobar que responde abriendo `https://<palabras>.trycloudflare.com/api/ranking`. Dejar esa terminal abierta: la dirección dura mientras el túnel esté abierto y cambia cada vez que se vuelve a abrir.
3. **Compilar el frontend.** Desde `Frontend`:

   ```powershell
   npm.cmd ci
   npm.cmd run build
   ```

   Este script usa la configuración de producción. Es equivalente a `ng build --configuration production`.
4. **Apuntar el frontend a la API.** Editar `Frontend/dist/farmeort-web/browser/config.json` y poner la dirección del túnel con el sufijo `/api`:

   ```json
   { "apiUrl": "https://<palabras>.trycloudflare.com/api" }
   ```

5. **Conectar Wrangler con la cuenta de Cloudflare** (una sola vez) y publicar:

   ```powershell
   npx wrangler login
   npm.cmd run publicar
   ```

   `publicar` no compila, a propósito: si se compilara después de editar `config.json`, se perdería el cambio del paso 4. Wrangler muestra la dirección del frontend, del estilo `https://farmeort-da2.<subdominio>.workers.dev`.
6. **Autorizar el frontend en la API.** Reiniciar la API con el origen publicado en `Cors:AllowedOrigins`, copiado tal cual lo muestra Wrangler, sin barra final:

   ```powershell
   $env:Cors__AllowedOrigins__0 = 'https://farmeort-da2.<subdominio>.workers.dev'
   $env:Cors__AllowedOrigins__1 = 'http://localhost:4200'
   ```

   Las demás variables de la API (conexión SQL y clave JWT) se mantienen en esa terminal.
7. **Comprobar.** Abrir la dirección del frontend desde otro dispositivo, por ejemplo un celular con datos móviles. Consultar torneos y ranking, iniciar sesión y recargar una ruta como `/ranking`.

Si se cierra el túnel o se apaga la computadora, la dirección de la API cambia: repetir los pasos 2, 4 y 5 (y el 6 solo si cambió la dirección del frontend). El frontend publicado no expone datos sin la API, pero mientras el túnel está abierto cualquier persona con la dirección puede llamar a la API; cerrar el túnel con `Ctrl+C` al terminar.

## 6. Alternativa: compilar y publicar en IIS

1. Desde `Frontend`, compilar para producción:

   ```powershell
   npm.cmd run build
   ```

   Este script usa la configuración de producción. Es equivalente a `ng build --configuration production`, que reemplaza el comando `ng build --prod` de la guía docente para Angular 21.

2. Crear/configurar el sitio de Angular en IIS siguiendo la guía docente y copiar el contenido de `Frontend/dist/farmeort-web/browser/` a su directorio físico, incluido `web.config` y `config.json`.
3. Indicar la dirección de la API publicada, incluyendo `/api`, editando `config.json` en el directorio físico del sitio. Desde otra computadora, `localhost` apunta a esa computadora; utilizar la dirección del servidor accesible por la red. No hace falta volver a compilar.
4. Instalar URL Rewrite para que la regla de `web.config` permita abrir y recargar las rutas de Angular.
5. Configurar `Cors:AllowedOrigins` en WebApi con el origen publicado del frontend y reiniciar la API.
6. Desde otra computadora, abrir la dirección del sitio, consultar los datos y recargar una ruta como `/ranking` para comprobar el acceso a la API y la configuración de rutas de IIS.

La guía docente también describe editar la URL dentro del JavaScript compilado; con `config.json` ese paso no es necesario. Si se prefiere cambiar la dirección desde las fuentes, editar `environment.ts`, volver a compilar y reemplazar los archivos publicados.

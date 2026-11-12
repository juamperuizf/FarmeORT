# Guía de instalación del frontend

## 1. Requisitos

- Node.js 24.x y npm, según `Frontend/package.json`.
- API y SQL Server configurados siguiendo [Instalacion.md](Instalacion.md).
- Para publicar en Windows: IIS con URL Rewrite y la API publicada según la guía de despliegue docente.

Los comandos siguientes usan PowerShell. Los scripts npm utilizan la versión de Angular CLI del proyecto; no requieren instalar Angular CLI globalmente.

## 2. Instalar las dependencias

Desde la raíz del repositorio:

```powershell
cd Frontend
npm.cmd ci
```

## 3. Configurar la conexión con la API

Establecer `apiUrl`, incluyendo el sufijo `/api`, en el archivo del entorno que se vaya a utilizar:

- Desarrollo: `Frontend/src/environments/environment.development.ts`.
- Producción: `Frontend/src/environments/environment.ts`.

Ejemplo para una API local:

```typescript
apiUrl: 'http://localhost:5076/api'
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

## 5. Compilar y publicar en IIS

1. Configurar en `Frontend/src/environments/environment.ts` la dirección de la API publicada, incluyendo `/api`. Desde otra computadora, `localhost` apunta a esa computadora; utilizar la dirección del servidor accesible por la red.
2. Desde `Frontend`, compilar para producción:

   ```powershell
   npm.cmd run build
   ```

   Este script usa la configuración de producción. Es equivalente a `ng build --configuration production`, que reemplaza el comando `ng build --prod` de la guía docente para Angular 21.

3. Crear/configurar el sitio de Angular en IIS siguiendo la guía docente y copiar el contenido de `Frontend/dist/farmeort-web/browser/` a su directorio físico, incluido `web.config`.
4. Instalar URL Rewrite para que la regla de `web.config` permita abrir y recargar las rutas de Angular.
5. Configurar `Cors:AllowedOrigins` en WebApi con el origen publicado del frontend y reiniciar la API.
6. Desde otra computadora, abrir la dirección del sitio, consultar los datos y recargar una ruta como `/ranking` para comprobar el acceso a la API y la configuración de rutas de IIS.

Para cambiar la dirección de la API desde las fuentes, editar `environment.ts`, volver a compilar y reemplazar los archivos publicados. Si durante la defensa se utiliza el procedimiento docente de editar la URL en el JavaScript compilado, seguir los pasos de esa guía y comprobar nuevamente las consultas.

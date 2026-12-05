# Arquitectura

CMMC contiene dos aplicaciones ejecutables de forma independiente y una copia de referencia de Tabler.

```text
backend/
  cmmcBackend/
    cmmcBackend.slnx
    cmmcBackend/
      Controllers/
      Properties/
      Program.cs
      WeatherForecast.cs
frontend/
  cmmcFrontend/
    angular.json
    package.json
    package-lock.json
    public/
    src/
      app/
      main.ts
      main.server.ts
      server.ts
  template/
    tabler/
docs/
```

| Componente | Responsabilidad actual | Entrada |
|---|---|---|
| API | Hospeda controladores, el endpoint de ejemplo y la documentación de desarrollo | `backend/cmmcBackend/cmmcBackend/Program.cs` |
| Angular | Renderiza la pantalla inicial. El build genera paquetes de navegador y servidor y prerenderiza la ruta inicial | `frontend/cmmcFrontend/src/main.ts` y `src/main.server.ts` |
| Express | Sirve archivos de navegador del build y delega las restantes solicitudes al motor de Angular | `frontend/cmmcFrontend/src/server.ts` |
| Tabler | Conserva fuentes, documentación y licencias del template para una eventual integración | `frontend/template/tabler/` |

El frontend y la API usan puertos propios. Actualmente Angular no consume la API y Tabler permanece fuera del build de Angular. La solución parte del scaffold inicial y carece de persistencia e integraciones de negocio.

[Frontend](FRONTEND.md) · [Backend](BACKEND.md) · [Tabler](TEMPLATE.md)

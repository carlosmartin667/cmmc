# Seguridad

Reporta un problema por un canal privado al mantenedor. Incluye el commit afectado, el alcance y una descripción mínima que permita confirmar el problema. [Seguridad del repositorio](https://github.com/carlosmartin667/cmmc/security)

## Secretos y configuración

- Usa User Secrets, variables de entorno o un almacén autorizado para las credenciales. Revisa el diff preparado antes de publicarlo.
- Mantén certificados privados, tokens de SonarQube y archivos de análisis fuera de Git. Rota cualquier secreto publicado accidentalmente.
- Prefiere autenticación integrada de Windows para SQL Server local. [Configuración SQL](docs/DATABASE.md)

## Superficie actual

La API y el frontend escuchan en loopback durante el desarrollo. Los endpoints técnicos, Swagger y OpenAPI se mapean en `Development`. Los orígenes de CORS se enumeran mediante opciones y el proxy de Angular usa el servidor local. El contrato técnico expone disponibilidad y fecha de comprobación. [API y salud](docs/API.md)

La autenticación de usuarios y los despliegues públicos quedan fuera de esta fase. SonarQube conserva su acceso local. Los workflows de CI limitan los secretos de análisis a ejecuciones manuales en `main` con configuración explícita. [CI](docs/CI-CD.md)

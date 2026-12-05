# Contribuir a CMMC

1. Prepara las herramientas y los perfiles locales. [Configuración](docs/SETUP.md)
2. Mantén los cambios centrados en la tarea y sigue las convenciones del código que editas. Ubica los cambios en el componente propietario. [Arquitectura](docs/ARCHITECTURE.md)
3. Si autorizan un cambio de dependencias del frontend, actualiza juntos `package.json` y `package-lock.json`. Usa `npm ci` para verificar la instalación reproducible.
4. Compila el componente afectado, ejecuta las pruebas existentes y comprueba el flujo real. Documenta cualquier validación que quede pendiente. [Frontend](docs/FRONTEND.md) · [API](docs/API.md)
5. Revisa el diff preparado y actualiza la documentación afectada. Usa mensajes de commit que describan el cambio.

Conserva los avisos de licencia del código de terceros. Deja fuera de Git las dependencias descargadas, las salidas generadas y la configuración privada del equipo.

Las instrucciones permanentes para agentes están en [AGENTS.md](AGENTS.md).

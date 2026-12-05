# Contribuir a CMMC

1. Prepara los perfiles locales y las herramientas fijadas para el repositorio. [Configuración](docs/SETUP.md)
2. Mantén los cambios dentro de la funcionalidad solicitada. Ubica cada cambio en el componente o capa que lo posee. [Arquitectura](docs/ARCHITECTURE.md)
3. Actualiza juntos `package.json` y `package-lock.json` si cambia una dependencia. Verifica la instalación con `npm ci`.
4. Ejecuta las validaciones del componente, la compilación y el flujo real. Registra los resultados de CI y SonarQube cuando correspondan. [CI](docs/CI-CD.md) · [SonarQube](docs/SONARQUBE.md)
5. Revisa el diff, actualiza la documentación y conserva las licencias del código de terceros. Describe cada etapa funcional en su commit.

Mantén los archivos descargados, los resultados generados y la configuración privada fuera de Git. Conserva las suites existentes y ejecuta las pruebas auxiliares fuera del repositorio. [Instrucciones permanentes](AGENTS.md)

# Sistema visual de CMMC

El diseño usa los colores, componentes y utilidades seleccionados de Tabler y Bootstrap. `src/styles.scss` declara las variables de color y espaciado de la aplicación. `src/styles/_breakpoints.scss` centraliza los puntos de quiebre de la navegación y el contenido. Los estilos de cada componente se mantienen junto a su plantilla.

| Patrón | Uso actual |
|---|---|
| Layout | Menú lateral plegable, menú móvil, barra superior, breadcrumbs, contenido y footer |
| Panel | Diagrama de servicios, tarjetas de disponibilidad, tabla de comprobaciones y enlaces de documentación |
| Estado | Indicadores con texto y color, alerta contextual, carga, cancelación y última comprobación |
| Preferencias | Formulario reactivo en diálogo nativo para elegir sistema, claro u oscuro |
| Avisos | Menú de notificaciones con el resultado reciente, o estado vacío |
| Error | Página 404 dentro del layout con enlace al panel |

Las preferencias de tema y plegado se guardan en el navegador. El tema «Sistema» sigue `prefers-color-scheme`. Los iconos de estado acompañan etiquetas explícitas. Usa enlaces para navegar, botones para acciones, regiones vivas para actualizaciones y foco visible para el teclado. [Integración de Tabler](TEMPLATE.md)

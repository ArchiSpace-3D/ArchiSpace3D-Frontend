# ArchiSpace3D Frontend (.NET MAUI)

**ArchiSpace3D.App** es la aplicación móvil multiplataforma de ArchiSpace3D diseñada con interfaces diferenciadas para **Arquitectos** (estilo Apple Cupertino Studio) y **Clientes** (feed visual y visor interactivo de planos), con editor CAD 2D/3D integrado, mediciones AR y notificaciones en tiempo real.

## Estructura del Proyecto (`archie-prueba1/`)

* `ArchiSpace3D.slnx` — Solución principal.
* `ArchiSpace3D.App/` — Proyecto .NET 10 MAUI (`RootNamespace: ArchiSpace3D`, `AssemblyName: ArchiSpace3D.App`).
  * `Models/` — Modelos de dominio separados (`AuthModels`, `ProyectoModels`, `DisenoModels`, `MedicionModels`, `ColaboracionModels`, `SugerenciaItem`, `JsonConverters`).
  * `Services/` y `Services/Api/` — Cliente API modular en clases parciales (`Core`, `Auth`, `Proyectos`, `Colaboracion`), `SignalRService`, `FirebasePushService`, `SystemNotificationService`, `CadBridgeService`, `StudioDataService`, `UiHelper`, `UserSession`.
  * `Helpers/` — `UiCardFactory` para componentes UI dinámicos reutilizables.
  * `Controls/` — Barras de navegación `ArchitectTabBar` y `FloatingTabBar`.
  * `Views/` y `Views/Architect/` — Vistas XAML y parciales de código detrás por rol (Estudio, CAD 2D/3D, Clientes, Medición AR, Perfil, Notificaciones y Sugerencias).
  * `Resources/Raw/cad/` — Motor CAD 2D/3D modular (`cad_styles.css`, `cad_core.js`, `cad_input.js`, `cad_render2d.js`, `cad_dxf.js`, `cad_engine3d.js`, `cad_templates.js`, `cad_interop.js`) + `three.min.js` y `OrbitControls.js` offline.

## Características Principales

* **Arquitectura por Roles:** Shell y experiencia dedicada para Arquitecto y Cliente con soporte completo de Modo Claro y Modo Oscuro.
* **Editor y Visor CAD 2D/3D Offline:** Trazado de muros, habitaciones, mobiliario, importación DXF, pines de sugerencias geolocalizados, historial de versiones y render 3D con Three.js local.
* **Notificaciones Nativas y en Tiempo Real:** Push FCM (canal Android de alta prioridad `archispace_alerts_high`), SignalR con deduplicación automática y apertura directa al tocar la notificación.
* **Mediciones AR y Manuales:** Captura de distancias y cómputos técnicos vinculados por proyecto.

## Compilación y Ejecución

1. Abre `archie-prueba1/ArchiSpace3D.slnx` en Visual Studio (con la carga de trabajo **.NET MAUI** y .NET 10 SDK) o compila desde CLI:
   ```powershell
   dotnet build archie-prueba1/ArchiSpace3D.slnx -f net10.0-android
   ```
2. Selecciona un emulador o dispositivo Android físico y ejecuta la aplicación.

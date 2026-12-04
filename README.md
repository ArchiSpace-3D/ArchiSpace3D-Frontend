# ArchiSpace3D Frontend (`ArchiSpace3D.App`)

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)
![.NET MAUI](https://img.shields.io/badge/UI-.NET%20MAUI-6E40C9?style=flat-square)
![Android](https://img.shields.io/badge/Platform-Android%20%7C%20iOS%20%7C%20Windows-3DDC84?style=flat-square&logo=android&logoColor=white)
![Three.js](https://img.shields.io/badge/3D%20Engine-Three.js%20Offline-000000?style=flat-square&logo=three.js)
![SignalR](https://img.shields.io/badge/Realtime-SignalR%20%2B%20FCM-007AFF?style=flat-square)

Aplicación móvil multiplataforma de **ArchiSpace3D** construida en **.NET 10 MAUI**, con interfaces diseñadas por rol para **Arquitectos** (estilo Apple Cupertino Studio) y **Clientes** (feed visual de seguimiento y visor CAD interactivo), motor CAD 2D/3D integrado offline, mediciones AR/manuales y notificaciones nativas en tiempo real.

> **Repositorio del Backend:** [ArchiSpace-3D/ArchiSpace3D-Backend](https://github.com/ArchiSpace-3D/ArchiSpace3D-Backend)

---

## Características Principales

| Módulo | Descripción |
| :--- | :--- |
| **Experiencia por Roles** | Flujos, navegación y diseño independientes para **Arquitecto** (`ArchitectTabBar`, estética Apple Light/Dark) y **Cliente** (`FloatingTabBar`, seguimiento visual y solicitudes por zona). |
| **Editor y Visor CAD 2D/3D** | Trazado de muros, rectángulos, habitaciones, puertas, ventanas y mobiliario; plantillas rápidas (`Estudio`, `Apartamento`, `Casa`), `Undo/Redo`, importación `.dxf`, captura PNG y render 3D local con **Three.js** sin depender de CDN. |
| **Historial de Versiones** | Guardado atómico de planos CAD por versión (`v1`, `v2`, ...), restauración de versión activa y recarga automática en clientes conectados. |
| **Sugerencias Geolocalizadas** | El cliente toca cualquier zona del plano para ubicar su solicitud con coordenadas exactas `(x, y)` y fotografía opcional; el arquitecto visualiza pines interactivos sobre el lienzo y aprueba o rechaza al instante. |
| **Espacios y Mediciones** | Registro de espacios físicos por proyecto, medición rápida con regla CAD 2D, módulo AR y cómputos técnicos por etapa y partida. |
| **Notificaciones Nativas y en Vivo** | Sincronización en tiempo real por **SignalR** + notificaciones push nativas en la bandeja del teléfono (**Firebase Cloud Messaging** con canal Android `archispace_alerts_high`), apertura directa al tocar la notificación y lectura en lote. |

---

## Estructura del Proyecto (`archie-prueba1/`)

```text
archie-prueba1/
├── ArchiSpace3D.slnx                    # Solución principal (.NET 10)
└── ArchiSpace3D.App/                    # Proyecto MAUI (AssemblyName: ArchiSpace3D.App)
    ├── Controls/                        # Barras de navegación (ArchitectTabBar, FloatingTabBar)
    ├── Helpers/                         # UiCardFactory y utilidades reutilizables de UI
    ├── Models/                          # Modelos de dominio separados (Auth, Proyecto, Diseño, Medición, Colaboración)
    ├── Platforms/                       # Configuración Android (FCM, NotificationChannel, MainActivity), iOS, Windows
    ├── Resources/
    │   ├── Images/                      # Íconos vectoriales SVG y recursos visuales (sin emojis)
    │   └── Raw/
    │       ├── cad_editor.html          # Contenedor liviano del editor/visor CAD
    │       ├── three.min.js             # Motor 3D Three.js empaquetado localmente
    │       ├── OrbitControls.js         # Control de cámara orbital 3D local
    │       └── cad/                     # Motor CAD modular (CSS + 7 módulos JS)
    │           ├── cad_styles.css
    │           ├── cad_core.js
    │           ├── cad_input.js
    │           ├── cad_render2d.js
    │           ├── cad_dxf.js
    │           ├── cad_engine3d.js
    │           ├── cad_templates.js
    │           └── cad_interop.js
    ├── Services/
    │   ├── Api/                         # ApiService modular en parciales (Core, Auth, Proyectos, Colaboracion)
    │   ├── CadBridgeService.cs          # Puente JS ↔ C#, Base64 UTF-8, DXF, pines y capturas PNG
    │   ├── FirebasePushService.cs       # Registro de token FCM y recepción de alertas push
    │   ├── SignalRService.cs            # Conexión a salas colaborativas en tiempo real
    │   ├── StudioDataService.cs         # Carga optimizada del portafolio y activación de salas
    │   ├── SystemNotificationService.cs # Bandeja nativa del sistema con deduplicación
    │   ├── UiHelper.cs                  # Temas Light/Dark, háptica y toasts
    │   └── UserSession.cs               # Sesión activa, JWT y URL base de la API
    └── Views/
        ├── Architect/                   # Estudio, Editor CAD, Clientes, Detalles y Perfil del Arquitecto
        └── *.xaml(.cs)                  # Login, Registro, Feed Cliente, Visor CAD, Medición AR, Espacios, Notificaciones, Sugerencias
```

---

## Requisitos Previos

- **.NET 10 SDK** con la carga de trabajo de **.NET MAUI** (`dotnet workload install maui`).
- **Visual Studio 2022/2026** (con soporte Android SDK / emulador o dispositivo físico con depuración USB) o CLI de .NET.
- Archivo `Platforms/Android/google-services.json` (ya configurado para el `ApplicationId: com.archispace.archie`) para pruebas de notificaciones Push FCM.

---

## Compilación y Ejecución

1. **Clonar el repositorio:**
   ```bash
   git clone https://github.com/ArchiSpace-3D/ArchiSpace3D-Frontend.git
   cd ArchiSpace3D-Frontend
   ```

2. **Compilar para Android desde CLI:**
   ```bash
   dotnet build archie-prueba1/ArchiSpace3D.slnx -f net10.0-android
   ```

3. **Ejecutar en emulador o dispositivo físico:**
   - Abre `archie-prueba1/ArchiSpace3D.slnx` en Visual Studio, selecciona tu dispositivo Android/iOS y presiona **Ejecutar**, o lanza desde consola:
   ```bash
   dotnet build -t:Run -f net10.0-android archie-prueba1/ArchiSpace3D.App/ArchiSpace3D.App.csproj
   ```

4. **Configuración del servidor API:**
   - Por defecto la app apunta al entorno desplegado en Railway definido en `ArchiSpace3D.App/Services/UserSession.cs` (`BaseUrl`). Si deseas apuntar a un backend local, actualiza dicha constante antes de compilar.

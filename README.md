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
| **Experiencia por Roles (MVVM)** | Flujos y navegación independientes para **Arquitecto** (`ArchitectTabBar`) y **Cliente** (`FloatingTabBar`), respaldados por `CommunityToolkit.Mvvm` (`BaseViewModel` y ViewModels por módulo) con soporte Light/Dark. |
| **Editor CAD Multi-Nivel 2D/3D/VR** | Trazado inteligente multi-piso (`Nivel 1`, `Nivel 2`, ... con calco translúcido 2D y losas entrepiso 3D), importación de modelos 3D reales **`.glb`/`.gltf`** vía `THREE.GLTFLoader` y activos empaquetados (`Mesa Nórdica`, `Luminaria Aro`, `Sillón Lounge`), plantillas rápidas, `.dxf`, captura PNG y recorrido **VR 1ª persona con giroscopio nativo de 9 ejes** (`VrGyroBridge` + `GyroMathHelper`). |
| **Historial de Versiones** | Guardado atómico de planos CAD por versión (`v1`, `v2`, ...), restauración de versión activa y recarga automática en clientes conectados. |
| **Sugerencias Geolocalizadas** | El cliente toca cualquier zona del plano para ubicar su solicitud con coordenadas exactas `(x, y)` y fotografía opcional; el arquitecto visualiza pines interactivos sobre el lienzo y aprueba o rechaza al instante. |
| **Espacios, AR y Reportes Técnicos** | Registro de espacios físicos por proyecto, regla CAD 2D, medición **AR** con cámara en tiempo real y exportación de cómputos a **Reporte Técnico HTML imprimible/PDF** y **hoja CSV (Excel)** (`ArMeasureReportHelper`). |
| **Notificaciones Nativas y en Vivo** | Sincronización en tiempo real por **SignalR** + notificaciones push nativas en la bandeja del teléfono (**Firebase Cloud Messaging** con canal Android `archispace_alerts_high`), apertura directa al tocar la notificación y lectura en lote. |

---

## Estructura del Proyecto (`archie-prueba1/`)

```text
archie-prueba1/
├── ArchiSpace3D.slnx                    # Solución principal (.NET 10)
├── ArchiSpace3D.Tests/                  # Suite xUnit (32 pruebas unitarias: reportes, AR, giroscopio, arquitectura y ViewModels)
└── ArchiSpace3D.App/                    # Proyecto MAUI (AssemblyName: ArchiSpace3D.App)
    ├── Controles/                       # Barras de navegación flotantes (ArchitectTabBar, FloatingTabBar)
    ├── Modelos/                         # DTOs y modelos (Auth, Proyecto, Diseño, Medición, Colaboración, SugerenciaItem)
    ├── ModelosVista/                    # ViewModels MVVM (BaseViewModel, Dashboard, ArchitectClients, Notifications, Spaces, Suggestions)
    ├── Platforms/                       # Configuración Android (FCM, MainActivity, SensorEventListener), iOS, MacCatalyst, Windows
    ├── Resources/
    │   ├── Images/                      # Íconos vectoriales SVG y recursos de marca
    │   └── Raw/
    │       ├── cad_editor.html          # Editor/visor CAD multi-nivel 2D/3D/VR
    │       ├── ar_viewer.html           # Visor de medición AR con cámara
    │       ├── three.min.js             # Motor 3D Three.js local
    │       ├── OrbitControls.js         # Control de cámara orbital 3D local
    │       ├── GLTFLoader.js            # Cargador local de modelos 3D .glb/.gltf
    │       ├── models/                  # Modelos .glb incluidos (mesa_nordica, luminaria_aro, sillon_lounge)
    │       ├── ar/                      # Módulos JS del módulo de medición AR
    │       └── cad/                     # Motor CAD modular (CSS, core, materials, input, render2d, dxf, engine3d, vr, templates, interop)
    ├── Servicios/
    │   ├── Api/                         # ApiService modular en parciales (Core, Auth, Proyectos, Colaboracion) + Refresh Token
    │   ├── ArMeasureHelper.cs           # Cálculos, unidades y validaciones de medición AR
    │   ├── ArMeasureReportHelper.cs     # Generación y exportación compartible de reportes HTML y CSV
    │   ├── CadBridgeService.cs          # Puente JS ↔ C#, DXF, .GLB Base64, pines y capturas PNG
    │   ├── VrGyroBridge.cs              # Lectura de sensor nativo de rotación 9 ejes hacia WebView VR
    │   ├── FirebasePushService.cs       # Registro de token FCM y recepción de alertas push
    │   ├── SignalRService.cs            # Conexión a salas colaborativas en tiempo real
    │   ├── StudioDataService.cs         # Carga rápida con caché local resiliente
    │   ├── SystemNotificationService.cs # Bandeja nativa del sistema con deduplicación
    │   ├── UiHelper.cs                  # Temas Light/Dark, háptica, control segmentado y toasts
    │   └── UserSession.cs               # Sesión activa, JWT, Refresh Token y URL base de la API
    ├── Utilidades/                      # ValidacionArchie y GyroMathHelper
    └── Vistas/                          # Vistas XAML organizadas en español (Acceso, Administracion, Arquitecto, Cliente, Compartidas, Diseno3D, MedicionAR)
```

---

## Requisitos Previos

- **.NET 10 SDK** con la carga de trabajo de **.NET MAUI** (`dotnet workload install maui`).
- **Visual Studio 2022/2026** (con soporte Android SDK / emulador o dispositivo físico con depuración USB) o CLI de .NET.
- Archivo `Platforms/Android/google-services.json` (ya configurado para el `ApplicationId: com.archispace.archie`) para pruebas de notificaciones Push FCM.

---

## Compilación y Pruebas

1. **Ejecutar suite de pruebas unitarias:**
   ```bash
   dotnet test archie-prueba1/ArchiSpace3D.Tests/ArchiSpace3D.Tests.csproj -v minimal
   ```

2. **Compilar para Android (Release) desde CLI:**
   ```bash
   dotnet build archie-prueba1/ArchiSpace3D.App/ArchiSpace3D.App.csproj -c Release -f net10.0-android
   ```

3. **Configuración del servidor API:**
   - Por defecto la app apunta al entorno desplegado en Railway definido en `ArchiSpace3D.App/Servicios/UserSession.cs` (`BaseUrl`). Si deseas apuntar a un backend local, actualiza dicha propiedad antes de compilar.

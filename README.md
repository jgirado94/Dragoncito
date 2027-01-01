# Dragoncito 🐉

Un dragón de bloques que vive en tu escritorio de Windows. Pasea, vuela, hace trucos, escupe fuego, come, duerme y te avisa si tu PC se calienta o se queda sin memoria.

![Dragoncito](docs/dragoncito.png)

*A tiny blocky desktop pet dragon for Windows that also warns you about high temperatures, RAM and VRAM. The app is in Spanish. No installer, no telemetry: [download the .exe](https://github.com/jgirado94/Dragoncito/releases/latest/download/Dragoncito.exe) or build it yourself in seconds.*

## Descargar y usar

1. **[Descarga Dragoncito.exe](https://github.com/jgirado94/Dragoncito/releases/latest/download/Dragoncito.exe)**. Es un solo archivo para Windows 10 y 11.
2. Ábrelo. No hay que instalar nada.
3. Haz clic derecho en el dragón para ver todo lo que puede hacer.

El programa no está firmado, así que es normal que Windows muestre un aviso al abrirlo. No desactives ninguna protección. Puedes comparar su SHA256 con el que aparece en la [página de descarga](https://github.com/jgirado94/Dragoncito/releases/latest), leer el código o, si lo prefieres, compilar tu propio `.exe`.

## Qué hace

- **Vuela y hace trucos:** rizo, tonel, torbellino de fuego, picado y pasada de fuego.
- **Come:** si le das de comer mientras vuela, la comida cae y él la caza en el aire.
- **Se marea** si lo agarras y le das muchas vueltas con el ratón.
- **Lánzalo:** si lo sueltas con impulso, da una voltereta y sale volando.
- **Te avisa** cuando el procesador, la memoria, el disco, las temperaturas o la memoria gráfica (VRAM) pasan del límite que elijas.
- **Te saluda y charla contigo:** da los buenos días, tardes o noches y de vez en cuando pregunta cómo vas. Haz clic en él para responder, o apágalo en el menú.
- **No molesta:** se aparta o se esconde cuando hay un juego o algo a pantalla completa.
- **Ocho colores y cuatro tamaños**, y sonidos que se pueden apagar.
- Guarda un secreto en el menú de comida. Prueba a abrirlo con **Mayús** pulsada.

## Compilarlo tú mismo

No hace falta instalar nada: usa el compilador de C# que ya trae Windows.

1. Descarga el código (**Code → Download ZIP**) y descomprímelo.
2. Abre PowerShell en esa carpeta y ejecuta:

```powershell
.\compilar.ps1
```

3. Abre `Dragoncito.exe`, que aparece en la misma carpeta.

Si PowerShell no te deja ejecutar el script, puedes leerlo antes: es una única llamada a `csc.exe`.

## Qué toca en tu PC

Puedes comprobarlo todo en `src`:

| Qué | Para qué | Dónde |
|---|---|---|
| Uso de procesador, memoria y disco | Los avisos | `Monitor.cs` |
| `http://127.0.0.1:8085` (tu propio PC) | Temperaturas, si usas LibreHardwareMonitor | `Monitor.cs` |
| `nvidia-smi.exe`, si existe | Temperatura y VRAM de tarjetas NVIDIA | `Monitor.cs` |
| Ventana activa y ruta de su programa; lista de juegos que guarda Windows (solo lectura) | Saber si estás jugando y apartarse | `Juegos.cs` |
| `%APPDATA%\DragoncitoBloques\ajustes.ini` | Guardar tus ajustes | `App.cs` |
| Arranque con Windows | Solo si marcas «Abrir al iniciar Windows» | `App.cs` |

El código no se conecta a Internet, no recoge datos y no pide permisos de administrador.

## Temperatura del procesador (opcional)

Windows no la ofrece directamente. Si quieres verla, usa [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) y activa **Options → Remote Web Server → Run**. Es un proyecto aparte y sí pide permisos de administrador.

Si usas otro puerto, añade `puerto=NUMERO` a `ajustes.ini`.

## Desinstalar

Desmarca «Abrir al iniciar Windows», elige **Salir** y borra `Dragoncito.exe` y la carpeta `%APPDATA%\DragoncitoBloques`.

## Cómo está hecho

C# y Windows Forms, sin dependencias. El dragón es un modelo 3D de cubos dibujado por un motor propio en `Render.cs`; sus movimientos están en `Dragon.cs`. Los dibujos y sonidos de este repositorio se generaron por código.

## Licencia

[MIT](LICENSE). Puedes usarlo, modificarlo y compartirlo.

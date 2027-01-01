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
- **Panel de iconos:** haz clic derecho en el dragón y se abre un panel pequeño a su lado. Señala una casilla para ver qué hace; los avisos y el tamaño también cambian con la rueda del ratón.
- **No molesta:** se aparta o se esconde cuando hay un juego o algo a pantalla completa.
- **Ocho colores y cuatro tamaños**, y sonidos que se pueden apagar.
- Guarda un secreto en la comida. Prueba a entrar en ella con **Mayús** pulsada.

![Panel de opciones](docs/panel.png)

## Pon tus propios sonidos

Puedes cambiar cualquier sonido sin tocar el programa:

1. Crea una carpeta llamada `sonidos` al lado de `Dragoncito.exe`.
2. Mete en ella tus archivos **WAV** con estos nombres. Basta con los que quieras cambiar; los demás siguen igual.
3. Cierra el dragón desde su menú y vuelve a abrirlo.

| Archivo | Cuándo suena |
|---|---|
| `comer1.wav`, `comer2.wav`, `comer3.wav` | Cada mordisco |
| `eructo.wav` | Al terminar de comer |
| `vomito.wav` | Cuando se marea demasiado |
| `muerte.wav` | Al morir (es parte del secreto) |
| `huevo1.wav`, `huevo2.wav`, `huevo3.wav` | Cada grieta del huevo |
| `romper.wav`, `nacer.wav` | Al romperse el huevo y al nacer |

Tienen que ser WAV normales (PCM); los MP3 y OGG no funcionan si no los conviertes antes. Para volver a los originales, borra la carpeta. Puedes usar en tu PC los sonidos que tengas, pero no compartas los que no sean tuyos o no tengan una licencia libre.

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
| Posición del ratón; botones del ratón y tecla Mayús solo con el panel abierto | Mirar hacia el ratón, cerrar el panel si pulsas fuera y enseñar el secreto | `App.cs`, `Panel.cs`, `Opciones.cs` |
| Arranque con Windows | Solo si marcas «Abrir al iniciar Windows» | `App.cs` |

El código no se conecta a Internet, no recoge datos y no pide permisos de administrador.

## Temperatura del procesador (opcional)

Windows no la ofrece directamente. Si quieres verla, usa [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) y activa **Options → Remote Web Server → Run**. Es un proyecto aparte y sí pide permisos de administrador.

Si usas otro puerto, añade `puerto=NUMERO` a `ajustes.ini`.

## Desinstalar

Desmarca «Abrir al iniciar Windows», elige **Salir** y borra `Dragoncito.exe` y la carpeta `%APPDATA%\DragoncitoBloques`.

## Cómo está hecho

C# y Windows Forms, sin dependencias. El dragón es un modelo 3D de cubos dibujado por un motor propio en `Render.cs`; sus movimientos están en `Dragon.cs`. Los dibujos y sonidos de este repositorio se generaron por código, menos `vomito.wav`, que es un recorte de [human_vomit_puke_barf.wav](https://freesound.org/people/Vaporpup/sounds/587160/), de Vaporpup (CC0).

## Licencia

[MIT](LICENSE). Puedes usarlo, modificarlo y compartirlo.

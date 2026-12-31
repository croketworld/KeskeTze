<h1 align="center">KeskeTze</h1>

<p align="center"><b><a href="#es">Español</a> · <a href="#en">English</a></b></p>

---

<a id="es"></a>

## Español

KeskeTze explica qué es cada proceso y servicio de Windows, y termina los que elijas. Lo que Windows necesita para funcionar no se puede terminar. Tiene una ventana y un programa de consola.

![Ventana de KeskeTze con los procesos en marcha](docs/images/procesos-es.png)

[Manual de usuario en PDF](docs/KeskeTze-manual-es.pdf)

[Funciones](#es-funciones) · [Instalación](#es-instalacion) · [Ventana](#es-ventana) · [Consola](#es-consola) · [Límites](#es-limites) · [Compilar y probar](#es-compilar) · [Licencia](#es-licencia)

<a id="es-funciones"></a>

### Funciones

- **Explica** para qué sirve cada proceso o servicio, quién lo hace y qué archivo usa.
- **Busca mientras escribes**, por nombre o por PID.
- **Termina varios a la vez** y dice cómo ha ido cada uno.
- **Protege Windows:** los procesos y servicios vitales están ocultos y bloqueados.
- **Avisa** antes de terminar más de tres y cuando otros servicios necesitan el que vas a detener.
- **Lista negra** con lo que no quieres, marcado en rojo.
- **Registro** de cada intento, con su resultado.
- **Español e inglés**, en la ventana y en la consola.

<a id="es-instalacion"></a>

### Instalación

Todavía no hay descargas: se compila desde el código. Necesitas Windows, el [SDK de .NET 11](https://dotnet.microsoft.com/download) y Git.

```bash
git clone https://github.com/croketworld/KeskeTze.git
cd KeskeTze
dotnet build KeskeTze --configuration Release
```

El programa queda en `KeskeTze\bin\Release\net11.0-windows\KeskeTze.exe`. Al abrirlo, Windows pide permiso de administrador.

Para usarlo también en la consola:

```bash
dotnet pack KeskeTze.CLI --configuration Release --output artifacts
dotnet tool install --global CroketWorld.KeskeTze --add-source artifacts
```

<a id="es-ventana"></a>

### Ventana

Marca lo que quieras y pulsa **Terminar Selección**. Con doble clic, o con Intro, ves qué es.

| Tecla | Para qué sirve |
| --- | --- |
| Ctrl+F | Buscar |
| F5 | Refrescar la lista |
| Alt+P, Alt+S | Ver los procesos o los servicios |
| Alt+O | Mostrar u ocultar los críticos |
| Espacio | Marcar o desmarcar |
| Supr | Terminar lo marcado |

Pulsa el título **✓** para marcar todo lo que se ve. Mientras termina varios, el botón pasa a ser **Cancelar**.

<a id="es-consola"></a>

### Consola

`kesketze` abre un menú. También puedes usar opciones:

| Opción | Para qué sirve |
| --- | --- |
| `--list processes` o `services` | Ver los procesos o los servicios |
| `--search TEXTO` | Con `--list`, solo los que tienen ese texto o número |
| `--all` | Con `--list`, también los que Windows necesita |
| `--json` | Con `--list`, en formato JSON |
| `--details NOMBRE` | Explicar un proceso, por nombre o PID |
| `--stop NOMBRE` | Terminar un proceso, por nombre o PID. Se puede repetir |
| `--services` | Con `--details` o `--stop`, un servicio |
| `--yes` | No preguntar, aunque sean más de tres |
| `--with-dependents` | Detener también los servicios que lo necesitan |
| `--silent` | Con `--stop`, mostrar solo los errores y no preguntar |
| `--log ARCHIVO` | Usar otro archivo para el registro |
| `--output ARCHIVO` | Guardar también el resultado en un archivo |
| `--lang es` o `en` | Idioma del programa |
| `--menu`, `--support`, `--version`, `--help` | Menú, informar de un problema, versión o ayuda |

Para terminar algo, abre la consola como administrador. El programa termina con 0 si todo va bien, con 1 si hay un problema y con 2 si una opción no es correcta.

<a id="es-limites"></a>

### Límites

- Terminar un proceso pierde lo que no hayas guardado en él.
- Las explicaciones son las que da el autor de cada programa. Si no hay ninguna, lo dice.
- Un antivirus u otro programa protegido puede negarse a terminar.
- Espera 10 segundos a cada proceso o servicio.

La configuración y el registro están en `%LOCALAPPDATA%\CroketWorld\KeskeTze`.

<a id="es-compilar"></a>

### Compilar y probar

```bash
dotnet build KeskeTze.slnx --configuration Release
dotnet test KeskeTze.Tests --configuration Release
```

`KeskeTze.Window.Tests` abre la ventana mientras dura, con procesos simulados. Las que usan procesos, servicios, ratón, navegador y escala de verdad solo funcionan con `KESKETZE_DISPOSABLE_WINDOWS=1`: úsalas en un Windows desechable, como Windows Sandbox. GitHub las pasa en cada cambio.

| Carpeta | Contenido |
| --- | --- |
| `KeskeTze.Core` | Biblioteca que lista, explica y termina |
| `KeskeTze` | Ventana |
| `KeskeTze.CLI` | Programa de consola |
| `KeskeTze.Tests`, `KeskeTze.Window.Tests` | Pruebas |

<a id="es-licencia"></a>

### Créditos y licencia

Creado por [CroketWorld](https://croket.tech). Licencia MIT: consulta [LICENSE](LICENSE).

---

<a id="en"></a>

## English

KeskeTze explains what each Windows process and service is, and ends the ones you choose. What Windows needs in order to work cannot be ended. It has a window and a console program.

![KeskeTze window with the running processes](docs/images/processes-en.png)

[User manual in PDF](docs/KeskeTze-manual-en.pdf)

[Features](#en-features) · [Installation](#en-installation) · [Window](#en-window) · [Console](#en-console) · [Limits](#en-limits) · [Building and testing](#en-building) · [Licence](#en-licence)

<a id="en-features"></a>

### Features

- **Explains** what each process or service is for, who makes it and which file it uses.
- **Searches while you type**, by name or by PID.
- **Ends several at once** and says how each one went.
- **Protects Windows:** vital processes and services are hidden and blocked.
- **Warns you** before ending more than three, and when other services need the one you are going to stop.
- **Blacklist** with what you do not want, marked in red.
- **Log** of every attempt, with its result.
- **Spanish and English**, in the window and in the console.

<a id="en-installation"></a>

### Installation

There are no downloads yet: build it from the source code. You need Windows, the [.NET 11 SDK](https://dotnet.microsoft.com/download) and Git.

```bash
git clone https://github.com/croketworld/KeskeTze.git
cd KeskeTze
dotnet build KeskeTze --configuration Release
```

The program is in `KeskeTze\bin\Release\net11.0-windows\KeskeTze.exe`. When you open it, Windows asks for administrator permission.

To use it in the console too:

```bash
dotnet pack KeskeTze.CLI --configuration Release --output artifacts
dotnet tool install --global CroketWorld.KeskeTze --add-source artifacts
```

<a id="en-window"></a>

### Window

Tick what you want and press **End Selection**. Double-click a row, or press Enter, to see what it is.

| Key | What it does |
| --- | --- |
| Ctrl+F | Search |
| F5 | Refresh the list |
| Alt+P, Alt+S | See the processes or the services |
| Alt+O | Show or hide the critical ones |
| Space | Tick or untick |
| Del | End what is ticked |

Click the **✓** title to tick everything shown. While it ends several, the button becomes **Cancel**.

<a id="en-console"></a>

### Console

`kesketze` opens a menu. You can also use options:

| Option | What it does |
| --- | --- |
| `--list processes` or `services` | See the processes or the services |
| `--search TEXT` | With `--list`, only the ones with that text or number |
| `--all` | With `--list`, also the ones that Windows needs |
| `--json` | With `--list`, as JSON |
| `--details NAME` | Explain a process, by name or PID |
| `--stop NAME` | End a process, by name or PID. It can be repeated |
| `--services` | With `--details` or `--stop`, a service |
| `--yes` | Do not ask, even if there are more than three |
| `--with-dependents` | Also stop the services that need it |
| `--silent` | With `--stop`, only show errors and do not ask |
| `--log FILE` | Use another file for the log |
| `--output FILE` | Also save the result in a file |
| `--lang es` or `en` | Language of the program |
| `--menu`, `--support`, `--version`, `--help` | Menu, report a problem, version or help |

To end something, open the console as administrator. The program exits with 0 if all goes well, with 1 if there is a problem and with 2 if an option is wrong.

<a id="en-limits"></a>

### Limits

- Ending a process loses what you have not saved in it.
- The explanations are the ones that the author of each program gives. If there is none, it says so.
- An antivirus or another protected program can refuse to end.
- It waits 10 seconds for each process or service.

The settings and the log are in `%LOCALAPPDATA%\CroketWorld\KeskeTze`.

<a id="en-building"></a>

### Building and testing

```bash
dotnet build KeskeTze.slnx --configuration Release
dotnet test KeskeTze.Tests --configuration Release
```

`KeskeTze.Window.Tests` opens the window while it lasts, with simulated processes. The ones with the real processes, services, mouse, browser and scale only work with `KESKETZE_DISPOSABLE_WINDOWS=1`: use them in a Windows that you can throw away, such as Windows Sandbox. GitHub runs them in every change.

| Folder | Contents |
| --- | --- |
| `KeskeTze.Core` | Library that lists, explains and ends |
| `KeskeTze` | Window |
| `KeskeTze.CLI` | Console program |
| `KeskeTze.Tests`, `KeskeTze.Window.Tests` | Tests |

<a id="en-licence"></a>

### Credits and licence

Created by [CroketWorld](https://croket.tech). MIT licence: see [LICENSE](LICENSE).

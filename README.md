<h1 align="center">KeskeTze</h1>

<p align="center"><b><a href="#es">Español</a> · <a href="#en">English</a></b></p>

---

<a id="es"></a>

## Español

KeskeTze quiere explicar qué es cada servicio y proceso de Windows. El nombre juega con «¿qué es eso?».

> **Prototipo.** La ventana está vacía. Lo que hay son bibliotecas que servirán de base.

[Qué hay hoy](#es-hoy) · [Qué falta](#es-falta) · [Requisitos y compilación](#es-compilar) · [Código](#es-codigo) · [Créditos y licencia](#es-licencia)

<a id="es-hoy"></a>

### Qué hay hoy

- Un modelo para describir servicios y procesos: nombre, alias, tipo y ruta.
- Funciones para crear identificadores GUID que siempre salen iguales a partir de un número.
- Funciones para obtener el nombre de un programa a partir de su ruta.

<a id="es-falta"></a>

### Qué falta

- Buscar los servicios y procesos del equipo y mostrarlos en la ventana.
- Corregir la función que abrevia un nombre largo, que ahora siempre falla.
- Pruebas automáticas y capturas de la aplicación.

La [lista de tareas](ToDo.md) recoge más detalles.

<a id="es-compilar"></a>

### Requisitos y compilación

Necesitas Windows y el [SDK de .NET 10](https://dotnet.microsoft.com/download). No hay descargas: se compila desde el código.

```powershell
git clone https://github.com/croketworld/KeskeTze.git
cd KeskeTze
dotnet build KeskeTze.slnx --configuration Release
```

<a id="es-codigo"></a>

### Código

| Carpeta | Contenido |
| --- | --- |
| `KeskeTze` | Aplicación de ventana |
| `KeskeTzeModelLibrary` | Modelo de servicios y procesos |
| `KeskeTzeBLLibrary` | Funciones para servicios y procesos |
| `Crkw.BL.KeskeTzeLib` | Nombres e identificadores |

<a id="es-licencia"></a>

### Créditos y licencia

Creado por [CroketWorld](https://croket.tech). Licencia MIT: consulta [LICENSE.txt](LICENSE.txt).

---

<a id="en"></a>

## English

KeskeTze aims to explain what each Windows service and process is. The name plays on the Spanish for "what is that?".

> **Prototype.** The window is empty. What exists is a set of libraries to build on.

[What there is today](#en-today) · [What is missing](#en-missing) · [Requirements and building](#en-building) · [Code](#en-code) · [Credits and licence](#en-licence)

<a id="en-today"></a>

### What there is today

- A model for describing services and processes: name, alias, type and path.
- Functions for creating GUID identifiers that always come out the same from a given number.
- Functions for getting a program's name from its path.

<a id="en-missing"></a>

### What is missing

- Finding the computer's services and processes and showing them in the window.
- Fixing the function that shortens a long name, which currently always fails.
- Automated tests and screenshots of the app.

The [to-do list](ToDo.md), in Spanish, has more details.

<a id="en-building"></a>

### Requirements and building

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download). There are no downloads: you build it from the source code.

```powershell
git clone https://github.com/croketworld/KeskeTze.git
cd KeskeTze
dotnet build KeskeTze.slnx --configuration Release
```

<a id="en-code"></a>

### Code

| Folder | Contents |
| --- | --- |
| `KeskeTze` | Desktop app |
| `KeskeTzeModelLibrary` | Model of services and processes |
| `KeskeTzeBLLibrary` | Functions for services and processes |
| `Crkw.BL.KeskeTzeLib` | Names and identifiers |

<a id="en-licence"></a>

### Credits and licence

Created by [CroketWorld](https://croket.tech). MIT licence: see [LICENSE.txt](LICENSE.txt).

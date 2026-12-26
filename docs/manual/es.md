---
title: KeskeTze
subtitle: Manual de usuario · versión 0.0.1
lang: es-ES
---

# Qué hace

KeskeTze te dice qué es cada proceso y servicio de Windows, y termina los que elijas. Lo que Windows necesita para funcionar está bloqueado: no se puede terminar por error.

Un **proceso** es un programa en marcha. Un **servicio** es un programa que Windows mantiene en marcha sin ventana.

# Instalar

Necesitas Windows, [Git](https://git-scm.com/downloads) y el [SDK de .NET 11](https://dotnet.microsoft.com/download). Abre una consola y escribe:

```
git clone https://github.com/croketworld/KeskeTze.git
cd KeskeTze
dotnet build KeskeTze --configuration Release
```

El programa queda en `KeskeTze\bin\Release\net11.0-windows\KeskeTze.exe`. Al abrirlo, Windows pide permiso de administrador: sin él solo podrías mirar.

# Encontrar un proceso

![Procesos en marcha, con uno marcado](../images/procesos-es.png)

1. Escribe en el buscador parte del nombre o su PID, que es el número que Windows da a cada proceso. La lista cambia mientras escribes.
2. Haz doble clic en una fila para saber para qué sirve, quién lo hace y qué archivo usa.
3. Pulsa el título de una columna para ordenar la lista.

Los procesos que Windows necesita están ocultos. Para verlos, quita la marca de **Ocultar procesos críticos del sistema**.

# Terminar procesos

> Al terminar un programa se pierde lo que no hayas guardado en él.

1. Marca la casilla de cada proceso. El título **✓** marca todos los que se ven.
2. Pulsa **Terminar Selección**.
3. Si son más de tres, o si el buscador esconde alguno de los marcados, lee la lista y confirma.

Abajo aparece cómo ha ido. Mientras termina varios, el botón pasa a ser **Cancelar**: los que ya han terminado no vuelven, pero los demás se quedan como están.

Si eliges uno que Windows necesita, no pasa nada: el programa lo bloquea y te avisa.

![Aviso de proceso vital bloqueado](../images/bloqueado-es.png)

# Detener servicios

![Servicios de Windows](../images/servicios-es.png)

1. Pulsa **Servicios de Windows**.
2. Marca el servicio y pulsa **Terminar Selección**.
3. Si otros servicios lo necesitan, KeskeTze los nombra. Si aceptas, también se detienen.

Un servicio detenido puede volver a ponerse en marcha al reiniciar Windows.

# Elegir la configuración

![Ventana de configuración](../images/configuracion-es.png)

| Ajuste | Para qué sirve |
| --- | --- |
| Lista negra | Procesos y servicios que no quieres, uno por línea. Se ven en rojo; no se terminan solos. |
| Colores | Como Windows, claro u oscuro. Cambia al volver a abrir el programa. |
| Idioma | Español o inglés. Cambia al guardar. |

# Usar el teclado

| Tecla | Para qué sirve |
| --- | --- |
| Ctrl+F | Buscar |
| F5 | Refrescar la lista |
| Alt+P, Alt+S | Ver los procesos o los servicios |
| Alt+O | Mostrar u ocultar los críticos |
| Espacio | Marcar o desmarcar |
| Intro | Explicar |
| Supr | Terminar lo marcado |

# Usar la consola

Para tener la orden `kesketze`, escribe en la carpeta del código:

```
dotnet pack KeskeTze.CLI --configuration Release --output artifacts
dotnet tool install --global CroketWorld.KeskeTze --add-source artifacts
```

| Quiero… | Escribo… |
| --- | --- |
| Ver los procesos | `kesketze --list processes` |
| Buscar un servicio | `kesketze --list services --search audio` |
| Saber qué es un proceso | `kesketze --details notepad` |
| Terminar un proceso | `kesketze --stop notepad` |
| Detener un servicio | `kesketze --services --stop Spooler` |
| Guardar la lista en un archivo | `kesketze --list processes --output lista.txt` |
| Ver todas las opciones | `kesketze --help` |

Para terminar algo, abre la consola como administrador. Con **Ctrl+C** dejas de terminar los que faltan.

Si escribes solo `kesketze`, se abre un menú. Escribe el número de la opción y pulsa Intro.

# Si algo no va bien

| Qué pasa | Qué puedes hacer |
| --- | --- |
| «Acceso denegado» | Windows o el propio programa lo protegen, como pasa con muchos antivirus. No se puede terminar desde aquí. |
| «Hay que abrir el programa como administrador» | Cierra KeskeTze, ábrelo otra vez y acepta el permiso. |
| «Sigue en marcha después de 10 segundos» | Espera un poco y pulsa **Refrescar**. |
| Dice que no puede leer la configuración | Usa la inicial. La anterior queda en la misma carpeta, acabada en `.broken`. |
| Un proceso vuelve a aparecer | Otro programa lo abre de nuevo. Mira en la explicación quién lo hace. |
| Es otra cosa | Pulsa **Informar de un problema** en la configuración, o escribe `kesketze --support`. |

Cada intento queda apuntado en `%LOCALAPPDATA%\CroketWorld\KeskeTze\stopped.log`.

# Desinstalar

Borra la carpeta `KeskeTze` y la carpeta `%LOCALAPPDATA%\CroketWorld\KeskeTze`, que guarda la configuración y el registro. Si instalaste la consola:

```
dotnet tool uninstall --global CroketWorld.KeskeTze
```
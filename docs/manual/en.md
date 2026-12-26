---
title: KeskeTze
subtitle: User manual · version 0.0.1
lang: en-GB
---

# What it does

KeskeTze tells you what each Windows process and service is, and ends the ones you choose. What Windows needs in order to work is blocked: it cannot be ended by mistake.

A **process** is a running program. A **service** is a program that Windows keeps running without a window.

# Install

You need Windows, [Git](https://git-scm.com/downloads) and the [.NET 11 SDK](https://dotnet.microsoft.com/download). Open a console and type:

```
git clone https://github.com/croketworld/KeskeTze.git
cd KeskeTze
dotnet build KeskeTze --configuration Release
```

The program is in `KeskeTze\bin\Release\net11.0-windows\KeskeTze.exe`. When you open it, Windows asks for administrator permission: without it you could only look.

# Find a process

![Running processes, with one ticked](../images/processes-en.png)

1. In the search box, type part of the name or its PID, the number that Windows gives each process. The list changes while you type.
2. Double-click a row to see what it is for, who makes it and which file it uses.
3. Click the title of a column to sort the list.

The processes that Windows needs are hidden. To see them, untick **Hide critical system processes**.

# End processes

> Ending a program loses anything you have not saved in it.

1. Tick the box of each process. The **✓** title ticks all the ones shown.
2. Press **End Selection**.
3. If there are more than three, or if the search hides any of the ticked ones, read the list and confirm.

The result appears at the bottom. While it ends several, the button becomes **Cancel**: the ones that have already ended do not come back, but the rest stay as they are.

If you choose one that Windows needs, nothing happens: the program blocks it and tells you.

![Message about a blocked vital process](../images/blocked-en.png)

# Stop services

![Windows services](../images/services-en.png)

1. Press **Windows Services**.
2. Tick the service and press **End Selection**.
3. If other services need it, KeskeTze names them. If you agree, they stop too.

A stopped service may start again when you restart Windows.

# Choose the settings

![Settings window](../images/settings-en.png)

| Setting | What it is for |
| --- | --- |
| Blacklist | Processes and services that you do not want, one per line. They are shown in red; they are not ended on their own. |
| Colours | Same as Windows, light or dark. It changes when you open the program again. |
| Language | Spanish or English. It changes when you save. |

# Use the keyboard

| Key | What it does |
| --- | --- |
| Ctrl+F | Search |
| F5 | Refresh the list |
| Alt+P, Alt+S | See the processes or the services |
| Alt+O | Show or hide the critical ones |
| Space | Tick or untick |
| Enter | Explain |
| Del | End what is ticked |

# Use the console

To have the `kesketze` command, type in the source code folder:

```
dotnet pack KeskeTze.CLI --configuration Release --output artifacts
dotnet tool install --global CroketWorld.KeskeTze --add-source artifacts
```

| I want to… | I type… |
| --- | --- |
| See the processes | `kesketze --list processes` |
| Look for a service | `kesketze --list services --search audio` |
| Know what a process is | `kesketze --details notepad` |
| End a process | `kesketze --stop notepad` |
| Stop a service | `kesketze --services --stop Spooler` |
| Save the list to a file | `kesketze --list processes --output list.txt` |
| See all the options | `kesketze --help` |

To end something, open the console as administrator. **Ctrl+C** leaves the remaining ones alone.

If you type only `kesketze`, a menu opens. Type the number of the option and press Enter.

# If something goes wrong

| What happens | What you can do |
| --- | --- |
| "Access denied" | Windows or the program itself protects it, as many antivirus programs do. It cannot be ended from here. |
| "The program must be opened as administrator" | Close KeskeTze, open it again and accept the permission. |
| "It is still running after 10 seconds" | Wait a little and press **Refresh**. |
| It says that the settings cannot be read | It uses the first ones. The old ones stay in the same folder, ending in `.broken`. |
| A process comes back | Another program opens it again. The explanation says who makes it. |
| Something else | Press **Report a problem** in the settings, or type `kesketze --support`. |

Every attempt is written in `%LOCALAPPDATA%\CroketWorld\KeskeTze\stopped.log`.

# Uninstall

Delete the `KeskeTze` folder and the `%LOCALAPPDATA%\CroketWorld\KeskeTze` folder, which keeps the settings and the log. If you installed the console:

```
dotnet tool uninstall --global CroketWorld.KeskeTze
```
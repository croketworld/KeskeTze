using KeskeTze.Core;

namespace KeskeTze.CLI;

/// <summary>Long texts of the console program.</summary>
internal static class ConsoleTexts
{
    public static string Version => typeof(ConsoleTexts).Assembly.GetName().Version!.ToString(3);

    public static string Help => Local.T(
        $"""
        KeskeTze {Version} — CroketWorld
        Explica qué es cada proceso y servicio de Windows, y termina los que elijas.

        USO
          kesketze [opciones]

        Sin argumentos se abre el menú.

        VER
          --list processes          Muestra los procesos.
          --list services           Muestra los servicios.
          --search <texto>          Con --list, solo los que tienen ese texto o número.
          --all                     Con --list, también los que Windows necesita.
          --json                    Con --list, en formato JSON.
          --details <nombre o PID>  Explica un proceso. Con --services, un servicio.

        TERMINAR (como administrador)
          --stop <nombre o PID>     Termina los procesos con ese nombre o número.
                                    Se puede repetir. Con --services, detiene servicios.
          --yes                     No pregunta, aunque sean más de {TaskKeeper.MaximumWithoutAsking}.
          --with-dependents         Detiene también los servicios que lo necesitan.
          --silent                  Solo muestra los errores. No pregunta.
          --log <archivo>           Usa otro archivo para el registro.

        OTRAS
          --output <archivo>        Guarda también el resultado en un archivo.
          --lang <es|en>            Idioma del programa.
          --menu, --support, --version, -h, --help

        Lo que Windows necesita para funcionar nunca se termina.
        """,
        $"""
        KeskeTze {Version} — CroketWorld
        Explains what each process and service of Windows is, and ends the ones that you choose.

        USAGE
          kesketze [options]

        Without arguments, the menu opens.

        SEE
          --list processes         Shows the processes.
          --list services          Shows the services.
          --search <text>          With --list, only the ones with that text or number.
          --all                    With --list, also the ones that Windows needs.
          --json                   With --list, as JSON.
          --details <name or PID>  Explains a process. With --services, a service.

        END (as administrator)
          --stop <name or PID>     Ends the processes with that name or number.
                                   It can be repeated. With --services, stops services.
          --yes                    Does not ask, even if there are more than {TaskKeeper.MaximumWithoutAsking}.
          --with-dependents        Also stops the services that need it.
          --silent                 Only shows errors. It does not ask.
          --log <file>             Uses another file for the log.

        OTHER
          --output <file>          Also saves the result in a file.
          --lang <es|en>           Language of the program.
          --menu, --support, --version, -h, --help

        What Windows needs in order to work is never ended.
        """);

    public static string Menu => Local.T(
        """

        1. Ver los procesos
        2. Ver los servicios
        3. Qué es un proceso
        4. Qué es un servicio
        5. Terminar procesos
        6. Detener servicios
        7. Ayuda
        8. Idioma: English
        9. Informar de un problema
        0. Salir
        """,
        """

        1. See the processes
        2. See the services
        3. What a process is
        4. What a service is
        5. End processes
        6. Stop services
        7. Help
        8. Language: Español
        9. Report a problem
        0. Exit
        """);
}

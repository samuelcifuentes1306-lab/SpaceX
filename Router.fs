namespace SpaceX

open System
open System.IO
open System.Threading
open System.Threading.Tasks

[<AutoOpen>]
module Router =

    // esto se activa cuando el juego tiene que cerrarse
    let cts = new CancellationTokenSource()

    // flujo de stdin para cuando no hay consola
    let mutable stdinStream : System.IO.Stream option = None

    // lee una tecla desde el teclado, funciona en cualquier terminal
    let rec leerTecla () =
        async {
            try
                let! k = Task.Run(fun () -> Console.ReadKey true) |> Async.AwaitTask
                return Some k
            with _ ->
                // fallback para vs code y terminales sin consola
                try
                    let stdin =
                        match stdinStream with
                        | Some s -> s
                        | None ->
                            let s = Console.OpenStandardInput()
                            stdinStream <- Some s
                            s
                    let buffer = Array.zeroCreate<byte> 1
                    let! _ = stdin.ReadAsync(buffer, 0, 1) |> Async.AwaitTask
                    let b = buffer[0]
                    match b with
                    | 27uy -> // escape o inicio de secuencia de flecha
                        let nextBuf = Array.zeroCreate<byte> 2
                        let readTask = stdin.ReadAsync(nextBuf, 0, 2)
                        let timeoutTask = Task.Delay(15)
                        let! completed = Task.WhenAny(readTask, timeoutTask) |> Async.AwaitTask
                        if completed = readTask && readTask.Result >= 2 && nextBuf[0] = 91uy then
                            match nextBuf[1] with
                            | 65uy -> return Some (ConsoleKeyInfo('\u001b', ConsoleKey.UpArrow, false, false, false))
                            | 66uy -> return Some (ConsoleKeyInfo('\u001b', ConsoleKey.DownArrow, false, false, false))
                            | 67uy -> return Some (ConsoleKeyInfo('\u001b', ConsoleKey.RightArrow, false, false, false))
                            | 68uy -> return Some (ConsoleKeyInfo('\u001b', ConsoleKey.LeftArrow, false, false, false))
                            | _ -> return Some (ConsoleKeyInfo('\u001b', ConsoleKey.Escape, false, false, false))
                        else
                            return Some (ConsoleKeyInfo('\u001b', ConsoleKey.Escape, false, false, false))
                    | 32uy -> return Some (ConsoleKeyInfo(' ', ConsoleKey.Spacebar, false, false, false))
                    | 112uy | 80uy -> return Some (ConsoleKeyInfo('p', ConsoleKey.P, false, false, false))
                    | 13uy -> return Some (ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false))
                    | 119uy | 87uy -> return Some (ConsoleKeyInfo('w', ConsoleKey.UpArrow, false, false, false))
                    | 115uy | 83uy -> return Some (ConsoleKeyInfo('s', ConsoleKey.DownArrow, false, false, false))
                    | 97uy | 65uy -> return Some (ConsoleKeyInfo('a', ConsoleKey.LeftArrow, false, false, false))
                    | 100uy | 68uy -> return Some (ConsoleKeyInfo('d', ConsoleKey.RightArrow, false, false, false))
                    | _ -> return None
                with _ ->
                    return None
        }

    // flechas para moverse, enter para elegir en el menu principal
    let procesarTeclaMenu key state =
        let opciones = [| "Nueva Partida"; "Continuar"; "Salir" |]
        match key with
        | ConsoleKey.UpArrow ->
            { state with MenuSelection = max 0 (state.MenuSelection - 1) }
        | ConsoleKey.DownArrow ->
            { state with MenuSelection = min (opciones.Length - 1) (state.MenuSelection + 1) }
        | ConsoleKey.Enter ->
            match state.MenuSelection with
            | 0 ->
                { estadoInicial with
                    ProgramState = Running
                    GamePhase = Playing
                    AlienX = Console.BufferWidth / 2
                    AlienY = Console.BufferHeight / 2
                    EnemigoX = Console.BufferWidth - 2 }
            | 1 ->
                match cargarPartida () with
                | Some loaded ->
                    { loaded with
                        ProgramState = Running
                        GamePhase = Playing }
                | None -> state
            | 2 -> { state with ProgramState = Terminated }
            | _ -> state
        | _ -> state

    // lo que pasa cuando apretas una tecla mientras juegas
    // p para pausa, espacio para disparar, flechas para mover al alien
    let procesarTeclaJuego key state =
        match key with
        | ConsoleKey.P ->
            { state with GamePhase = Paused; PauseSelection = 0 }
        | ConsoleKey.Spacebar ->
            match state.AlienState with
            | Alive ->
                let nuevoMisil = { X = state.AlienX + 2; Y = state.AlienY }
                { state with Misiles = nuevoMisil :: state.Misiles }
            | Hit -> state
        | ConsoleKey.UpArrow ->
            { state with AlienY = max 0 (state.AlienY - 1) }
        | ConsoleKey.DownArrow ->
            { state with AlienY = min (Console.BufferHeight - 1) (state.AlienY + 1) }
        | ConsoleKey.LeftArrow ->
            { state with AlienX = max 0 (state.AlienX - 1) }
        | ConsoleKey.RightArrow ->
            { state with AlienX = min (Console.BufferWidth - 2) (state.AlienX + 1) }
        | _ -> state

    // opciones de la pantalla de pausa
    let procesarTeclaPausa key state =
        let opciones = [| "Continue"; "Save Game"; "Exit" |]
        match key with
        | ConsoleKey.P ->
            { state with GamePhase = Playing }
        | ConsoleKey.UpArrow ->
            { state with PauseSelection = max 0 (state.PauseSelection - 1) }
        | ConsoleKey.DownArrow ->
            { state with PauseSelection = min (opciones.Length - 1) (state.PauseSelection + 1) }
        | ConsoleKey.Enter ->
            match state.PauseSelection with
            | 0 -> { state with GamePhase = Playing }
            | 1 ->
                guardarPartida state |> ignore
                state
            | 2 ->
                { estadoInicial with
                    ProgramState = Running
                    GamePhase = Menu }
            | _ -> state
        | _ -> state

    // opciones de game over y victoria
    let procesarTeclaGameOver key state =
        let opciones = [| "Nueva Partida"; "Menu" |]
        match key with
        | ConsoleKey.UpArrow ->
            { state with GameOverSelection = max 0 (state.GameOverSelection - 1) }
        | ConsoleKey.DownArrow ->
            { state with GameOverSelection = min (opciones.Length - 1) (state.GameOverSelection + 1) }
        | ConsoleKey.Enter ->
            match state.GameOverSelection with
            | 0 ->
                { estadoInicial with
                    ProgramState = Running
                    GamePhase = Playing
                    AlienX = Console.BufferWidth / 2
                    AlienY = Console.BufferHeight / 2
                    EnemigoX = Console.BufferWidth - 2 }
            | 1 ->
                { estadoInicial with
                    ProgramState = Running
                    GamePhase = Menu }
            | _ -> state
        | _ -> state

    // elige que funcion de teclas usar segun la pantalla actual
    let procesarTecla key state =
        match state.GamePhase with
        | Menu -> state |> procesarTeclaMenu key
        | Playing -> state |> procesarTeclaJuego key
        | Paused -> state |> procesarTeclaPausa key
        | GameOver -> state |> procesarTeclaGameOver key
        | Victory -> state |> procesarTeclaGameOver key

    // segun el mensaje que llega, hace una cosa u otra
    let updateState state msg =
        match msg with
        | Tick ->
            match state.GamePhase with
            | Playing -> state |> procesarJuego
            | _ -> state
        | TeclaPresionada key ->
            state |> procesarTecla key
        | RefreshScreen ->
            state |> refreshScreen
        | Salir ->
            cts.Cancel()
            { state with ProgramState = Terminated }

    // el buzon de mensajes, procesa uno por uno en orden
    let buzon =
        MailboxProcessor.Start(fun bandeja ->
            let rec loop state =
                async {
                    let! msg = bandeja.Receive()
                    let newState = updateState state msg
                    match newState.ProgramState with
                    | Running -> return! loop newState
                    | Terminated -> return ()
                }
            estadoInicial |> loop
        )

    // manda un mensaje al buzon si el juego sigue andando
    let tryPost msg =
        if not cts.IsCancellationRequested then
            try buzon.Post msg
            with _ -> ()

    // cada 25ms manda un tick para avanzar el juego
    let rec tempoJuego () =
        async {
            do! Async.Sleep 25
            if cts.IsCancellationRequested then return ()
            tryPost Tick
            return! tempoJuego ()
        }

    // espera a que el usuario toque una tecla y la manda al buzon
    let rec leerTeclado () =
        async {
            if cts.IsCancellationRequested then return ()
            let! tecla = leerTecla ()
            if cts.IsCancellationRequested then return ()
            match tecla with
            | Some k ->
                match k.Key with
                | ConsoleKey.Escape ->
                    tryPost Salir
                    cts.Cancel()
                | key ->
                    tryPost (TeclaPresionada key)
            | None -> ()
            return! leerTeclado ()
        }

    // cada 66ms manda un mensaje para volver a dibujar la pantalla
    let rec redibujar () =
        async {
            if cts.IsCancellationRequested then return ()
            tryPost RefreshScreen
            do! Async.Sleep 66
            return! redibujar ()
        }

namespace SpaceX

open System
open System.IO
open System.Threading
open System.Threading.Tasks

[<AutoOpen>]
module Router =

    // esto se activa cuando el juego tiene que cerrarse
    let cts = new CancellationTokenSource()

    // cola thread-safe de teclas recibidas
    let keyQueue = System.Collections.Concurrent.ConcurrentQueue<ConsoleKeyInfo>()
    let keyEvent = new AutoResetEvent(false)

    // hilo dedicado que lee teclas con ReadKey (cmd) o stdin (vs code)
    let keyReaderThread =
        let rec byteAKey (stdin: System.IO.Stream) b =
            match b with
            | 27uy ->
                let nextBuf = Array.zeroCreate<byte> 2
                try
                    let count = stdin.Read(nextBuf, 0, 2)
                    if count >= 2 && nextBuf[0] = 91uy then
                        match nextBuf[1] with
                        | 65uy -> ConsoleKeyInfo('\u001b', ConsoleKey.UpArrow, false, false, false)
                        | 66uy -> ConsoleKeyInfo('\u001b', ConsoleKey.DownArrow, false, false, false)
                        | 67uy -> ConsoleKeyInfo('\u001b', ConsoleKey.RightArrow, false, false, false)
                        | 68uy -> ConsoleKeyInfo('\u001b', ConsoleKey.LeftArrow, false, false, false)
                        | _ -> ConsoleKeyInfo('\u001b', ConsoleKey.Escape, false, false, false)
                    else
                        ConsoleKeyInfo('\u001b', ConsoleKey.Escape, false, false, false)
                with _ ->
                    ConsoleKeyInfo('\u001b', ConsoleKey.Escape, false, false, false)
            | 32uy -> ConsoleKeyInfo(' ', ConsoleKey.Spacebar, false, false, false)
            | 112uy | 80uy -> ConsoleKeyInfo('p', ConsoleKey.P, false, false, false)
            | 13uy -> ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false)
            | 119uy | 87uy -> ConsoleKeyInfo('w', ConsoleKey.UpArrow, false, false, false)
            | 115uy | 83uy -> ConsoleKeyInfo('s', ConsoleKey.DownArrow, false, false, false)
            | 97uy | 65uy -> ConsoleKeyInfo('a', ConsoleKey.LeftArrow, false, false, false)
            | 100uy | 68uy -> ConsoleKeyInfo('d', ConsoleKey.RightArrow, false, false, false)
            | _ -> ConsoleKeyInfo(char b, ConsoleKey.Escape, false, false, false)

        let cuerpo () =
            try
                while not cts.IsCancellationRequested do
                    let k = Console.ReadKey true
                    if not cts.IsCancellationRequested then
                        keyQueue.Enqueue(k)
                        keyEvent.Set() |> ignore
            with _ ->
                // si ReadKey falla (vs code), usamos stdin directo
                try
                    let stdin = Console.OpenStandardInput()
                    let buffer = Array.zeroCreate<byte> 1
                    while not cts.IsCancellationRequested do
                        let count = stdin.Read(buffer, 0, 1)
                        if count > 0 && not cts.IsCancellationRequested then
                            let k = byteAKey stdin buffer[0]
                            keyQueue.Enqueue(k)
                            keyEvent.Set() |> ignore
                with _ ->
                    ()

        Thread(cuerpo, IsBackground = true)

    // arranca el hilo lector
    do keyReaderThread.Start()

    // lee una tecla de la cola (no bloquea el hilo de async)
    let rec leerTecla () : Async<ConsoleKeyInfo option> =
        async {
            if cts.IsCancellationRequested then
                return None
            else
                let mutable k = Unchecked.defaultof<ConsoleKeyInfo>
                if keyQueue.TryDequeue(&k) then
                    return Some k
                else
                    do! Async.Sleep 15
                    return! leerTecla ()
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


namespace SpaceX

open System

[<AutoOpen>]
module Game =

    // valores con los que arranca el juego
    let estadoInicial = {
        ProgramState = Running
        GamePhase = Menu
        MenuSelection = 0
        PauseSelection = 0
        GameOverSelection = 0
        Score = 0
        Lives = 3
        AlienX = Console.BufferWidth / 2
        AlienY = Console.BufferHeight / 2
        AlienState = Alive
        Tick = -1
        Misiles = []
        EnemigoX = Console.BufferWidth - 2
        EnemigoY = 0
        EnemigoDir = 1
        EnemigoEstado = Alive
        MisilesEnemigos = []
        ColisionAlien = 0
        ColisionEnemigo = 0
    }

    // suma uno al tick (cada tick son 25ms)
    let actualizarTick state =
        { state with Tick = state.Tick + 1 }

    // mueve los misiles del alien una columna a la derecha
    let actualizarMisiles state =
        match state.Misiles with
        | [] -> state
        | _ ->
            state.Misiles
            |> Seq.map (fun misil -> { misil with X = misil.X + 1 })
            |> Seq.filter (fun misil -> misil.X < Console.BufferWidth - 2)
            |> Seq.toList
            |> fun nuevos -> { state with Misiles = nuevos }

    // mueve los misiles del enemigo una columna a la izquierda
    let actualizarMisilesEnemigos state =
        match state.MisilesEnemigos with
        | [] -> state
        | _ ->
            state.MisilesEnemigos
            |> Seq.map (fun misil -> { misil with X = misil.X - 1 })
            |> Seq.filter (fun misil -> misil.X >= 0)
            |> Seq.toList
            |> fun nuevos -> { state with MisilesEnemigos = nuevos }

    // mueve al enemigo arriba y abajo, rebota en los bordes
    let actualizarEnemigo state =
        match state.EnemigoEstado with
        | Hit -> state
        | Alive ->
            match state.Tick % 4 with
            | 0 ->
                let nuevaY = state.EnemigoY + state.EnemigoDir
                let y, dir =
                    match nuevaY with
                    | y when y > Console.BufferHeight - 1 -> Console.BufferHeight - 1, -1
                    | y when y < 0 -> 0, 1
                    | y -> y, state.EnemigoDir
                { state with EnemigoY = y; EnemigoDir = dir }
            | _ -> state

    // el enemigo dispara un misil cada 10 ticks
    let actualizarDisparoEnemigo state =
        match state.EnemigoEstado with
        | Hit -> state
        | Alive ->
            match state.Tick % 10 with
            | 0 ->
                let nuevoMisil = { X = state.EnemigoX - 2; Y = state.EnemigoY }
                { state with MisilesEnemigos = nuevoMisil :: state.MisilesEnemigos }
            | _ -> state

    // si un misil enemigo toca al alien, pierde una vida
    let detectarColisionConAlien state =
        let nuevosMisiles =
            state.MisilesEnemigos
            |> List.filter (fun misil ->
                not (misil.X = state.AlienX + 1 && misil.Y = state.AlienY))
        match nuevosMisiles.Length <> state.MisilesEnemigos.Length with
        | false -> state
        | true ->
            let nuevasVidas = state.Lives - 1
            match nuevasVidas > 0 with
            | true ->
                { state with
                    AlienState = Hit
                    Lives = nuevasVidas
                    MisilesEnemigos = nuevosMisiles
                    ColisionAlien = state.Tick }
            | false ->
                { state with
                    AlienState = Hit
                    Lives = 0
                    MisilesEnemigos = nuevosMisiles
                    ColisionAlien = state.Tick }

    // si un misil del alien toca al enemigo, suma 100 puntos
    // solo puede recibir dano si no esta explotando
    let detectarColisionConEnemigo state =
        match state.EnemigoEstado with
        | Hit -> state
        | Alive ->
            let nuevosMisiles =
                state.Misiles
                |> List.filter (fun misil ->
                    not (misil.X = state.EnemigoX - 1 && misil.Y = state.EnemigoY))
            match nuevosMisiles.Length <> state.Misiles.Length with
            | false -> state
            | true ->
                { state with
                    EnemigoEstado = Hit
                    Misiles = nuevosMisiles
                    Score = state.Score + 100
                    ColisionEnemigo = state.Tick }

    // el alien vuelve a estar vivo despues de 40 ticks
    let resetAlien state =
        match state.AlienState with
        | Hit when state.Lives = 0 -> state
        | Hit ->
            let tiempo = state.Tick - state.ColisionAlien
            match tiempo >= 40 with
            | true -> { state with AlienState = Alive }
            | false -> state
        | Alive -> state

    // el enemigo vuelve a estar vivo despues de 60 ticks
    let resetEnemigo state =
        match state.EnemigoEstado with
        | Hit ->
            let tiempo = state.Tick - state.ColisionEnemigo
            match tiempo >= 60 with
            | true -> { state with EnemigoEstado = Alive }
            | false -> state
        | Alive -> state

    // corre todas las actualizaciones en orden y revisa si se gano o perdio
    // victoria = 500 puntos (5 kills de 100 cada una)
    // game over = 0 vidas y termino la animacion de explosion
    let procesarJuego state =
        [ actualizarTick; actualizarMisiles; actualizarMisilesEnemigos; actualizarEnemigo;
          actualizarDisparoEnemigo; detectarColisionConAlien; detectarColisionConEnemigo;
          resetAlien; resetEnemigo ]
        |> List.fold (fun st f -> f st) state
        |> fun s ->
            if s.Score >= 500 then { s with GamePhase = Victory }
            else if s.Lives = 0 && s.AlienState = Hit && s.Tick - s.ColisionAlien >= 60 then
                { s with GamePhase = GameOver; GameOverSelection = 0 }
            else s

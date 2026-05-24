namespace SpaceX

open System
open System.IO

[<AutoOpen>]
module Menu =

    // dibuja al alien en su posicion, vivo o explotando
    let dibujarAlien state =
        let sprite =
            match state.AlienState with
            | Alive -> "👽"
            | Hit -> if state.Lives = 0 then "⚰️" else "💥"
        displayAnsi state.AlienX state.AlienY Ansi.amarillo sprite

    // dibuja al enemigo en su posicion, vivo o explotando
    let dibujarEnemigo state =
        let sprite =
            match state.EnemigoEstado with
            | Alive -> "👾"
            | Hit -> "💥"
        displayAnsi state.EnemigoX state.EnemigoY Ansi.amarillo sprite

    // dibuja todos los misiles que disparo el alien
    let dibujarMisiles state =
        state.Misiles
        |> List.iter (fun misil ->
            displayAnsi misil.X misil.Y Ansi.amarillo "=>")

    // dibuja todos los misiles que disparo el enemigo
    let dibujarMisilesEnemigos state =
        state.MisilesEnemigos
        |> List.iter (fun misil ->
            displayAnsi misil.X misil.Y Ansi.rojo "<=")

    // dibuja la barra de info arriba con puntaje, vidas y cronometro
    let dibujarHUD state =
        let vidas =
            [1..state.Lives]
            |> List.map (fun _ -> "❤️")
            |> String.concat " "
        let texto = $"Score: {state.Score}  Vidas: {vidas}"
        displayAnsi 0 0 Ansi.blanco texto
        let segundos = max 0 ((state.Tick + 1) / 40)
        let timerText = $"⏱ {segundos}s"
        let timerX = Console.BufferWidth - timerText.Length
        displayAnsi timerX 0 Ansi.azulClaro timerText

    // pantalla del menu principal con el titulo spacex y las opciones
    let dibujarMenu state =
        let opciones = [| "Nueva Partida"; "Continuar"; "Salir" |]
        let haySave = File.Exists(rutaGuardado)

        Console.Clear()
        Console.Write(Ansi.fondo)
        displayArtCentered menuArt 2 Ansi.azulClaro

        displayCenteredAnsi 9 Ansi.gris "========================================"

        opciones
        |> Array.iteri (fun i opcion ->
            let y = 12 + i * 2
            let color =
                match i with
                | 1 when not haySave -> Ansi.gris
                | _ -> Ansi.azulClaro
            let cursor =
                match i = state.MenuSelection with
                | true -> "► "
                | false -> "  "
            displayCenteredAnsi y color $"{cursor}{opcion}"
        )

    // pantalla de pausa con el titulo paused y las opciones
    let dibujarPausa state =
        let opciones = [| "Continue"; "Save Game"; "Exit" |]

        Console.Clear()
        Console.Write(Ansi.fondo)
        displayArtCentered pauseArt 2 Ansi.amarilloOro

        displayCenteredAnsi 9 Ansi.gris "========================================"

        opciones
        |> Array.iteri (fun i opcion ->
            let y = 12 + i * 2
            let color =
                match i = state.PauseSelection with
                | true -> Ansi.amarilloOro
                | false -> Ansi.amarillo
            let cursor =
                match i = state.PauseSelection with
                | true -> "► "
                | false -> "  "
            displayCenteredAnsi y color $"{cursor}{opcion}"
        )

    // pantalla de game over con puntaje final
    let dibujarGameOver state =
        let opciones = [| "Nueva Partida"; "Menu" |]

        Console.Clear()
        Console.Write(Ansi.fondo)
        displayArtCentered gameOverArt 2 Ansi.rojoIntenso

        displayCenteredAnsi 9 Ansi.gris "========================================"

        displayCenteredAnsi 12 Ansi.rojoIntenso $"Puntaje final: {state.Score}"

        displayArtCentered coffinArt 14 Ansi.gris

        opciones
        |> Array.iteri (fun i opcion ->
            let y = 20 + i * 2
            let color =
                match i = state.GameOverSelection with
                | true -> Ansi.rojoIntenso
                | false -> Ansi.gris
            let cursor =
                match i = state.GameOverSelection with
                | true -> "► "
                | false -> "  "
            displayCenteredAnsi y color $"{cursor}{opcion}"
        )

    // pantalla de victoria con puntaje final
    let dibujarVictoria state =
        let opciones = [| "Nueva Partida"; "Menu" |]

        Console.Clear()
        Console.Write(Ansi.fondo)
        displayArtCentered victoryArt 2 Ansi.verdeVictoria

        displayCenteredAnsi 9 Ansi.gris "========================================"

        displayCenteredAnsi 12 Ansi.verdeVictoria $"Puntaje final: {state.Score}"

        opciones
        |> Array.iteri (fun i opcion ->
            let y = 15 + i * 2
            let color =
                match i = state.GameOverSelection with
                | true -> Ansi.verdeVictoria
                | false -> Ansi.gris
            let cursor =
                match i = state.GameOverSelection with
                | true -> "► "
                | false -> "  "
            displayCenteredAnsi y color $"{cursor}{opcion}"
        )

    // elige que pantalla dibujar segun la fase del juego
    let refreshScreen state =
        match state.GamePhase with
        | Menu ->
            state |> dibujarMenu
        | Playing ->
            Console.Clear()
            Console.Write(Ansi.fondo)
            state |> dibujarHUD
            [| dibujarAlien; dibujarMisiles; dibujarEnemigo; dibujarMisilesEnemigos |]
            |> Array.iter (fun f -> f state)
        | Paused ->
            state |> dibujarPausa
        | GameOver ->
            state |> dibujarGameOver
        | Victory ->
            state |> dibujarVictoria
        state

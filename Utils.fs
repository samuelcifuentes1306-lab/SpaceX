namespace SpaceX

open System

// colores para pintar en la terminal
module Ansi =
    let reset = "\u001b[0m"
    let magenta = "\u001b[35m"
    let magentaBrillante = "\u001b[95m"
    let gris = "\u001b[90m"
    let cyan = "\u001b[36m"
    let rojo = "\u001b[31m"
    let amarillo = "\u001b[33m"
    let blanco = "\u001b[97m"
    let azulClaro = "\u001b[38;2;168;216;240m"
    let azulOscuro = "\u001b[48;2;54;90;108m"
    let amarilloOro = "\u001b[38;2;240;224;96m"
    let amarilloOscuro = "\u001b[48;2;144;136;48m"
    let rojoIntenso = "\u001b[38;2;240;64;64m"
    let rojoOscuro = "\u001b[48;2;130;28;28m"
    let verdeVictoria = "\u001b[38;2;64;240;128m"
    let verdeOscuro = "\u001b[48;2;28;130;56m"
    let fondo = "\u001b[48;2;10;10;15m"

[<AutoOpen>]
module Utils =

    // mueve el cursor a (x, y) y escribe texto con color
    let displayAnsi x y color msg =
        Console.SetCursorPosition(x, y)
        Console.Write($"{color}{msg}{Ansi.reset}")

    // centra el texto horizontalmente y lo dibuja
    let displayCenteredAnsi y color (msg: string) =
        let x = (Console.BufferWidth - msg.Length) / 2
        displayAnsi x y color msg

    // letras viejas para armar palabras con pixeles (ya no se usa)
    let pixelLetras =
        Map.ofList [
            'A', [| "    ██    "; "  ██████  "; "██████████"; "██    ████"; "██    ████"; "██    ████" |]
            'C', [| "  ████████"; "██        "; "██        "; "██        "; "██        "; "  ████████" |]
            'D', [| "████████  "; "██    ████"; "██    ████"; "██    ████"; "██    ████"; "████████  " |]
            'E', [| "██████████"; "██        "; "████████  "; "██        "; "██        "; "██████████" |]
            'G', [| "  ████████"; "██        "; "██    ████"; "██      ██"; "██      ██"; "  ████████" |]
            'I', [| "██████████"; "    ██    "; "    ██    "; "    ██    "; "    ██    "; "██████████" |]
            'M', [| "██      ██"; "████  ████"; "██  ██  ██"; "██      ██"; "██      ██"; "██      ██" |]
            'N', [| "██      ██"; "████    ██"; "██  ██  ██"; "██    ████"; "██      ██"; "██      ██" |]
            'O', [| "  ██████  "; "██      ██"; "██      ██"; "██      ██"; "██      ██"; "  ██████  " |]
            'P', [| "████████  "; "██      ██"; "██      ██"; "████████  "; "██        "; "██        " |]
            'R', [| "████████  "; "██      ██"; "██      ██"; "████████  "; "██    ██  "; "██      ██" |]
            'S', [| "██████████"; "██        "; "██████████"; "        ██"; "██████████"; "        ██" |]
            'T', [| "██████████"; "    ██    "; "    ██    "; "    ██    "; "    ██    "; "    ██    " |]
            'U', [| "██      ██"; "██      ██"; "██      ██"; "██      ██"; "██      ██"; "  ██████  " |]
            'V', [| "██      ██"; "██      ██"; "██      ██"; "  ██  ██  "; "  ██  ██  "; "    ██    " |]
        ]

    // funcion vieja para armar arte con pixelLetras (ya no se usa)
    let composeArt (texto: string) =
        let partes = texto.Split(' ')
        let palabras =
            partes |> Array.map (fun palabra ->
                [| for r in 0..5 ->
                    palabra.ToCharArray()
                    |> Array.map (fun c ->
                        match pixelLetras.TryFind c with
                        | Some a -> a[r]
                        | None -> "          ")
                    |> String.concat "  "
                |]
            )
        [| for r in 0..5 ->
            palabras |> Array.map (fun p -> p[r]) |> String.concat "    "
        |]

    // el titulo spacex en arte ascii (letras s p a c e x)
    let menuArt = [|
        "███████╗██████╗  █████╗  █████╗ ███████╗██╗  ██╗"
        "██╔════╝██╔══██╗██╔══██╗██╔═══╝ ██╔════╝╚██╗██╔╝"
        "███████╗██████╔╝███████║██║     ███████║ ╚███╔╝ "
        "╚════██║██╔═══╝ ██╔══██║██║     ██╔════╝ ██╔██╗ "
        "███████║██║     ██║  ██║╚██████╗███████║██╔╝╚██╗"
        "╚══════╝╚═╝     ╚═╝  ╚═╝ ╚═════╝╚══════╝╚═╝  ╚═╝"
    |]

    // el titulo paused en arte ascii
    let pauseArt = [|
        "██████╗  █████╗ ██╗  ██╗███████╗███████╗██████╗ "
        "██╔══██╗██╔══██╗██║  ██║██╔════╝██╔════╝██╔══██╗"
        "██████╔╝███████║██║  ██║███████╗█████╗  ██║  ██║"
        "██╔═══╝ ██╔══██║██║  ██║╚════██║██╔══╝  ██║  ██║"
        "██║     ██║  ██║███████║███████║███████╗██████╔╝"
        "╚═╝     ╚═╝  ╚═╝ ╚═════╝╚══════╝╚══════╝╚═════╝ "
    |]

    // el titulo game over en arte ascii
    let gameOverArt = [|
        "██████╗  █████╗ ███╗   ███╗███████╗     ██████╗ ██╗   ██╗███████╗██████╗ "
        "██╔════╝ ██╔══██╗████╗ ████║██╔════╝    ██╔═══██╗██║   ██║██╔════╝██╔══██╗"
        "██║  ███╗███████║██╔████╔██║█████╗      ██║   ██║██║   ██║█████╗  ██████╔╝"
        "██║   ██║██╔══██║██║╚██╔╝██║██╔══╝      ██║   ██║╚██╗ ██╔╝██╔══╝  ██╔══██╗"
        "╚██████╔╝██║  ██║██║ ╚═╝ ██║███████╗    ╚██████╔╝ ╚████╔╝ ███████╗██║  ██║"
        " ╚═════╝ ╚═╝  ╚═╝╚═╝     ╚═╝╚══════╝     ╚═════╝   ╚═══╝  ╚══════╝╚═╝  ╚═╝"
    |]

    // el titulo victoria en arte ascii
    let victoryArt = [|
        "██╗   ██╗██╗ ██████╗████████╗ ██████╗ ██████╗ ██╗ █████╗ "
        "██║   ██║██║██╔════╝╚══██╔══╝██╔═══██╗██╔══██╗██║██╔══██╗"
        "██║   ██║██║██║        ██║   ██║   ██║██████╔╝██║███████║"
        "╚██╗ ██╔╝██║██║        ██║   ██║   ██║██╔══██╗██║██╔══██║"
        " ╚████╔╝ ██║╚██████╗   ██║   ╚██████╔╝██║  ██║██║██║  ██║"
        "  ╚═══╝  ╚═╝ ╚═════╝   ╚═╝    ╚═════╝ ╚═╝  ╚═╝╚═╝╚═╝  ╚═╝"
    |]

    // dibuja un arte centrado, primero una sombra y luego el color encima
    let displayArtCentered (art: string array) y color =
        let ancho = art[0].Length
        let x = (Console.BufferWidth - ancho) / 2
        art |> Array.iteri (fun i linea ->
            displayAnsi (x + 1) (y + i + 1) "\u001b[38;2;5;5;10m" linea
        )
        art |> Array.iteri (fun i linea ->
            displayAnsi x (y + i) color linea
        )

    // el dibujito del ataud que aparece en game over
    let coffinArt = [| "⚰️" |]

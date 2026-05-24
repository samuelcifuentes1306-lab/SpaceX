module SpaceX.Program

open System

// el juego arranca aca
[<EntryPoint>]
let main _ =
    Console.OutputEncoding <- System.Text.Encoding.UTF8
    Console.Clear()
    Console.Write(Ansi.fondo)
    Console.Clear()
    Console.CursorVisible <- false

    // arrancan los tres loops: reloj, redibujador y lector de teclado
    tempoJuego () |> Async.Start
    redibujar () |> Async.Start

    leerTeclado () |> Async.RunSynchronously

    Console.CursorVisible <- true
    Console.Clear()
    0

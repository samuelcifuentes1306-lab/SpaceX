namespace SpaceX

open System
open System.IO
open System.Text.Json
open System.Text.Json.Serialization

[<AutoOpen>]
module Save =

    let rutaGuardado = "save.json"

    let jsonOptions =
        JsonFSharpOptions.Default().ToJsonSerializerOptions()

    // guarda el estado del juego en un archivo json
    let guardarPartida (state: GameState) =
        try
            let json = JsonSerializer.Serialize(state, jsonOptions)
            File.WriteAllText(rutaGuardado, json)
            true
        with _ -> false

    // carga el estado del juego desde el archivo json
    let cargarPartida () =
        try
            let json = File.ReadAllText(rutaGuardado)
            Some (JsonSerializer.Deserialize<GameState>(json, jsonOptions))
        with _ -> None

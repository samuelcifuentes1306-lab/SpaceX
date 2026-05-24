namespace SpaceX

open System

// como esta el programa: andando o terminado
type ProgramState =
    | Running
    | Terminated

// en que pantalla estamos
type GamePhase =
    | Menu
    | Playing
    | Paused
    | GameOver
    | Victory

// el personaje esta vivo o explotando
type SpriteState =
    | Alive
    | Hit

// un misil tiene una posicion en la consola
type Misil = {
    X: int
    Y: int
}

// todo lo que pasa en el juego en un momento dado
type GameState = {
    ProgramState: ProgramState
    GamePhase: GamePhase
    MenuSelection: int
    PauseSelection: int
    GameOverSelection: int
    Score: int
    Lives: int
    AlienX: int
    AlienY: int
    AlienState: SpriteState
    Tick: int
    Misiles: Misil list
    EnemigoX: int
    EnemigoY: int
    EnemigoDir: int
    EnemigoEstado: SpriteState
    MisilesEnemigos: Misil list
    ColisionAlien: int
    ColisionEnemigo: int
}

// mensajes que se mandan entre las partes del juego
type Mensaje =
    | Tick
    | TeclaPresionada of ConsoleKey
    | RefreshScreen
    | Salir


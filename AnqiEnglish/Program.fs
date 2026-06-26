module AnqiEnglish.Program

open System

[<STAThread>]
[<EntryPoint>]
let main _ =
    let app = App.app

    //英语打字
    let w = EssayWindow.createWindow()

    app.Run(w)

module Vocabulary.Program

open System

[<STAThread>]
[<EntryPoint>]
let main _ =
    let app = App.app

    //背单词
    let w = VocabularyWindow.createWindow ()

    app.Run(w)

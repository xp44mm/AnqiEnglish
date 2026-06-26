module ChineseWords.Program

open System
open System.Windows.Threading
open System.Threading

open Stroke.Scaffold

SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext())

let app = App.app

[<STAThread>]
[<EntryPoint>]
let main _ = 
    use db = new StrokeDbContext(App.connectionString)
        //汉语词典
    let w = 
        ChineseWordsWindow.createWindow ()

    app.Run(w)

module Articles.Program

open System
open System.Windows
open System.Reflection
open FSharp.ReactiveWpf
open System.Threading
open System.Windows.Threading

[<STAThread>]
[<EntryPoint>]
let main _ =
    SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext())
    let app = App.app
    let window = ChineseTypingWindow.create()
    app.Run(window)

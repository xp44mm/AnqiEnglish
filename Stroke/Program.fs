module Stroke.Program

open System
open System.Configuration
open System.Data
open System.Windows
open System.Windows.Threading
open System.Reactive.Linq
open System.Reactive.Concurrency
open System.Reactive.Disposables
open System.Reactive.Subjects
open System.Threading

open Stroke.Scaffold
open FSharp.ReactiveWpf
open System.Reflection

SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext())

let app = App.app

[<STAThread>]
[<EntryPoint>]
let main _ = 
    use db = new StrokeDbContext(App.connectionString)
    let w = 
        //同音字
        HomophonicCharactersWindow.createWindow(db)


    app.Run(w)

module Articles.App

open System
open System.Windows
open System.Reflection

open FSharp.ReactiveWpf

let assy = Assembly.GetExecutingAssembly()

let loadXaml filename = "Articles." + filename |> XamlLoader.loadXaml assy

let app = loadXaml "App.xaml" :?> Application

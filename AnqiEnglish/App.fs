module AnqiEnglish.App

open System
open System.Windows
open System.Reflection

open FSharp.ReactiveWpf

let assy = Assembly.GetExecutingAssembly()

let loadXaml filename =
    "AnqiEnglish." + filename
    |> XamlLoader.loadXaml assy

let app = loadXaml "App.xaml" :?> Application

let VoicePath = "D:\\Program Files\\Lingoes\\voice"

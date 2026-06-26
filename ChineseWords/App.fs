module ChineseWords.App

open System
open System.Windows
open System.Reflection

open FSharp.ReactiveWpf

let assy = Assembly.GetExecutingAssembly()

let loadXaml filename =
    "ChineseWords." + filename
    |> XamlLoader.loadXaml assy

let app = loadXaml "App.xaml" :?> Application

let audioBasePath = @"D:\Application Data\崔安琪\中文词典\pinyin tone voices"
let connectionString = @"Data Source=D:\Application Data\stroke.db"

module Vocabulary.TranslationService

open System
open System.IO
open System.Text

///// 从文件加载翻译数据
//let loadTranslations (dictName: string) =
//    let filePath =
//        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, dictName)
//    if not(File.Exists(filePath)) then
//        failwith "config.json配置的单词文件不存在"

//    File.ReadAllLines(filePath, Encoding.UTF8)
//    |> Array.map(fun line ->
//        match line.Split [| '\t' |] with
//        | [| w; t |] -> w, t.Replace("<br>", "\n")
//        | arr -> failwithf "Invalid line format: %A" arr
//    )
//    |> Array.sortBy(fun (w, _) -> w.ToLowerInvariant())

/// 从文件加载翻译数据
let loadFile (filePath: string) =
    File.ReadAllLines(filePath, Encoding.UTF8)
    |> Array.map(fun line ->
        match line.Split [| '\t' |] with
        | [| w; t |] -> w, t.Replace("<br>", "\n")
        | arr -> failwithf "Invalid line format: %A" arr
    )
    |> Array.sortBy(fun (w, _) -> w.ToLowerInvariant())

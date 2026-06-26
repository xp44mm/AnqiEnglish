module ChineseWords.ChineseWordsWindow

open System

open System.IO
open System.Linq
open System.Windows.Input
open System.Windows.Controls

open System.Reactive.Disposables
open System.Reactive.Linq
open System.Reactive.Subjects

open MahApps.Metro.Controls
open System.Text
open FSharp.ReactiveWpf

open System.Windows.Media
open Microsoft.Win32
open PinyinParser

/// 初始化主窗口并绑定事件
let createWindow () =
    let window = App.loadXaml "ChineseWordsWindow.xaml" :?> MetroWindow

    let openFileButton = window.FindName("openFileButton") :?> Button

    let indexDisplay = window.FindName("indexDisplay") :?> TextBlock
    let setIndex = window.FindName("setIndex") :?> Button

    let word = window.FindName("word") :?> TextBox
    let input = window.FindName("input") :?> TextBox
    let pinyin = window.FindName("pinyin") :?> TextBox

    let disposable = new CompositeDisposable()

    //打开文件对话框
    let openFileDialog =
        let dialog = new OpenFileDialog()
        dialog.Filter <- "制表符分隔值文件|*.tsv|所有文件|*.*"
        dialog

    let index = new BehaviorSubject<int> -1

    let mutable rows: (string * string)[] = [||]

    // 打开词典
    (openFileButton.Click :?> IObservable<_>)
        .Subscribe(fun _ ->
            if openFileDialog.ShowDialog() = Nullable true then
                let fileName = openFileDialog.FileName
                window.Title <- $"词语 - {Path.GetFileName(fileName)}"

                rows <-
                    File.ReadAllLines(fileName, Encoding.UTF8).[1..]
                    |> Array.map(fun line ->
                        match line.Split '\t' with
                        | [| word; pinyin |] -> word, pinyin
                        | arr -> failwithf "Invalid line format: %A" arr
                    )
                    |> Array.filter(fun (word, _) -> word.Length > 1)

                index.OnNext 0
        )
    |> disposable.Add

    (window.PreviewKeyDown :?> IObservable<_>)
        .Where(fun (e: KeyEventArgs) -> e.Key = Key.Up)
        .Do(fun e -> e.Handled <- true)
        .WithLatestFrom(index)
        .Subscribe(fun struct (e, i) ->
            if i > 0 then
                input.Clear()
                index.OnNext(i - 1)

        )
    |> disposable.Add

    (window.PreviewKeyDown :?> IObservable<_>)
        .Where(fun (e: KeyEventArgs) -> e.Key = Key.Down)
        .Do(fun e -> e.Handled <- true)
        .WithLatestFrom(index)
        .Subscribe(fun struct (e, i) ->
            if i < rows.Length - 1 then
                input.Clear()
                index.OnNext(i + 1)
        )
    |> disposable.Add

    index.Subscribe(fun i ->
        let count = rows.Count()
        if i >= 0 && i < count then
            indexDisplay.Text <- sprintf "%d/%d" i count
    )
    |> disposable.Add

    // 设置索引
    (setIndex.Click :?> IObservable<_>)
        .WithLatestFrom(index)
        .Subscribe(fun struct (_, i) ->
            let dialog, getValue = TextBoxWindow.getInt(i)
            dialog.Owner <- window
            if dialog.ShowDialog() = Nullable true then
                let v = getValue()
                if i <> v then index.OnNext v
        )
    |> disposable.Add

    let currentRow =
        index
            .Select(fun i ->
                if i >= 0 && i < rows.Count() then
                    Some rows.[i]
                else
                    None
            )
            .Where(Option.isSome)
            .Select(Option.get)

    currentRow.Subscribe(fun (w, p) ->
        word.Text <- w
        input.Text <- ""
        pinyin.Text <- p
    )
    |> disposable.Add

    let currentPlayList =
        currentRow.Select(fun (word, pinyin) ->
            pinyin.Split(' ')
            |> Array.map(fun part -> part.Trim())
            |> Array.filter(fun part -> not(String.IsNullOrWhiteSpace(part)))
            |> Array.map(fun nm -> 
                let nm = 
                    match nm with
                    | "r5" | "er5" -> "er2"
                    | "zi5" -> "zi3"
                    | "le5" -> "le1"     // "了"的轻声
                    | "de5" -> "de1"     // "的"的轻声
                    | "ma5" -> "ma1"     // "吗"的轻声
                    | "ne5" -> "ne1"     // "呢"恢复为一声
                    | "ba5" -> "ba1"     // "吧"恢复为一声
                    | "a5" -> "a1"       // "啊"恢复为一声
                    | "yao5" -> "yao4"   // "要"在"不要"中可能读四声
                    | _ -> nm.TrimEnd '5'
                Path.Combine(App.audioBasePath, nm + ".mp3"))
        )

    // 音频播放器
    let mediaPlayer = new MediaPlayer()

    let playlistPlayer =
        MediaPlayer.createPlaylistObservable mediaPlayer currentPlayList

    playlistPlayer.Subscribe() |> disposable.Add

    (input.TextChanged :?> IObservable<_>)
        .WithLatestFrom(index)
        .Subscribe(fun struct (_, i) ->
            let w, py = rows.[i]
            //空格分解，每个分解
            let full =
                py.ToLowerInvariant().Split [| ' ' |]
                |> Array.map Pinyin.trimEndTone

            if
                String.Equals(
                    String.concat "" full,
                    input.Text,
                    StringComparison.OrdinalIgnoreCase
                )
            then
                let j =
                    if i >= rows.Count() - 1 then
                        0
                    else
                        i + 1
                index.OnNext(j)
        )
    |> disposable.Add

    //Observable
    //    .Merge(window.Loaded :?> IObservable<_>, window.Activated :?> IObservable<_>)
    //    .Subscribe(fun _ -> input.Focus() |> ignore)
    //|> disposable.Add

    window.Closing.Add(fun _ ->
        disposable.Dispose()
        index.Dispose()
    )

    window

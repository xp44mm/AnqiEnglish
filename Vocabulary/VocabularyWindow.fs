module Vocabulary.VocabularyWindow

open System
open System.Windows
open System.Windows.Input
open System.Reactive.Subjects
open MahApps.Metro.Controls
open System.Windows.Controls
open System.Windows.Media
open FSharp.ReactiveWpf
open System.Reflection
open System.IO
open Microsoft.Win32
open System.Reactive.Disposables
open System.Reactive.Linq
open System.Windows.Controls.Primitives
open System.Diagnostics

type FileContent = {
    fileName: string
    translations: (string * string)[]

} with

    static member load(fileName: string) = {
        fileName = fileName
        translations = TranslationService.loadFile fileName
    }

let createWindow () =
    let window = App.loadXaml "VocabularyWindow.xaml" :?> MetroWindow
    let openFileButton = window.FindName("openFileButton") :?> Button
    let indexDisplay = window.FindName("indexDisplay") :?> TextBlock
    let setIndex = window.FindName("setIndex") :?> Button
    let hideWordToggleButton =
        window.FindName("hideWordToggleButton") :?> ToggleButton
    let question = window.FindName("question") :?> TextBox
    let answer = window.FindName("answer") :?> TextBox
    let translation = window.FindName("translation") :?> TextBlock

    //音频播放器
    let mediaPlayer = new MediaPlayer()
    let playWord (word: string) =
        let path = Path.Combine(App.VoicePath, $@"{word.[0]}\{word}.wav")
        mediaPlayer.Open(Uri(path, UriKind.RelativeOrAbsolute))
        mediaPlayer.Play()

    //隐藏显示单词提示
    hideWordToggleButton.Click.Add(fun e ->
        match hideWordToggleButton.IsChecked with
        | c when c = Nullable(true) -> question.Foreground <- Brushes.Transparent
        | c when c = Nullable(false) -> question.Foreground <- answer.Foreground
        | _ -> ()
    )

    let disposable = new CompositeDisposable()

    let index = new Subject<int>()

    // 设置索引对话框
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

    (window.PreviewKeyDown :?> IObservable<_>)
        .Where(fun (e: KeyEventArgs) -> e.Key = Key.Up)
        .Do(fun e -> e.Handled <- true)
        .WithLatestFrom(index)
        .Subscribe(fun struct (_, i) ->
            if i > 0 then
                if answer.Text <> "" then answer.Clear()
                index.OnNext(i - 1)
        )
    |> disposable.Add

    //打开文件对话框
    let openFileDialog =
        let dialog = new OpenFileDialog()
        dialog.Filter <- "制表符分隔值文件|*.tsv|所有文件|*.*"
        dialog

    let fileContent =
        (openFileButton.Click :?> IObservable<_>)
            .Select(fun _ ->
                if openFileDialog.ShowDialog() = Nullable true then
                    let fileName = openFileDialog.FileName
                    FileContent.load fileName |> Some
                else
                    None
            )
            .Where(Option.isSome)
            .Select(Option.get)
            .Publish()

    let ifc = Observable.CombineLatest(index, fileContent, fun i fc -> i, fc)

    index
        .WithLatestFrom(fileContent)
        .Select(fun struct (i, fc) -> i, fc)
        .Subscribe(fun (i, fc) ->
            if i >= 0 && i < fc.translations.Length then
                let q, t = fc.translations.[i]
                playWord q
                question.Text <- q
                translation.Text <- t
                indexDisplay.Text <- sprintf "%d/%d" i fc.translations.Length
        )
    |> disposable.Add

    fileContent.Subscribe(fun fc ->
        window.Title <- $"背单词 - {Path.GetFileName(fc.fileName)}"
        if fc.translations.Length > 0 then
            index.OnNext 0
    )
    |> disposable.Add

    (answer.TextChanged :?> IObservable<_>)
        .WithLatestFrom(ifc)
        .Select(fun struct (_, (i, fc)) ->
            if String.Equals(question.Text, answer.Text, StringComparison.OrdinalIgnoreCase) then
                if i >= fc.translations.Length - 1 then
                    0
                else
                    i + 1
                |> Some
            else
                None
        )
        .Where(Option.isSome)
        .Select(Option.get)
        .Subscribe(fun next ->
            if answer.Text <> "" then answer.Clear()
            index.OnNext(next)
        )
    |> disposable.Add

    (window.PreviewKeyDown :?> IObservable<_>)
        .Where(fun (e: KeyEventArgs) -> e.Key = Key.Down)
        .Do(fun e -> e.Handled <- true)
        .WithLatestFrom(ifc)
        .Subscribe(fun struct (_, (i, fc)) ->
            if i < fc.translations.Length - 1 then
                answer.Text <- ""
                index.OnNext(i + 1)
        )
    |> disposable.Add

    //保持热度
    fileContent.Connect() |> disposable.Add

    window.Closing.Add(fun _ ->
        index.Dispose()
        disposable.Dispose()
        mediaPlayer.Close()
    )

    window

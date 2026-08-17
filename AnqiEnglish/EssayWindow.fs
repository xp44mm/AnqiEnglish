module AnqiEnglish.EssayWindow

open System
open System.Diagnostics
open System.IO
open System.Text

open System.Windows
open System.Windows.Input
open System.Windows.Controls
open System.Windows.Documents
open System.Windows.Media

open System.Reactive.Subjects
open System.Reactive.Disposables
open System.Reactive.Linq

open Microsoft.Win32

open MahApps.Metro.Controls
open FSharp.ReactiveWpf.GreenWhite

/// 初始化主窗口并绑定事件
let createWindow () =
    let window = App.loadXaml "EssayWindow.xaml" :?> MetroWindow

    let openFileButton = window.FindName("openFileButton") :?> Button
    let indexDisplay = window.FindName("indexDisplay") :?> TextBlock
    let nextCharDisplay = window.FindName("nextCharDisplay") :?> TextBlock

    let article = window.FindName("article") :?> FlowDocument
    let richTextBox = window.FindName("richTextBox") :?> RichTextBox
    let keyboard = window.FindName("keyboard") :?> TextBox

    let disposable = new CompositeDisposable()

    let openFileDialog =
        let dialog = new OpenFileDialog()
        dialog.Filter <- "文本文件|*.txt|所有文件|*.*"
        dialog

    let fileContent =
        (openFileButton.Click :?> IObservable<_>)
            .Select(fun _ ->
                if openFileDialog.ShowDialog() = Nullable true then
                    let fileName = openFileDialog.FileName
                    let content = fileName |> Essay.readContent
                    Some(fileName, content)
                else
                    None
            )
            .Where(Option.isSome)
            .Select(Option.get)
            .Publish()

    let charIndex = new Subject<int>()

    let content_index =
        Observable.CombineLatest(charIndex, fileContent, fun c (_, txt) -> txt, c)

    content_index
        .Select(fun (content, i) ->
            if i > content.Length - 1 then
                "<结束了>"
            else
                match content.[i] with
                | ' ' -> "<空格>"
                | c -> String [| c |]
        )
        .Subscribe(fun nextChar -> nextCharDisplay.Text <- nextChar)
    |> disposable.Add

    charIndex.Subscribe(fun i -> indexDisplay.Text <- sprintf "第 %d 字" i)
    |> disposable.Add

    // 打开
    fileContent.Subscribe(fun (file, content) ->
        initialArticle article content
        window.Title <- $"英文打字 - {Path.GetFileName(file)}"
        keyboard.Clear()
        charIndex.OnNext 0
    )
    |> disposable.Add

    (article.MouseDown :?> IObservable<_>)
        .Subscribe(fun (e: MouseButtonEventArgs) ->
            keyboard.Clear()

            match e.OriginalSource with
            | :? Run as run ->
                let paragraph = run.Parent :?> Paragraph

                // TextRange
                let textRange =
                    let mousePos = e.GetPosition(richTextBox)
                    let textPointer = richTextBox.GetPositionFromPoint(mousePos, true)
                    TextRange(run.ContentStart, textPointer)

                // 计算字符索引
                let chrIdx =
                    getRunOffsetInParagraph paragraph run
                    + textRange.Text.Length

                charIndex.OnNext chrIdx

            | _ -> ()
        )
    |> disposable.Add

    //根据位置渲染绿白文字
    charIndex
        .WithLatestFrom(fileContent)
        .Subscribe(fun struct (chrIdx1, (file, content)) ->
            let paragraph = article.Blocks |> Seq.head :?> Paragraph
            updateParagraph paragraph content chrIdx1
        )
    |> disposable.Add

    (keyboard.TextChanged :?> IObservable<_>)
        .WithLatestFrom(content_index)
        .Subscribe(fun struct (e, (content, c)) ->
            let test =
                if c = content.Length then
                    false
                else
                    let nextChar = content.[c]

                    //如果是ascii
                    if Char.IsAsciiLetter nextChar then
                        String.Equals(keyboard.Text, string nextChar, StringComparison.OrdinalIgnoreCase)
                    else
                        keyboard.Text = string nextChar
                        || Essay.ignoreShift nextChar keyboard.Text

            if test then
                keyboard.Clear()
                let c1 = c + 1
                charIndex.OnNext c1
                scrollToCurrent richTextBox c1
        )
    |> disposable.Add

    (window.PreviewKeyDown :?> IObservable<_>)
        .Where(fun (e: KeyEventArgs) -> e.Key = Key.Left || e.Key = Key.Right)
        .Do(fun e -> e.Handled <- true)
        .WithLatestFrom(content_index)
        .Subscribe(fun struct (e: KeyEventArgs, (content, c)) ->
            keyboard.Clear()
            if e.Key = Key.Left && c > 0 then
                charIndex.OnNext(c - 1)
            if e.Key = Key.Right && c < content.Length then
                charIndex.OnNext(c + 1)
        )
    |> disposable.Add

    //保持热度
    fileContent.Connect() |> disposable.Add

    window.Closing.Add(fun _ ->
        charIndex.Dispose()
        disposable.Dispose()
    )

    window

module AnqiEnglish.EnglishTypingWindow

open System
open System.Diagnostics

open System.Windows
open System.Windows.Input
open System.Windows.Controls
open System.Windows.Media
open System.Windows.Documents

open System.IO
open System.Text

open System.Reactive.Subjects
open System.Reactive.Disposables
open System.Reactive.Linq

open Microsoft.Win32

open MahApps.Metro.Controls
open AnqiEnglish.GreenWhite

/// 初始化主窗口并绑定事件
let createWindow () =
    let window = App.loadXaml "EnglishTypingWindow.xaml" :?> MetroWindow

    let openFileButton = window.FindName("openFileButton") :?> Button
    let indexDisplay = window.FindName("indexDisplay") :?> TextBlock
    let article = window.FindName("article") :?> FlowDocument
    let richTextBox = window.FindName("richTextBox") :?> RichTextBox
    let keyboard = window.FindName("keyboard") :?> TextBox

    let disposable = new CompositeDisposable()

    let openFileDialog =
        let dialog = new OpenFileDialog()
        dialog.Filter <- "文本文件|*.txt|所有文件|*.*"
        dialog

    let fileLines =
        (openFileButton.Click :?> IObservable<_>)
            .Select(fun _ ->
                if openFileDialog.ShowDialog() = Nullable true then
                    let fileName = openFileDialog.FileName
                    FileLines.load fileName |> Some
                else
                    None
            )
            .Where(Option.isSome)
            .Select(Option.get)
            .Publish()

    let paraIndex = new Subject<int>()
    let charIndex = new Subject<int>()

    let position = Observable.Zip(paraIndex, charIndex, fun p c -> p, c)
    let pcf =
        Observable.CombineLatest(position, fileLines, fun (p, c) f -> p, c, f)

    //显示当前字符的程序
    pcf
        .Select(fun (p, c, f) ->
            let currentLine = f.lines.[p]
            //let maybeChar =
            if c = currentLine.Length then
                sprintf "第%d段，第%d字；<Enter>" p c
            else
                let currentChar = currentLine.[c]
                if currentChar = ' ' || currentChar = '　' then
                    sprintf "第%d段，第%d字；<空格>" p c
                else
                    sprintf "第%d段，第%d字；%c" p c currentChar
        )
        .Subscribe(fun s -> indexDisplay.Text <- s)
    |> disposable.Add

    position
        .Buffer(2, 1)
        .Where(fun ls -> ls.Count = 2)
        .WithLatestFrom(fileLines)
        .Subscribe(fun struct (ls, flines) ->
            let paraIdx0, chrIdx0 = ls.[0]
            let paraIdx1, chrIdx1 = ls.[1]

            flines.lines
            |> Array.iteri(fun idx text ->
                let paragraph = article.Blocks |> Seq.item idx :?> Paragraph

                let (|AllGreen|GreenWhite|AllWhite|) (paraIdx, chrIdx) =
                    if idx < paraIdx then
                        AllGreen
                    elif idx = paraIdx then
                        if chrIdx <= 0 then
                            AllWhite
                        else
                            GreenWhite
                    else
                        AllWhite

                match (paraIdx0, chrIdx0), (paraIdx1, chrIdx1) with
                | AllGreen, AllGreen -> ()
                | AllWhite, AllWhite -> ()

                | AllGreen, AllWhite ->
                    let run = paragraph.Inlines.FirstInline :?> Run
                    run.Foreground <- Brushes.White

                | AllWhite, AllGreen ->
                    let run = paragraph.Inlines.FirstInline :?> Run
                    run.Foreground <- Brushes.Lime

                | GreenWhite, AllGreen ->
                    paragraph.Inlines.Clear()
                    paragraph.Inlines.Add(Run(Foreground = Brushes.Lime, Text = text))

                | GreenWhite, AllWhite ->
                    paragraph.Inlines.Clear()
                    paragraph.Inlines.Add(Run(text))

                | _, GreenWhite -> createGreenWhiteParagraph paragraph text chrIdx1

            )
        )
    |> disposable.Add

    (article.MouseDown :?> IObservable<_>)
        .Subscribe(fun (e: MouseButtonEventArgs) ->
            keyboard.Clear()

            match e.OriginalSource with
            | :? Run as run ->
                let paragraph = run.Parent :?> Paragraph

                // 获取段落索引
                let paraIdx =
                    article.Blocks
                    |> Seq.cast<Block>
                    |> Seq.findIndex(fun block -> Object.ReferenceEquals(block, paragraph))

                // TextRange
                let textRange =
                    let mousePos = e.GetPosition(richTextBox)
                    let textPointer = richTextBox.GetPositionFromPoint(mousePos, true)
                    TextRange(run.ContentStart, textPointer)

                // 计算字符索引
                let chrIdx =
                    getRunOffsetInParagraph run paragraph
                    + textRange.Text.Length

                paraIndex.OnNext paraIdx
                charIndex.OnNext chrIdx

            | _ -> ()
        )
    |> disposable.Add

    (window.PreviewKeyDown :?> IObservable<_>)
        .Where(fun (e: KeyEventArgs) -> e.Key = Key.Left)
        .Do(fun e -> e.Handled <- true)
        .WithLatestFrom(position)
        .Subscribe(fun struct (e: KeyEventArgs, (p, c)) ->
            keyboard.Clear()

            if c > 0 then
                paraIndex.OnNext p
                charIndex.OnNext(c - 1)
        )
    |> disposable.Add

    let calculateNextPosition (lines: string[]) (pidx: int) (cidx: int) =
        if pidx < 0 || pidx >= lines.Length then
            pidx, cidx
        else
            let currentLine = lines.[pidx]

            if cidx < currentLine.Length then
                pidx, cidx + 1
            elif pidx + 1 < lines.Length then
                (pidx + 1, 0)
            else
                pidx, cidx

    (window.PreviewKeyDown :?> IObservable<_>)
        .Where(fun (e: KeyEventArgs) -> e.Key = Key.Right)
        .Do(fun e -> e.Handled <- true)
        .WithLatestFrom(pcf)
        .Subscribe(fun struct (e: KeyEventArgs, (p, c, f)) ->
            keyboard.Clear()
            let p1, c1 = calculateNextPosition f.lines p c
            paraIndex.OnNext p1
            charIndex.OnNext c1
        )
    |> disposable.Add

    (keyboard.TextChanged :?> IObservable<_>)
        .WithLatestFrom(pcf)
        .Subscribe(fun struct (e, (p, c, f)) ->
            let currentLine = f.lines.[p]

            let test =
                if c = currentLine.Length then
                    //如果是段尾
                    match keyboard.Text with
                    | "\r\n"
                    | "\n"
                    | " " -> true
                    | _ -> false
                else
                    let currentChar = currentLine.[c]

                    //如果是ascii
                    if Char.IsAsciiLetter currentChar then
                        String.Equals(
                            keyboard.Text,
                            string currentChar,
                            StringComparison.OrdinalIgnoreCase
                        )

                    else
                        keyboard.Text = string currentChar
                        || currentChar = '<' && keyboard.Text = ","
                        || currentChar = '>' && keyboard.Text = "."
                        || currentChar = '?' && keyboard.Text = "/"
                        || currentChar = ':' && keyboard.Text = ";"
                        || currentChar = '\"' && keyboard.Text = "'"
                        || currentChar = '{' && keyboard.Text = "["
                        || currentChar = '}' && keyboard.Text = "]"
                        || currentChar = '|' && keyboard.Text = "\\"
                        || currentChar = '+' && keyboard.Text = "="
                        || currentChar = '_' && keyboard.Text = "-"
                        || currentChar = '~' && keyboard.Text = "`"
                        || currentChar = '!' && keyboard.Text = "1"
                        || currentChar = '@' && keyboard.Text = "2"
                        || currentChar = '#' && keyboard.Text = "3"
                        || currentChar = '$' && keyboard.Text = "4"
                        || currentChar = '%' && keyboard.Text = "5"
                        || currentChar = '^' && keyboard.Text = "6"
                        || currentChar = '&' && keyboard.Text = "7"
                        || currentChar = '*' && keyboard.Text = "8"
                        || currentChar = '(' && keyboard.Text = "9"
                        || currentChar = ')' && keyboard.Text = "0"

            if test then
                keyboard.Clear()
                let p1, c1 = calculateNextPosition f.lines p c
                paraIndex.OnNext p1
                charIndex.OnNext c1
                scrollToCurrent richTextBox p1 c1
        )
    |> disposable.Add

    // 打开
    fileLines.Subscribe(fun flines ->
        initialArticle article flines.lines
        window.Title <- $"英文打字 - {Path.GetFileName(flines.fileName)}"
        keyboard.Clear()
        paraIndex.OnNext 0
        charIndex.OnNext 0
    )
    |> disposable.Add

    //保持热度
    fileLines.Connect() |> disposable.Add

    window.Closing.Add(fun _ ->
        paraIndex.Dispose()
        charIndex.Dispose()
        disposable.Dispose()
    )

    window

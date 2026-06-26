module Articles.ChineseTypingWindow

open System
open System.IO
open System.Windows.Controls
open System.Reactive.Linq
open System.Reactive.Disposables
open System.Reactive.Subjects
open System.Text

open MahApps.Metro.Controls
open Microsoft.Win32

open System.Windows.Media

open PinyinParser
open System.Windows
open System.Windows.Input
open System.Windows.Documents

open Articles.GreenWhite

/// 主窗口
let create () =
    let window = App.loadXaml "ChineseTypingWindow.xaml" :?> MetroWindow

    let openFileButton = window.FindName("openFileButton") :?> Button
    let indexDisplay = window.FindName("indexDisplay") :?> TextBlock

    let richTextBox = window.FindName("richTextBox") :?> RichTextBox
    let article = window.FindName("article") :?> FlowDocument

    let currentCharacterText =
        window.FindName("currentCharacterText") :?> TextBlock
    let doublePinyinTips = window.FindName("doublePinyinTips") :?> TextBlock

    let pinyinMethodComboBox =
        window.FindName("pinyinMethodComboBox") :?> ComboBox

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

    position
        .Select(fun (p, c) -> sprintf "第%d段，第%d字" p c)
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

    ///选择比较方法
    let pinyinMethod =
        (pinyinMethodComboBox.SelectionChanged :?> IObservable<_>)
            .Select(fun _ -> pinyinMethodComboBox.SelectedIndex)
            .DistinctUntilChanged()
            .StartWith(pinyinMethodComboBox.SelectedIndex)
            .Select(PinyinMethod.ofValue)
            .Publish()

    //显示当前字符的程序
    pcf
        .Select(fun (p, c, f) ->
            let currentLine = f.lines.[p]
            if c = currentLine.Length then
                None
            else
                let currentChar = currentLine.[c]
                Some currentChar
        )
        .Subscribe(fun maybeChar ->
            currentCharacterText.Text <-
                match maybeChar with
                | None -> "<Enter>"
                | Some ch ->
                    // 半角空格 U+0020 或全角空格 U+3000
                    if ch = ' ' || ch = '　' then // 可以直接用全角空格字符
                        "<空格>"
                    elif Hanzi.fulls.ContainsKey ch then
                        let fulls = Hanzi.fulls.[ch] |> String.concat " "
                        $":{ch} {fulls}"
                    else
                        $":'{ch}'"
        )
    |> disposable.Add

    let pcfm =
        Observable.CombineLatest(pcf, pinyinMethod, fun (p, c, f) m -> p, c, f, m)

    (keyboard.TextChanged :?> IObservable<_>)
        .WithLatestFrom(pcfm)
        .Subscribe(fun struct (e: TextChangedEventArgs, (p, c, f, m)) ->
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

                    if Char.IsAsciiLetter currentChar then
                        String.Equals(
                            keyboard.Text,
                            string currentChar,
                            StringComparison.OrdinalIgnoreCase
                        )
                    elif Hanzi.fulls.ContainsKey currentChar then
                        //如果是汉字
                        match m with
                        | CapitalLetter ->
                            Hanzi.capitals.[currentChar]
                            |> Seq.exists(fun cap ->
                                String.Equals(
                                    cap,
                                    keyboard.Text,
                                    StringComparison.OrdinalIgnoreCase
                                )
                            )
                        | DoublePinyin ->
                            Hanzi.dbls.[currentChar]
                            |> Seq.exists(fun dbl ->
                                String.Equals(
                                    dbl,
                                    keyboard.Text,
                                    StringComparison.OrdinalIgnoreCase
                                )
                            )
                        | FullPinyin ->
                            Hanzi.fulls.[currentChar]
                            |> Seq.exists(fun full ->
                                String.Equals(
                                    full,
                                    keyboard.Text,
                                    StringComparison.OrdinalIgnoreCase
                                )
                            )
                    else
                        keyboard.Text = string currentChar
                        || KeyboardMappings.isMatch currentChar keyboard.Text

            if test then
                keyboard.Clear()
                let p1, c1 = calculateNextPosition f.lines p c
                paraIndex.OnNext p1
                charIndex.OnNext c1
                scrollToCurrent richTextBox p1 c1
        )
    |> disposable.Add

    //专门用于双拼提示事件
    (keyboard.TextChanged :?> IObservable<_>)
        .WithLatestFrom(pcfm)
        .Subscribe(fun struct (e: TextChangedEventArgs, (p, c, f, m)) ->
            let currentLine = f.lines.[p]

            let tryGetInput () =
                if c = currentLine.Length then
                    None
                else
                    let currentChar = currentLine.[c]

                    if Hanzi.fulls.ContainsKey currentChar then
                        //如果是汉字
                        match m with
                        | CapitalLetter -> None
                        | DoublePinyin ->
                            let s = keyboard.Text
                            if s.Length = 1 && Char.IsAsciiLetter s.[0] then
                                Some(currentChar, s.[0])
                            else
                                None
                        | FullPinyin -> None

                    else
                        None
            match tryGetInput() with
            | None -> doublePinyinTips.Text <- ""
            | Some(hz, c) ->
                let fulls = Hanzi.fulls.[hz]
                let vowels = Hanzi.vowels.[c]
                let vowels =
                    vowels
                    |> Set.filter(fun (f, vowel, full) -> fulls.Contains full)
                    |> Set.map(fun (f, vowel, full) -> f, vowel)

                let outp =
                    vowels
                    |> Seq.map(fun (f, vowel) -> sprintf "%c-%s" f vowel)
                    |> String.concat " "
                doublePinyinTips.Text <- outp

        )
    |> disposable.Add

    // 打开
    fileLines.Subscribe(fun flines ->
        initialArticle article flines.lines
        window.Title <- $"中文打字<{Path.GetFileName(flines.fileName)}>"
        keyboard.Clear()

        paraIndex.OnNext 0
        charIndex.OnNext 0

    )
    |> disposable.Add

    // 等订阅完成再连接
    pinyinMethod.Connect() |> disposable.Add
    fileLines.Connect() |> disposable.Add

    window.Closing.Add(fun _ -> disposable.Dispose())

    window

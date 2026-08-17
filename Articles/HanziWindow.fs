module Articles.HanziWindow

open Microsoft.Win32

open System
open System.IO
open System.Text

open System.Windows
open System.Windows.Controls
open System.Windows.Media
open System.Windows.Input
open System.Windows.Documents

open System.Reactive.Linq
open System.Reactive.Disposables
open System.Reactive.Subjects

open MahApps.Metro.Controls

open PinyinParser

open FSharp.Idioms.Literal
open FSharp.ReactiveWpf.GreenWhite

/// 主窗口
let create () =
    let window = App.loadXaml "HanziWindow.xaml" :?> MetroWindow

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

    let fileContent =
        (openFileButton.Click :?> IObservable<_>)
            .Select(fun _ ->
                if openFileDialog.ShowDialog() = Nullable true then
                    let fileName = openFileDialog.FileName
                    let content = 
                        File.ReadAllText(fileName, Encoding.UTF8).ToCharArray()
                        |> Array.filter(fun c -> Hanzi.fulls.ContainsKey c)
                        |> String

                    Some(fileName, content)
                else
                    None
            )
            .Where(Option.isSome)
            .Select(Option.get)
            .Publish()

    let charIndex = new Subject<int>()

    charIndex.Subscribe(fun c -> indexDisplay.Text <- $"第 {c} 字")
    |> disposable.Add

    let content_index =
        Observable.CombineLatest(charIndex, fileContent, fun c (_, txt) -> txt, c)

    let nextChar =
        charIndex
            .WithLatestFrom(fileContent)
            .Select(fun struct (i, (filename, content)) ->
                if i > content.Length - 1 then
                    None
                else
                    Some content.[i]
            )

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

    ///选择比较方法
    let pinyinMethod =
        (pinyinMethodComboBox.SelectionChanged :?> IObservable<_>)
            .Select(fun _ -> pinyinMethodComboBox.SelectedIndex)
            .DistinctUntilChanged()
            .StartWith(pinyinMethodComboBox.SelectedIndex)
            .Select(PinyinMethod.ofValue)
            .Publish()

    //显示当前字符的程序
    nextChar.Subscribe(fun nextChar ->
        currentCharacterText.Text <-
            match nextChar with
            | None -> "<结束了>"
            | Some ch ->
                if Hanzi.fulls.ContainsKey ch then
                    let fulls = Hanzi.fulls.[ch] |> String.concat " "
                    $">{ch} {fulls}"
                else
                    $">{ch}"
    )
    |> disposable.Add

    let cp =
        Observable.CombineLatest(charIndex, nextChar, pinyinMethod, fun i c p -> i, c, p)

    //专门用于双拼提示事件
    (keyboard.TextChanged :?> IObservable<_>)
        .WithLatestFrom(cp)
        .Subscribe(fun struct (e: TextChangedEventArgs, (i, nextChar, pinyin)) ->

            let tryGetInput () =
                match nextChar with
                | None -> None
                | Some currentChar ->
                    match pinyin with
                    | CapitalLetter -> None
                    | DoublePinyin ->
                        let s = keyboard.Text
                        if s.Length = 1 && Char.IsAsciiLetter s.[0] then
                            Some(currentChar, s.[0])
                        else
                            None
                    | FullPinyin -> None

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
        .WithLatestFrom(cp)
        .Subscribe(fun struct (e: TextChangedEventArgs, (i, c, p)) ->

            let test =
                match c with
                | None -> false
                | Some currentChar ->
                    match p with
                    | CapitalLetter ->
                        Hanzi.capitals.[currentChar]
                        |> Seq.exists(fun cap -> String.Equals(cap, keyboard.Text, StringComparison.OrdinalIgnoreCase))
                    | DoublePinyin ->
                        Hanzi.dbls.[currentChar]
                        |> Seq.exists(fun dbl -> String.Equals(dbl, keyboard.Text, StringComparison.OrdinalIgnoreCase))
                    | FullPinyin ->
                        Hanzi.fulls.[currentChar]
                        |> Seq.exists(fun full ->
                            String.Equals(full, keyboard.Text, StringComparison.OrdinalIgnoreCase)
                        )

            if test then
                keyboard.Clear()
                let c1 = i + 1
                charIndex.OnNext c1
                scrollToCurrent richTextBox c1
        )
    |> disposable.Add

    // 等订阅完成再连接
    pinyinMethod.Connect() |> disposable.Add
    fileContent.Connect() |> disposable.Add

    window.Closing.Add(fun _ -> disposable.Dispose())

    window

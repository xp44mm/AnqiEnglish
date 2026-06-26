module Stroke.HomophonicCharactersWindow

open Stroke.Scaffold

open System
open System.IO
open System.Linq
open System.Windows.Input
open System.Windows.Controls
open System.Windows.Media

open System.Reactive.Disposables
open System.Reactive.Linq
open System.Reactive.Subjects

open MahApps.Metro.Controls
open FSharp.ReactiveWpf
open System.Reflection
open PinyinParser
open System.Windows.Controls.Primitives
open System.Diagnostics
open System.Windows

/// 初始化主窗口并绑定事件
let createWindow (db: StrokeDbContext) =
    let window =
        App.loadXaml "HomophonicCharactersWindow.xaml" :?> MetroWindow
    let pyMethodComboBox = window.FindName("pyMethodComboBox") :?> ComboBox
    let indexDisplay = window.FindName("indexDisplay") :?> TextBlock
    let setIndex = window.FindName("setIndex") :?> Button
    let editHanziButton =
        window.FindName("editHanziButton") :?> Button

    let input = window.FindName("input") :?> TextBox
    let pinyin = window.FindName("pinyin") :?> TextBox
    let characters = window.FindName("characters") :?> TextBox

    let disposable = new CompositeDisposable()

    let tbl = db.Pinyins.ToArray()
    let count = tbl.Count()
    let index = new BehaviorSubject<int>(0)
    index.Subscribe(fun i ->
        if i >= 0 && i < count then
            indexDisplay.Text <- sprintf "%d/%d" i count
    )
    |> disposable.Add

    let currentRow =
        index.Where(fun i -> i >= 0 && i < count).Select(fun i -> tbl.[i])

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
            if i < count - 1 then
                input.Clear()
                index.OnNext(i + 1)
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

    ///选择比较方法
    let pinyinMethod =
        (pyMethodComboBox.SelectionChanged :?> IObservable<_>)
            .Select(fun _ -> pyMethodComboBox.SelectedIndex)
            .DistinctUntilChanged()
            .StartWith(pyMethodComboBox.SelectedIndex)
            .Select(PinyinMethod.ofValue)
            .Publish()

    (input.TextChanged :?> IObservable<_>)
        .WithLatestFrom(Observable.CombineLatest(index, pinyinMethod, fun i m -> i, m))
        .Select(fun struct (_, (i, m)) ->
            let l = tbl.[i].Letter
            i, l, m
        )
        .Subscribe(fun (i, full, m) ->
            let answer = input.Text
            let test =
                match m with
                | CapitalLetter ->
                    let cap = full.Substring(0, 1)
                    String.Equals(cap, answer, StringComparison.OrdinalIgnoreCase)
                | DoublePinyin ->
                    let dbl = Pinyin.getDoublePinyin full
                    String.Equals(dbl, answer, StringComparison.OrdinalIgnoreCase)
                | FullPinyin -> String.Equals(full, answer, StringComparison.OrdinalIgnoreCase)

            if test then
                let nextIdx = if i >= count - 1 then 0 else i + 1
                index.OnNext(nextIdx)
        )
    |> disposable.Add

    let currentPlayList =
        currentRow.Select(fun py ->
            let pinyin = py.Letter
            [|
                yield pinyin
                for i in 0..5 do
                    yield pinyin + string i
            |]
            |> Array.map(fun nm -> Path.Combine(App.audioBasePath, nm + ".mp3"))
            |> Array.filter(File.Exists)
        )

    // 音频播放器
    let mediaPlayer = new MediaPlayer()

    let playlistPlayer =
        MediaPlayer.createPlaylistObservable mediaPlayer currentPlayList

    playlistPlayer.Subscribe() |> disposable.Add

    currentRow.Subscribe(fun row ->
        characters.Text <- Characters.toView row.Characters
        pinyin.Text <- row.Letter
        input.Clear()
        input.Focus() |> ignore
    )
    |> disposable.Add

    //只执行一次的热度
    pinyinMethod.Connect() |> disposable.Add

    (editHanziButton.Click :?> IObservable<_>)
        .WithLatestFrom(currentRow)
        .Subscribe(fun struct (_, row) ->
            let dialog,getNewText = EditHomophonicCharactersWindow.createWindow(characters.Text)
            dialog.Owner <- window
            if dialog.ShowDialog() = Nullable true then
                let editedCharacters = getNewText()
                let newCharacters = Characters.from editedCharacters
                // 只在数据确实改变时才更新
                if newCharacters <> row.Characters then
                    row.Characters <- editedCharacters
                
                    // 保存到数据库
                    try
                        db.SaveChanges() |> ignore
                    
                        characters.Text <- editedCharacters
                    
                    with
                    | ex -> 
                        MessageBox.Show(
                            $"保存失败: {ex.Message}", 
                            "错误", 
                            MessageBoxButton.OK, 
                            MessageBoxImage.Error
                        ) |> ignore

            input.Focus() |> ignore

        )
    |> disposable.Add

    //window.Loaded.Add(fun _ -> input.Focus() |> ignore)
    //window.Activated.Add(fun _ -> input.Focus() |> ignore)
    window.Closing.Add(fun _ ->
        disposable.Dispose()
        index.Dispose()
    )

    window


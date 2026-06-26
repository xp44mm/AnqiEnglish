module Stroke.EditHomophonicCharactersWindow

open MahApps.Metro.Controls

open System
open System.Windows.Controls

open System.Reactive.Disposables


let createWindow (charactersText :string) =
    let window =
        App.loadXaml "EditHomophonicCharactersWindow.xaml" :?> MetroWindow

    let characters = window.FindName("characters") :?> TextBox

    characters.Text <- charactersText

    let disposable = new CompositeDisposable()

    window.Closing.Add(fun _ ->
        disposable.Dispose()
        window.DialogResult <- Nullable true
    )

    window,(fun () -> characters.Text)

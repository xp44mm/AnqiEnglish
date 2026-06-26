module Stroke.Characters

open System
open System.Text.RegularExpressions

let toView (chars: string) =
    let rgx = Regex("<br>", RegexOptions.IgnoreCase)
    rgx.Replace(chars, "\r\n")

let from (text: string) =
    let rgx = Regex(@"\r?\n")
    let items = rgx.Split text

    items
    |> Array.map (fun i -> i.Trim())
    |> Array.filter (String.IsNullOrEmpty >> not)
    |> Array.distinct
    |> String.concat "<br>"

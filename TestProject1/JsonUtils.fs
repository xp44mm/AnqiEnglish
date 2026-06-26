module JsonUtils

open System.IO
open System.Text

open FSharp.Idioms
open FSharp.Idioms.Jsons

let getFileNames (folder) =
    Directory.EnumerateFiles(folder, "*.json") |> Seq.toArray |> Array.sort

let lineseq (fileName: string) =
    seq {
        use reader = new StreamReader(fileName, Encoding.UTF8)

        while not reader.EndOfStream do
            yield reader.ReadLine()
    }

let updatePos (json: Json) (posMap: Map<string, string>) =
    let chooser (path: obj list) (srcJson: Json) =
        if
            not path.IsEmpty
            && (match List.last path with
                | :? string as name when name = "pos" -> true
                | _ -> false)
        then
            let src = srcJson.stringText

            if posMap.ContainsKey src then
                Some(Json.String posMap.[src])
            else
                None
        else
            None

    JsonPath.update json chooser

// 文件的每一行代表一个json对象
let getPos (json: Json) =
    json
    |> JsonPath.enumerate
    |> Seq.filter (fun (path, _) ->
        not path.IsEmpty
        && (match List.last path with
            | :? string as name when name = "pos" -> true
            | _ -> false))
    |> Seq.map (fun (path, json) -> json.stringText)

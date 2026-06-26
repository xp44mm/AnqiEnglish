namespace TestProject1

open Xunit


open System
open System.Reflection
open System.Reactive.Subjects

open FSharp.Idioms
open FSharp.Idioms.Literal

type PinyinParserTest(output: ITestOutputHelper) =

    [<Fact>]
    member _.``生成自然码双拼键位表``() =
        let vowels =
            PinyinParser.Pinyin.vowelMap
            |> Map.toList
            |> List.map(fun (a,b) -> b,a.Replace('v','ü'))
            |> List.filter(fun (a,b) -> a <> b)

        let src =                [
            yield! vowels
            //"v", "ü"
            //"t","üe"
            //"p","ün"
            "v", "zh"
            "i", "ch"
            "u", "sh"
                ]

        let tgt =
            src
            |> Set.ofList
            |> Set.toList
            |> List.groupBy fst
            |> List.map(fun (k,ls) ->
                let v =
                    ls 
                    |> List.map snd
                k,v
            )
        for i in tgt do
            output.WriteLine(stringify i)

namespace Stroke

open Xunit


open FSharp.xUnit

open System
open System.IO
open System.Text
open System.Text.RegularExpressions
open Microsoft.Data.Sqlite
open System.Windows

open System.Reactive
open System.Reactive.Concurrency
open System.Reactive.Linq
open System.Reactive.Threading.Tasks
open System.Threading.Tasks
open System
open System.Text

open FSharp.Idioms
open FSharp.Idioms.Literal

open FSharp.RfcJson
open System.Net.Http

type PolyphonicCharacterTest(output: ITestOutputHelper) =

    //本程序基于此文件的数据
    let sourcePath = @"D:\Application Data\崔安琪\中文词典\多音字.tsv"

    [<Fact>]
    member _.``多音字转数字声调``() =
        let lines = File.ReadAllLines(sourcePath, Encoding.UTF8)
        let title = lines |> Array.head
        let lines = lines |> Array.tail

        let hanziPronunciations =
            lines
            |> Array.map(fun s ->
                let fields = s.Split [| '\t' |] |> Array.map(fun s -> s.Trim())
                let hanzi = fields.[0]
                let pronuns = fields.[1]
                let pronuns =
                    pronuns.Split [| ' ' |]
                    |> Array.map(fun s -> s.Trim() |> PinyinParser.Pinyin.convertPinyin)
                    |> Array.toList
                //|> String.concat " "
                hanzi, pronuns
            )

        for (hz, ps) in hanziPronunciations do
            output.WriteLine $"{hz}:{stringify ps}"

        let outp = [|
            sprintf "hanzi%cvoices" '\t'
            yield!
                hanziPronunciations
                |> Array.map(fun (hanzi, pronunciations) ->
                    sprintf "%s\t%s" hanzi (String.concat " " pronunciations)
                )
        |]

        let tgtPath =
            Path.Combine(Path.GetDirectoryName(sourcePath), "数字声调的多音字.tsv")
        File.WriteAllLines(tgtPath, outp, Encoding.UTF8)
        output.WriteLine(tgtPath)

    [<Fact>]
    member _.``多音字转英语拼音无声调``() =
        let lines = File.ReadAllLines(sourcePath, Encoding.UTF8)
        let title = lines |> Array.head
        let lines = lines |> Array.tail

        let hanziPronunciations =
            lines
            |> Array.map(fun s ->
                let fields = s.Split [| '\t' |] |> Array.map(fun s -> s.Trim())
                let hanzi = fields.[0]
                let pronuns = fields.[1]
                let pronuns =
                    pronuns.Split [| ' ' |]
                    |> Array.map(fun s ->
                        match s.Trim() |> PinyinParser.Pinyin.getLetters with
                        | "hng" -> "heng"
                        | "ng" -> "eng"
                        | x -> x
                    )
                    |> Set.ofArray
                hanzi, pronuns
            )
        //for (hz, ps) in hanziPronunciations do
        //    let ps = String.concat " " ps
        //    output.WriteLine $"{hz}:{ps}"

        let outp = [|
            String.concat "\t" [ "hanzi"; "pinyin" ]
            yield!
                hanziPronunciations
                |> Array.map(fun (hanzi, pinyin) ->
                    let pinyin = String.concat " " pinyin
                    String.concat "\t" [ hanzi; pinyin ]
                )
        |]

        let tgtPath =
            Path.Combine(Path.GetDirectoryName(sourcePath), "多音字带英语拼音无声调.tsv")
        File.WriteAllLines(tgtPath, outp, Encoding.UTF8)
        output.WriteLine(tgtPath)

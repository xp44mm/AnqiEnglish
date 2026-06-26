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

type LingoesTest(output: ITestOutputHelper) =

    [<Fact(Skip = "only once needed")>]
    member _.``提取strokeJsonPath``() =
        let strokeJsonPath = @"D:\Application Data\崔安琪\中文词典\stroke.json"

        let json =
            File.ReadAllText(strokeJsonPath, Encoding.UTF8)
            |> JsonCompiler.compile

        let rows = [
            for a in json.elements do
                let capital = a.elements.Head.stringText
                //output.WriteLine $"{capital}"
                for b in a.elements.Tail do
                    let letters = b.elements.Head.stringText
                    //output.WriteLine $"{letters}"
                    for c in b.elements.Tail do
                        let d = c.stringText.Split '|'
                        let voice = d.[0]

                        for hanzi in d.[1..] do
                            yield {|
                                capital = capital
                                letters = letters
                                voice = voice
                                hanzi = hanzi
                            |}
        ]

        let content = [
            "capital\tletters\tvoice\thanzi"
            for row in rows do
                $"{row.capital}\t{row.letters}\t{row.voice}\t{row.hanzi}"
        ]

        let path = strokeJsonPath.Split('.').[0] + ".tsv"
        File.WriteAllLines(path, content, Encoding.UTF8)
        output.WriteLine path

    [<Fact>]
    member _.``distinct voice``() =
        let path = @"D:\Application Data\崔安琪\中文词典\stroke.tsv"
        let lines = File.ReadAllLines(path, Encoding.UTF8)
        let lines = lines |> Array.tail
        let voices =
            lines
            |> Array.map(fun s -> (s.Split [| '\t' |]).[2].Trim())
            |> Array.map(PinyinParser.Pinyin.convertPinyin)
            |> Array.distinct

        for v in voices do
            output.WriteLine v
        File.WriteAllLines(@"D:\Application Data\崔安琪\中文词典\tone.txt", voices, Encoding.UTF8)

    [<Fact(Skip = "https://www.putonghuaweb.com/static/mp3/{tone}.mp3")>]
    member _.``download mp3``() =
        let path = @"D:\Application Data\崔安琪\中文词典\tone.txt"
        let target = @"D:\Application Data\崔安琪\中文词典\pinyin tone voices"
        let tcs = TaskCompletionSource()

        File
            .ReadAllLines(path, Encoding.UTF8)
            .ToObservable()
            .SelectMany(fun tone ->
                let url = $"https://www.putonghuaweb.com/static/mp3/{tone}.mp3"
                task {
                    use client = new HttpClient()

                    try
                        let! bytes = client.GetByteArrayAsync(url)
                        let tgtPath = Path.Combine(target, $"{tone}.mp3")
                        do! File.WriteAllBytesAsync(tgtPath, bytes)
                    with _ ->
                        output.WriteLine($"{tone}-不存在")
                }
            )
            .Subscribe(CompletionObserver(fun _ -> tcs.SetResult()))
        |> ignore

        tcs.Task

    [<Fact(Skip = "lingoes")>]
    member _.``汉字拼音检字表``() =
        let path = @"D:\Application Data\崔安琪\中文词典\stroke.tsv"
        let lines = File.ReadAllLines(path, Encoding.UTF8)
        let title = lines |> Array.head
        let lines = lines |> Array.tail //去标题

        let data =
            lines
            |> Array.map(fun s ->
                let fields = s.Split [| '\t' |] |> Array.map(fun s -> s.Trim())
                let capital = fields.[0]
                let letters = fields.[1]
                let voice = fields.[2]
                let hanzi = fields.[3]

                //let tone = Pinyin.getTone voice
                //Should.equal letters (Pinyin.getLetters voice)
                capital, letters, voice, hanzi
            )
            |> Set.ofArray
            |> Set.toArray
        let outp = [|
            title
            yield!
                data
                |> Array.map(fun (capital, letters, voice, hanzi) ->
                    sprintf "%s\t%s\t%s\t%s" capital letters voice hanzi
                )
        |]
        let tgtPath = Path.Combine(Path.GetDirectoryName(path), "lingoes.tsv")
        File.WriteAllLines(tgtPath, outp, Encoding.UTF8)

    [<Fact>]
    member _.``汉字检索拼音``() =
        let path = @"D:\Application Data\崔安琪\中文词典\lingoes.tsv"
        let lines = File.ReadAllLines(path, Encoding.UTF8)
        let title = lines |> Array.head
        let lines = lines |> Array.tail

        let data =
            lines
            |> Array.map(fun s ->
                let fields = s.Split [| '\t' |] |> Array.map(fun s -> s.Trim())
                let capital = fields.[0]
                let letters = fields.[1]
                let voice = fields.[2]
                let hanzi = fields.[3]

                hanzi, voice
            )
            |> Array.groupBy fst
            |> Array.map(fun (hanzi, gp) ->
                let voices =
                    gp
                    |> Array.map snd
                    |> Set.ofArray
                    |> String.concat " "
                hanzi, voices

            )
            |> Set.ofArray
            |> Set.toArray

        let outp = [|
            sprintf "hanzi%cvoices" '\t'
            yield!
                data
                |> Array.map(fun (hanzi, voices) -> sprintf "%s\t%s" hanzi voices)
        |]
        let tgtPath = Path.Combine(Path.GetDirectoryName(path), "汉字检索拼音.tsv")
        File.WriteAllLines(tgtPath, outp, Encoding.UTF8)

    [<Fact(Skip="generated file")>]
    member _.``汉字检索拼音2``() =
        let path = @"D:\Application Data\崔安琪\中文词典\汉字检索拼音.tsv"
        let lines = File.ReadAllLines(path, Encoding.UTF8)
        let title = lines |> Array.head
        let lines = lines |> Array.tail

        let data =
            lines
            |> Array.map(fun s ->
                let fields = s.Split [| '\t' |] |> Array.map(fun s -> s.Trim())
                let hanzi = fields.[0]
                let voice = fields.[1]
                let voices =
                    voice.Split [| ' ' |]
                    |> Array.map(fun s -> s.Trim() |> PinyinParser.Pinyin.convertPinyin)
                    |> String.concat " "
                hanzi, voices
            )

        let outp = [|
            sprintf "hanzi%cvoices" '\t'
            yield!
                data
                |> Array.map(fun (hanzi, voices) -> sprintf "%s\t%s" hanzi voices)
        |]
        let tgtPath = Path.Combine(Path.GetDirectoryName(path), "汉字检索拼音2.tsv")
        output.WriteLine(tgtPath)
        File.WriteAllLines(tgtPath, outp, Encoding.UTF8)

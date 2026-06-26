namespace AnqiEnglish

open System
open System.IO
open System.Text
open System.Text.RegularExpressions
open System.Threading.Tasks

open System.Reactive
open System.Reactive.Linq
open System.Reactive.Concurrency

open Microsoft.Data.Sqlite

open Xunit


open FSharp.Idioms
open FSharp.Idioms.Jsons
open FSharp.Idioms.Literal

open FSharp.xUnit
open FSharp.RfcJson

type JsonTest(output: ITestOutputHelper) =
    let folder = @"D:\Application Data\崔安琪\英文单词书\unzip"

    /// 标准化pos
    let PartOfSpeech =
        Map.ofList
            [ //
                "V", "v."
                "[n", "n."
                "[复]n", "n.pl."
                "a", "adj."
                "a & n", "adj./n."
                "a &n", "adj./n."
                "a& ad", "adj./adv."
                "a& n", "adj./n."
                "a&ad", "adj./adv."
                "a&ad&n", "adj./adv./n."
                "a&n", "adj./n."
                "a&n&porn", "adj./n./porn."
                "a&n&prep", "adj./n./prep."
                "a&n&vt", "adj./n./v.t."
                "a&pron", "adj./pron."
                "a&v", "adj./v."
                "abbr", "abbr."
                "abstract:", "n.abs."
                "ad", "adv."
                "ad& a", "adv./adj."
                "ad&a", "adv./adj."
                "ad&conj", "adv./conj."
                "ad&prep", "adv./prep."
                "adj", "adj."
                "adj&adv", "adj./adv."
                "adj&n", "adj./n."
                "adj&pron", "adj./pron."
                "adj&pron&adv", "adj./pron./adv."
                "adv", "adv."
                "adv&adj", "adv./adj."
                "adv&adj&prep", "adv./adj./prep."
                "adv&conj", "adv./conj."
                "adv&int", "adv./int."
                "adv&n", "adv./n."
                "adv&prep", "adv./prep."
                "adv&prep&conj", "adv./prep./conj."
                "adv,prep", "adv./prep."
                "art", "art."
                "aux", "aux."
                "aux v", "aux."
                "auxiliary verb", "aux."
                "conj", "conj."
                "conj & prep", "conj./prep."
                "conj&adv", "conj./adv."
                "conj&n", "conj./n."
                "conj&prep", "conj./prep."
                "conj&pron", "conj./pron."
                "conjunction", "conj."
                "det", "det."
                "det & pron", "det./pron."
                "det,pron", "det./pron."
                "determiner", "det."
                "determiner.", "det."
                "indefinite article", "art."
                "int", "int."
                "inter", "int."
                "interj", "int."
                "interjection", "int."
                "intery", "int."
                "lint&n&a", "int./n./adj."
                "modal", "mod."
                "modal verb", "mod."
                "n", "n."
                "n & a", "n./adj."
                "n & adj", "n./adj."
                "n & v", "n./v."
                "n &v", "n./v."
                "n v&n", "n./v./n."
                "n&  v", "n./v."
                "n& a", "n./adj."
                "n& v", "n./v."
                "n& vi", "n./v.i."
                "n& vt", "n./v.t."
                "n&a", "n./adj."
                "n&a&ad", "n./adj./adv."
                "n&a&v", "n./adj./v."
                "n&a&vt", "n./adj./v.t."
                "n&ad", "n./adv."
                "n&adj", "n./adj."
                "n&adj&adv", "n./adj./adv."
                "n&v", "n./v."
                "n&v&a", "n./v./adj."
                "n&v&ad", "n./v./adv."
                "n&vi", "n./v.i."
                "n&vt", "n./v.t."
                "n&vt&adj", "n./v.t./adj."
                "n&vt&n", "n./v.t./n."
                "n&vt&vi", "n./v.t./v.i."
                "n(pl)", "n.pl."
                "neg", "neg."
                "num", "num."
                "num&pron", "num./pron."
                "number", "num."
                "prep", "prep."
                "prep & adv", "prep./adv."
                "prep&ad", "prep./adv."
                "prep&adv", "prep./adv."
                "prep&conj", "prep./conj."
                "prep&conj&adv", "prep./conj./adv."
                "prep&n", "prep./n."
                "prep&n&ad&a", "prep./n./adv./adj."
                "prep,adv", "prep./adv."
                "pron", "pron."
                "pron & adj", "pron./adj."
                "pron&adj", "pron./adj."
                "pron&adj&conj", "pron./adj./conj."
                "pron&adv", "pron./adv."
                "pron&conj", "pron./conj."
                "v", "v."
                "v & n", "v./n."
                "v & v aux", "v./aux."
                "v / n", "v./n."
                "v aux", "aux."
                "v& n", "v./n."
                "v&a", "v./adj."
                "v&adj", "v./adj."
                "v&n", "v./n."
                "v&prep", "v./prep."
                "v\\n", "v./n."
                "vbl", "v."
                "vi", "v.i."
                "vi& n", "v.i./n."
                "vi&n", "v.i./n."
                "vi&vi&n", "v.i./v.i./n."
                "vi&vt", "v.i./v.t."
                "vi&vt&n", "v.i./v.t./n."
                "vt", "v.t."
                "vt& n", "v.t./n."
                "vt& vi", "v.t./v.i."
                "vt&a", "v.t./adj."
                "vt&aux", "v.t./aux."
                "vt&n", "v.t./n."
                "vt&v", "v.t./v."
                "vt&vi", "v.t./v.i."
                "vt&vi&n", "v.t./v.i./n."
                "vt/n", "v.t./n."
            ]

    [<Fact>]
    member _.``获取指定文件夹中所有文件``() =
        let fileNames =
            Directory.EnumerateFiles(folder, "*.json")
            |> Seq.map (Path.GetFileNameWithoutExtension)
            |> Seq.map (sprintf "[<InlineData(\"%s\")>]")
            |> Seq.toArray
            |> Array.sort

        for fileName in fileNames do
            output.WriteLine fileName

    [<Fact
    //(Skip = "only once")
    >]
    member _.``pos extract``() =
        let poss =
            [
                for fileName in Directory.EnumerateFiles(folder, "*.json") do
                    for line in JsonUtils.lineseq (fileName) do
                        let json = JsonCompiler.compile line
                        yield! JsonUtils.getPos json
            ]
            |> Set.ofList

        for pos in poss do
            if PartOfSpeech.ContainsKey pos then
                ()
            else
                output.WriteLine($"{stringify pos}")

    [<Fact>]
    member _.``Rx 解析文件``() =
        let tcs = TaskCompletionSource()

        Directory
            .EnumerateFiles(folder, "*.json")
            .ToObservable()
            .ObserveOn(TaskPoolScheduler.Default)
            .SelectMany(fun fileName ->
                task {
                    let! lines = File.ReadAllLinesAsync(fileName, Encoding.UTF8)

                    return
                        lines
                        |> Array.Parallel.mapi (fun i l ->
                            JsonCompiler.compile l |> ignore
                            i
                        )
                }
            )
            .SelectMany(fun jsonArray -> jsonArray.ToObservable())
            .Subscribe(
                { new IObserver<_> with
                    member this.OnNext(json) = ()
                    member this.OnError err = tcs.SetException(err)

                    member this.OnCompleted() =
                        output.WriteLine("done!")
                        tcs.SetResult()
                }
            )
        |> ignore

        tcs.Task

    [<Theory>]
    [<InlineData("BEC_2")>]
    [<InlineData("BEC_3")>]
    [<InlineData("BeiShiGaoZhong_1")>]
    [<InlineData("BeiShiGaoZhong_10")>]
    [<InlineData("BeiShiGaoZhong_11")>]
    [<InlineData("BeiShiGaoZhong_2")>]
    [<InlineData("BeiShiGaoZhong_3")>]
    [<InlineData("BeiShiGaoZhong_4")>]
    [<InlineData("BeiShiGaoZhong_5")>]
    [<InlineData("BeiShiGaoZhong_6")>]
    [<InlineData("BeiShiGaoZhong_7")>]
    [<InlineData("BeiShiGaoZhong_8")>]
    [<InlineData("BeiShiGaoZhong_9")>]
    [<InlineData("CET4_1")>]
    [<InlineData("CET4_2")>]
    [<InlineData("CET4_3")>]
    [<InlineData("CET4luan_1")>]
    [<InlineData("CET4luan_2")>]
    [<InlineData("CET6_1")>]
    [<InlineData("CET6_2")>]
    [<InlineData("CET6_3")>]
    [<InlineData("CET6luan_1")>]
    [<InlineData("ChuZhong_2")>]
    [<InlineData("ChuZhong_3")>]
    [<InlineData("ChuZhongluan_2")>]
    [<InlineData("GMAT_2")>]
    [<InlineData("GMAT_3")>]
    [<InlineData("GMATluan_2")>]
    [<InlineData("GRE_2")>]
    [<InlineData("GRE_3")>]
    [<InlineData("GaoZhong_2")>]
    [<InlineData("GaoZhong_3")>]
    [<InlineData("GaoZhongluan_2")>]
    [<InlineData("IELTS_2")>]
    [<InlineData("IELTS_3")>]
    [<InlineData("IELTSluan_2")>]
    [<InlineData("KaoYan_1")>]
    [<InlineData("KaoYan_2")>]
    [<InlineData("KaoYan_3")>]
    [<InlineData("KaoYanluan_1")>]
    [<InlineData("Level4_1")>]
    [<InlineData("Level4_2")>]
    [<InlineData("Level4luan_1")>]
    [<InlineData("Level4luan_2")>]
    [<InlineData("Level8_1")>]
    [<InlineData("Level8_2")>]
    [<InlineData("Level8luan_2")>]
    [<InlineData("PEPChuZhong7_1")>]
    [<InlineData("PEPChuZhong7_2")>]
    [<InlineData("PEPChuZhong8_1")>]
    [<InlineData("PEPChuZhong8_2")>]
    [<InlineData("PEPChuZhong9_1")>]
    [<InlineData("PEPGaoZhong_1")>]
    [<InlineData("PEPGaoZhong_10")>]
    [<InlineData("PEPGaoZhong_11")>]
    [<InlineData("PEPGaoZhong_2")>]
    [<InlineData("PEPGaoZhong_3")>]
    [<InlineData("PEPGaoZhong_4")>]
    [<InlineData("PEPGaoZhong_5")>]
    [<InlineData("PEPGaoZhong_6")>]
    [<InlineData("PEPGaoZhong_7")>]
    [<InlineData("PEPGaoZhong_8")>]
    [<InlineData("PEPGaoZhong_9")>]
    [<InlineData("PEPXiaoXue3_1")>]
    [<InlineData("PEPXiaoXue3_2")>]
    [<InlineData("PEPXiaoXue4_1")>]
    [<InlineData("PEPXiaoXue4_2")>]
    [<InlineData("PEPXiaoXue5_1")>]
    [<InlineData("PEPXiaoXue5_2")>]
    [<InlineData("PEPXiaoXue6_1")>]
    [<InlineData("PEPXiaoXue6_2")>]
    [<InlineData("SAT_2")>]
    [<InlineData("SAT_3")>]
    [<InlineData("TOEFL_2")>]
    [<InlineData("TOEFL_3")>]
    [<InlineData("WaiYanSheChuZhong_1")>]
    [<InlineData("WaiYanSheChuZhong_2")>]
    [<InlineData("WaiYanSheChuZhong_3")>]
    [<InlineData("WaiYanSheChuZhong_4")>]
    [<InlineData("WaiYanSheChuZhong_5")>]
    [<InlineData("WaiYanSheChuZhong_6")>]
    member _.``POS Data Normalization``(fileName: string) =
        let srcfolder = @"D:\Application Data\崔安琪\英文单词书\unzip"
        let tgtfolder = @"D:\Application Data\崔安琪\英文单词书\pos"

        let sourcePath = Path.Combine(srcfolder, fileName + ".json")
        let targetPath = Path.Combine(tgtfolder, fileName + ".json")

        // 确保目标目录存在
        Directory.CreateDirectory(tgtfolder) |> ignore

        // 使用StreamWriter写入文件
        use writer = new StreamWriter(targetPath)

        for line in JsonUtils.lineseq sourcePath do
            let json = JsonCompiler.compile line
            let newjson = JsonUtils.updatePos json PartOfSpeech
            let newLine = Json.print newjson
            writer.WriteLine(newLine)

    [<Theory>]
    //[<InlineData("BEC_2")>]
    //[<InlineData("BEC_3")>]
    [<InlineData("BeiShiGaoZhong_1")>]
    [<InlineData("BeiShiGaoZhong_10")>]
    [<InlineData("BeiShiGaoZhong_11")>]
    [<InlineData("BeiShiGaoZhong_2")>]
    [<InlineData("BeiShiGaoZhong_3")>]
    [<InlineData("BeiShiGaoZhong_4")>]
    [<InlineData("BeiShiGaoZhong_5")>]
    [<InlineData("BeiShiGaoZhong_6")>]
    [<InlineData("BeiShiGaoZhong_7")>]
    [<InlineData("BeiShiGaoZhong_8")>]
    [<InlineData("BeiShiGaoZhong_9")>]
    //[<InlineData("CET4_1")>]
    //[<InlineData("CET4_2")>]
    //[<InlineData("CET4_3")>]
    //[<InlineData("CET4luan_1")>]
    //[<InlineData("CET4luan_2")>]
    //[<InlineData("CET6_1")>]
    //[<InlineData("CET6_2")>]
    //[<InlineData("CET6_3")>]
    //[<InlineData("CET6luan_1")>]
    [<InlineData("ChuZhong_2")>]
    [<InlineData("ChuZhong_3")>]
    [<InlineData("ChuZhongluan_2")>]
    //[<InlineData("GMAT_2")>]
    //[<InlineData("GMAT_3")>]
    //[<InlineData("GMATluan_2")>]
    //[<InlineData("GRE_2")>]
    //[<InlineData("GRE_3")>]
    [<InlineData("GaoZhong_2")>]
    [<InlineData("GaoZhong_3")>]
    [<InlineData("GaoZhongluan_2")>]
    //[<InlineData("IELTS_2")>]
    //[<InlineData("IELTS_3")>]
    //[<InlineData("IELTSluan_2")>]
    //[<InlineData("KaoYan_1")>]
    //[<InlineData("KaoYan_2")>]
    //[<InlineData("KaoYan_3")>]
    //[<InlineData("KaoYanluan_1")>]
    //[<InlineData("Level4_1")>]
    //[<InlineData("Level4_2")>]
    //[<InlineData("Level4luan_1")>]
    //[<InlineData("Level4luan_2")>]
    //[<InlineData("Level8_1")>]
    //[<InlineData("Level8_2")>]
    //[<InlineData("Level8luan_2")>]
    [<InlineData("PEPChuZhong7_1")>]
    [<InlineData("PEPChuZhong7_2")>]
    [<InlineData("PEPChuZhong8_1")>]
    [<InlineData("PEPChuZhong8_2")>]
    [<InlineData("PEPChuZhong9_1")>]
    [<InlineData("PEPGaoZhong_1")>]
    [<InlineData("PEPGaoZhong_10")>]
    [<InlineData("PEPGaoZhong_11")>]
    [<InlineData("PEPGaoZhong_2")>]
    [<InlineData("PEPGaoZhong_3")>]
    [<InlineData("PEPGaoZhong_4")>]
    [<InlineData("PEPGaoZhong_5")>]
    [<InlineData("PEPGaoZhong_6")>]
    [<InlineData("PEPGaoZhong_7")>]
    [<InlineData("PEPGaoZhong_8")>]
    [<InlineData("PEPGaoZhong_9")>]
    [<InlineData("PEPXiaoXue3_1")>]
    [<InlineData("PEPXiaoXue3_2")>]
    [<InlineData("PEPXiaoXue4_1")>]
    [<InlineData("PEPXiaoXue4_2")>]
    [<InlineData("PEPXiaoXue5_1")>]
    [<InlineData("PEPXiaoXue5_2")>]
    [<InlineData("PEPXiaoXue6_1")>]
    [<InlineData("PEPXiaoXue6_2")>]
    //[<InlineData("SAT_2")>]
    //[<InlineData("SAT_3")>]
    //[<InlineData("TOEFL_2")>]
    //[<InlineData("TOEFL_3")>]
    [<InlineData("WaiYanSheChuZhong_1")>]
    [<InlineData("WaiYanSheChuZhong_2")>]
    [<InlineData("WaiYanSheChuZhong_3")>]
    [<InlineData("WaiYanSheChuZhong_4")>]
    [<InlineData("WaiYanSheChuZhong_5")>]
    [<InlineData("WaiYanSheChuZhong_6")>]
    member _.``from json to tsv``(fileName: string) =
        let jsonfolder = @"D:\Application Data\崔安琪\英文单词书\pos"

        let jsonPath = Path.Combine(jsonfolder, fileName + ".json")
        let lines = JsonUtils.lineseq jsonPath

        let getline line =
            let json = JsonCompiler.compile line
            let word = json.["headWord"].stringText.Trim()

            let trans =
                json.["content"].["word"].["content"].["trans"].elements
                |> List.map (fun json ->
                    let tranCn = json.["tranCn"].stringText.Trim()

                    if json.hasProperty "pos" then
                        let pos = json.["pos"].stringText
                        $"{pos} {tranCn}"
                    else
                        tranCn
                )
                |> String.concat "<br>"

            $"{word}\t{trans}"

        let tgtfolder = @"D:\Application Data\崔安琪\英文单词书\tsv"
        // 确保目标目录存在
        Directory.CreateDirectory(tgtfolder) |> ignore
        let tsvPath = Path.Combine(tgtfolder, fileName + ".tsv")

        use writer = new StreamWriter(tsvPath)

        for line in lines do
            let newLine = getline line
            writer.WriteLine(newLine)

        output.WriteLine("ok!")

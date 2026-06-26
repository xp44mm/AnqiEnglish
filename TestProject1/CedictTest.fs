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

open FSharp.Idioms
open FSharp.Idioms.Literal
open Stroke.Scaffold
open Microsoft.EntityFrameworkCore
open System
open System.IO

type CedictTest(output: ITestOutputHelper) =
    [<Fact(Skip = "only once needed")>]
    member _.``过滤中文词典``() =
        let srcPath = @"D:\Application Data\崔安琪\中文词典\通用规范汉字表一级字表.txt"

        let h3500 =
            File.ReadAllText(srcPath, Encoding.UTF8).Split('\n').[1].ToCharArray()
            |> Set.ofArray

        let connectionString = @"Data Source=D:\Application Data\stroke.db"
        use db = new StrokeDbContext(connectionString)
        let tbl =
            db.cedicts.AsNoTracking()
            |> Seq.filter(fun row -> row.simplified |> Seq.forall(h3500.Contains))
            |> Seq.map(fun row -> row.simplified, row.pinyin)

        let content = [
            String.concat "\t" [ "simplified"; "pinyin" ]
            for s, p in tbl do
                String.concat "\t" [ s; p ]
        ]

        let path = @"D:\Application Data\崔安琪\中文词典\拼音词典.tsv"
        File.WriteAllLines(path, content, Encoding.UTF8)
        output.WriteLine path

        ()

    [<Fact(Skip = "only once needed")>]
    member _.``filter Comments``() =
        let inputPath = @"D:\Application Data\崔安琪\中文词典\cedict_ts.u8"
        let outputPath = inputPath.Split('.').[0] + ".tsv"
        use reader = new StreamReader(inputPath)
        use writer = new StreamWriter(outputPath)

        let pattern = @"^(\S+)\s+(\S+)\s*\[([^\]]*)\]\s*(.*)$"
        let regex = new Regex(pattern)

        let rec processLines () =
            match reader.ReadLine() with
            | null -> ()
            | line ->
                if line.TrimStart().StartsWith("#") then
                    ()
                else
                    let matchResult = regex.Match(line)
                    let newline =
                        if matchResult.Success then
                            [
                                matchResult.Groups.[1].Value.Trim()
                                matchResult.Groups.[2].Value.Trim()
                                matchResult.Groups.[3].Value.Trim()
                                matchResult.Groups.[4].Value.Trim()
                            ]
                            |> String.concat "\t"
                        else
                            failwith $"{line}"
                    writer.WriteLine(newline)
                processLines()
        writer.WriteLine(
            String.concat "\t" [
                "traditional"
                "simplified"
                "pinyin"
                "definition"
            ]
        )
        processLines()

        output.WriteLine outputPath

    [<Fact>]
    member _.``提取所有拼音``() =
        let srcPath = @"D:\Application Data\崔安琪\中文词典\拼音词典.tsv"
        let lines = File.ReadAllLines(srcPath,Encoding.UTF8).[1..]

        let pinyin =
            lines
            |> Array.collect(fun ln -> 
                (ln.Split [|'\t'|]).[1].Split(" ")
                |> Array.map(fun py -> py.ToLowerInvariant())
            )
            |> Set.ofArray
            |> Set.toList
        for py in pinyin do
            output.WriteLine(py)

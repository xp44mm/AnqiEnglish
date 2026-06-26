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
open FSharp.RfcJson

type StrokeTest(output: ITestOutputHelper) =

    [<Fact(Skip = "only once needed")>]
    member _.``通用规范汉字表一级字表``() =
        let srcPath = @"D:\Application Data\崔安琪\中文词典\通用规范汉字表一级字表.txt"

        let h3500 =
            File.ReadAllText(srcPath, Encoding.UTF8).Split('\n').[1].ToCharArray() |> Set.ofArray

        output.WriteLine(stringify h3500.Count)
        output.WriteLine(stringify h3500)

    [<Fact
        (Skip = "only once needed")
    >]
    member _.``从Pinyins数据库生成拼音文件（同音字）``() =
        let connectionString = @"Data Source=D:\Application Data\stroke.db"
        use db = new StrokeDbContext(connectionString)
        let chineseRegex = Regex("[\u4e00-\u9fff]")
        let tbl = db.Pinyins.AsNoTracking()
        let tbl =
            tbl
            |> Seq.map (fun row ->
                // 提取所有汉字
                let chineseChars =
                    chineseRegex.Matches(row.Characters)
                    |> Seq.cast<Match>
                    |> Seq.map (fun m -> m.Value)
                    |> String.concat ""

                row.Letter, chineseChars
            )

        let content = [
            "letter\tcharacters"
            for (l, cs) in tbl do
                $"{l}\t{cs}"
        ]

        let tgtPath = @"D:\Application Data\崔安琪\中文词典\pinyin2.tsv"
        File.WriteAllLines(tgtPath, content, Encoding.UTF8)
        output.WriteLine tgtPath



namespace AnqiEnglish

open Xunit


open FSharp.xUnit

open System
open System.IO
open System.Text
open System.Text.RegularExpressions

open System.Reactive
open System.Reactive.Concurrency
open System.Reactive.Linq
open System.Reactive.Threading.Tasks
open System.Threading.Tasks

open FSharp.Idioms
open FSharp.Idioms.Literal

type NewConceptEnglishTest(output: ITestOutputHelper) =

    let getInt (chars: char seq) =
        chars
        |> Seq.toArray
        |> String
        |> Int64.tryParse
        |> Option.map int
        |> Option.get

    [<Fact>]
    member _.``新文件名称``() =
        let mp =
            File.ReadAllLines(
                @"D:\Application Data\崔安琪\New Concept English 2\New Concept English Book 2.txt",
                Encoding.UTF8
            )
            |> Array.filter(String.IsNullOrWhiteSpace >> not)
            |> Array.map(fun ln ->
                let i =
                    ln
                    |> Seq.takeWhile(Char.IsAsciiDigit)
                    |> getInt
                i, ln
            )
            |> Map.ofArray
        output.WriteLine(stringify mp)

    [<Fact(Skip = "only once needed")>] // 
    member _.``将歌词模式转化为正常的文章模式``() =
        let sanitizeFileName (name: string) =
            let invalidChars = Path.GetInvalidFileNameChars() |> Set.ofArray
            // 替换非法字符
            let sanitized = 
                name.ToCharArray()
                |> Array.filter(invalidChars.Contains >> not)
                |> String
    
            // 处理其他可能的问题
            sanitized.Trim()  // 去掉首尾空格
                .Trim('.')    // 去掉首尾的点（某些系统不允许）
                .Trim()

        let mp =
            File.ReadAllLines(
                @"D:\Application Data\崔安琪\New Concept English 2\New Concept English Book 2.txt",
                Encoding.UTF8
            )
            |> Array.filter(String.IsNullOrWhiteSpace >> not)
            |> Array.map(fun ln ->
                let i =
                    ln
                    |> Seq.takeWhile(Char.IsAsciiDigit)
                    |> getInt
                i, ln
            )
            |> Map.ofArray

        let timeStamp = Regex(@"\[\d{2}:\d{2}\.\d{2}\]")
        let spaces = Regex(@"\s+")

        let convert text =
            timeStamp.Replace(text, "")
            |> fun t -> spaces.Replace(t, " ")
            |> fun t -> t.Trim()

        let srcDir = @"D:\业余学习\新概念英语\新概念英语LRC for MP3\New Concept English 2"
        let tgtDir = @"D:\Application Data\崔安琪\New Concept English 2"

        let srcFiles = Directory.GetFiles(srcDir, "*.lrc")

        // 确保目标目录存在
        Directory.CreateDirectory(tgtDir) |> ignore

        for srcFile in srcFiles do
            // "D:\业余学习\新概念英语\新概念英语LRC for MP3\New Concept English 2\NCE2004.lrc"
            let text = File.ReadAllText(srcFile, Encoding.UTF8)
            if not(String.IsNullOrWhiteSpace(text)) then
                let fname = Path.GetFileNameWithoutExtension(srcFile)
                let i =
                    fname |> Seq.skip 4 |> getInt

                let title = mp.[i]
                let newText = title + "\r\n" + convert text
                let tgtFile = Path.Combine(tgtDir, sanitizeFileName title + ".txt")
                File.WriteAllText(tgtFile, newText, Encoding.UTF8)
                output.WriteLine $"已转换：{fname}"
            else
                output.WriteLine $"跳过空文件：{Path.GetFileName(srcFile)}"

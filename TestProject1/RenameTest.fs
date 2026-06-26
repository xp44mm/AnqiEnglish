namespace AnqiEnglish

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

type RenameTest(output: ITestOutputHelper) =

    [<Fact>]
    member _.``获取名称映射``() =
        let srcPath = @"D:\Application Data\崔安琪\英文单词书\README1.md"

        let lines =
            File.ReadAllLines(srcPath)
            |> Array.skip 2
            |> Array.takeWhile(fun line -> line.Length > 0 && line.[0] = '|')
            |> Array.map(fun line ->
                let arr =
                    line.Trim('|').Split('|')
                    |> Array.map(fun s -> s.Trim())
                arr.[1], arr.[0]
            )

        output.WriteLine(stringify lines)

    [<Fact(Skip = "only once needed")>]
    member _.``复制文件``() =
        let mp =  Map  [|"CET4luan_1","四级真题核心词（图片记忆）";"CET6luan_1","六级真题核心词（图片记忆）";"KaoYanluan_1","考研必考词汇";"Level4luan_1","专四真题高频词";"Level8_1","专八真题高频词";"CET4luan_2","四级英语词汇";"CET6_2","六级英语词汇";"KaoYan_2","考研英语词汇";"Level4luan_2","专四核心词汇";"Level8luan_2","专八核心词汇";"CET4_3","新东方四级词汇";"CET6_3","新东方六级词汇";"KaoYan_3","新东方考研词汇";"CET4_1","四级真题核心词（正序版）";"CET6_1","六级真题核心词（正序版）";"KaoYan_1","考研必考词汇（正序版）";"Level4_1","专四真题高频词（正序版）";"CET4_2","四级英语词汇（正序版）";"Level4_2","专四核心词汇（正序版）";"Level8_2","专八核心词汇（正序版）";"IELTSluan_2","雅思词汇";"TOEFL_2","TOEFL 词汇";"GRE_2","GRE 词汇";"SAT_2","SAT 词汇";"GMATluan_2","GMAT 词汇";"IELTS_3","新东方雅思词汇";"TOEFL_3","新东方 TOEFL 词汇";"GRE_3","新东方 GRE 词汇";"SAT_3","新东方 SAT 词汇";"GMAT_3","新东方 GMAT 词汇";"IELTS_2","雅思词汇（正序版）";"GMAT_2","GMAT 词汇（正序版）";"ChuZhongluan_2","中考必备词汇";"GaoZhongluan_2","高考必备词汇（图片记忆）";"ChuZhong_3","新东方初中词汇";"GaoZhong_3","新东方高中词汇";"PEPXiaoXue3_1","人教版小学英语-三年级上册";"PEPXiaoXue3_2","人教版小学英语-三年级下册";"PEPXiaoXue4_1","人教版小学英语-四年级上册";"PEPXiaoXue4_2","人教版小学英语-四年级下册";"PEPXiaoXue5_1","人教版小学英语-五年级上册";"PEPXiaoXue5_2","人教版小学英语-五年级下册";"PEPXiaoXue6_1","人教版小学英语-六年级上册";"PEPXiaoXue6_2","人教版小学英语-六年级下册";"PEPChuZhong7_1","人教版初中英语-七年级上册";"PEPChuZhong7_2","人教版初中英语-七年级下册";"PEPChuZhong8_1","人教版初中英语-八年级上册";"PEPChuZhong8_2","人教版初中英语-八年级下册";"PEPChuZhong9_1","人教版初中英语-九年级全册";"WaiYanSheChuZhong_1","外研社版初中英语-七年级上册";"WaiYanSheChuZhong_2","外研社版初中英语-七年级下册";"WaiYanSheChuZhong_3","外研社版初中英语-八年级上册";"WaiYanSheChuZhong_4","外研社版初中英语-八年级下册";"WaiYanSheChuZhong_5","外研社版初中英语-九年级上册";"WaiYanSheChuZhong_6","外研社版初中英语-九年级下册";"PEPGaoZhong_1","人教版高中英语-必修 1";"PEPGaoZhong_2","人教版高中英语-必修 2";"PEPGaoZhong_3","人教版高中英语-必修 3";"PEPGaoZhong_4","人教版高中英语-必修 4";"PEPGaoZhong_5","人教版高中英语-必修 5";"PEPGaoZhong_6","人教版高中英语-选修 6";"PEPGaoZhong_7","人教版高中英语-选修 7";"PEPGaoZhong_8","人教版高中英语-选修 8";"PEPGaoZhong_9","人教版高中英语-选修 9";"PEPGaoZhong_10","人教版高中英语-选修 10";"PEPGaoZhong_11","人教版高中英语-选修 11";"ChuZhong_2","初中英语词汇（正序版）";"GaoZhong_2","高中英语词汇（正序版）";"BEC_2","商务英语词汇";"BEC_3","新东方 BEC 词汇";"BeiShiGaoZhong_1","北师大版高中必修一";"BeiShiGaoZhong_2","北师大版高中必修二";"BeiShiGaoZhong_3","北师大版高中必修三";"BeiShiGaoZhong_4","北师大版高中必修四";"BeiShiGaoZhong_5","北师大版高中必修五";"BeiShiGaoZhong_6","北师大版高中选修六";"BeiShiGaoZhong_7","北师大版高中选修七";"BeiShiGaoZhong_8","北师大版高中选修八";"BeiShiGaoZhong_9","北师大版高中选修九";"BeiShiGaoZhong_10","北师大版高中选修十";"BeiShiGaoZhong_11","北师大版高中选修十一"|]

        let root = @"D:\Application Data\崔安琪\英文单词书"
        let srcDir = Path.Combine(root, "tsv")
        let tgtDir = Path.Combine(root, "背单词")
    
        //// 确保目标目录存在
        //Directory.CreateDirectory(tgtDir) |> ignore

        let srcFiles = Directory.GetFiles(srcDir)
    
        for srcPath in srcFiles do
            let srcName = Path.GetFileNameWithoutExtension srcPath
            let tgtName = if Map.containsKey srcName mp then mp.[srcName] else srcName
            let tgtPath = Path.Combine(tgtDir, tgtName + ".tsv")
        
            // 复制文件（如果目标文件已存在，是否覆盖？）
            // 使用 File.Copy 的第三个参数来控制是否覆盖
            try
                File.Copy(srcPath, tgtPath, overwrite = true)
                output.WriteLine(sprintf "已复制: %s -> %s" (Path.GetFileName srcPath) tgtName)
            with
            | :? IOException as ex ->
                output.WriteLine(sprintf "复制失败: %s (错误: %s)" (Path.GetFileName srcPath) ex.Message)
            | ex ->
                output.WriteLine(sprintf "未知错误: %s" ex.Message)
    
        output.WriteLine(sprintf "\n完成！共处理 %d 个文件" srcFiles.Length)

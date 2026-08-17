module Articles.Hanzi

open System
open System.IO
open System.Text
open FSharp.Idioms
open PinyinParser

//全拼
let fulls =
    let path = @"D:\Application Data\崔安琪\中文词典\多音字带英语拼音无声调.tsv"
    let lines = File.ReadAllLines(path, Encoding.UTF8)
    let title = lines |> Array.head
    let rows = lines |> Array.tail

    rows
    |> Array.map(fun s ->
        let fields = s.Split [| '\t' |] |> Array.map(fun s -> s.Trim())
        let hanzi = fields.[0].Trim().[0]
        let pinyin =
            fields.[1].Split [| ' ' |]
            |> Array.map(fun s -> s.Trim())
            |> Set.ofSeq
        hanzi, pinyin
    )
    |> Map.ofArray

//简拼
let capitals =
    fulls
    |> Map.map(fun hz ps -> ps |> Set.map(fun py -> string py.[0]))

//双拼
let dbls =
    fulls
    |> Map.map(fun hz ps -> ps |> Set.map Pinyin.getDoublePinyin)

/// 双拼提示系统：用户输入声母时，显示该声母对应的所有可能韵母
let vowels =
    fulls
    |> Map.values
    |> Seq.concat
    |> Seq.map(fun full ->
        let dbl = Pinyin.getDoublePinyin full // 自然码双拼
        let i = dbl.[0]
        let f = dbl.[1]
        let sheng, vowel = Pinyin.divide full
        i, (f, vowel, full)
    )
    |> Seq.groupBy fst
    |> Map.ofSeq
    |> Map.map(fun i sq -> sq |> Seq.map snd |> Set.ofSeq)


namespace AnqiEnglish

open System
open System.IO
open System.Text
open System.Text.RegularExpressions
open Microsoft.Data.Sqlite

open Xunit


open FSharp.Idioms.Literal
open FSharp.xUnit
open System.Speech.Synthesis

type TranslationsTest(output: ITestOutputHelper) =

    [<Fact(Skip = "only once needed")>]
    member _.``生成 Translations``() =
        let folder = @"D:\Application Data\GitHub\xp44mm\AnqiEnglish\AnqiEnglish\"
        let fromPath = @"D:\Application Data\崔安琪\english-asc.txt"
        let voc = File.ReadAllLines(fromPath, Encoding.UTF8)

        let ecdict =
            let dbPath = @"D:\Application Data\ECDICT.db"
            use conn = new SqliteConnection($"Data Source={dbPath}")
            conn.Open()
            use cmd = new SqliteCommand("SELECT word, translation FROM ecdict;", conn)
            use rdr = cmd.ExecuteReader()

            Seq.initInfinite (fun _ ->
                if rdr.Read() then
                    Some(rdr.GetString(0), rdr.GetString(1))
                else
                    None)
            |> Seq.takeWhile Option.isSome
            |> Seq.choose id
            |> Map.ofSeq

        let translations =
            voc
            |> Array.map (fun word ->
                let ts =
                    if ecdict.ContainsKey word then
                        Regex.Split(ecdict.[word], @"(?i)<br */?>|\\r\\n|\\r|\\n")
                        |> String.concat "<br>"
                    else
                        ""

                word, ts)

        let content =
            translations
            |> Array.map (fun (w, t) -> sprintf "%s\t%s" w t)
            |> String.concat "\r\n"

        File.WriteAllText(Path.Combine(folder, "translations.tsv"), content)
        output.WriteLine("ok!")

    [<Fact(Skip = "only once needed")>]
    member _.``检查v2是否有重复``() =
        let folder = @"D:\Application Data\GitHub\xp44mm\AnqiEnglish\AnqiEnglish\"

        let translations =
            File.ReadAllLines(Path.Combine(folder, "translations_v2.tsv"), Encoding.UTF8)
            |> Array.map (fun line ->
                match line.Split [| '\t' |] with
                | [| w; t |] -> w, t
                | arr -> failwithf "%A" arr)
            |> Array.groupBy (fst)
            |> Array.filter (fun (k, arr) -> arr.Length > 1)
            |> Array.map fst

        output.WriteLine(stringify translations)
        Should.equal translations [||]

    [<Fact(
        //Skip = "only once needed"
        )>]
    member _.``检查本地可用语音``() =
        let synth = new SpeechSynthesizer()
        let voices = 
            synth.GetInstalledVoices()
            |> Seq.map(fun voice -> voice.VoiceInfo.Name)
            |> Array.ofSeq
            |> Array.sortBy id

        for voice in voices do
            output.WriteLine(voice)

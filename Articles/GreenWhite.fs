module Articles.GreenWhite

open System
open System.Diagnostics
open System.IO
open System.Text
open System.Windows
open System.Windows.Controls
open System.Windows.Media
open System.Windows.Documents

type FileLines = {
    fileName: string
    lines: (string)[]

} with

    static member load(fileName: string) = {
        fileName = fileName
        lines =
            File.ReadAllLines(fileName, Encoding.UTF8)
            |> Array.filter(String.IsNullOrWhiteSpace >> not)
            |> Array.map(fun ln -> ln.Trim())
    }

/// 显示带有换行格式的文本
let initialArticle (flowDoc: FlowDocument) (lines: string[]) =
    flowDoc.Blocks.Clear()
    for line in lines do
        let paragraph =
            Paragraph(
                Margin = Thickness(0.0, 2.0, 0.0, 12.0),
                TextAlignment = TextAlignment.Left

            )
        paragraph.Inlines.Add((Run(line)))
        flowDoc.Blocks.Add(paragraph)

/// 计算Run在段落中的字符偏移量（前面所有Run的总长度）
let getRunOffsetInParagraph (run: Run) (paragraph: Paragraph) =
    paragraph.Inlines
    |> Seq.cast<Inline>
    |> Seq.choose(fun inlineObj ->
        match inlineObj with
        | :? Run as run -> Some run
        | _ -> None
    )
    |> Seq.takeWhile(fun run1 -> not(Object.ReferenceEquals(run1, run)))
    |> Seq.sumBy(fun run -> run.Text.Length)

/// 根据字符索引c生成绿白段落
let createGreenWhiteParagraph (paragraph: Paragraph) (text: string) (charIndex: int) =
    let pastText = text.Substring(0, charIndex)
    let futureText = text.Substring(charIndex)

    paragraph.Inlines.Clear()
    paragraph.Inlines.Add(Run(Foreground = Brushes.Lime, Text = pastText))
    paragraph.Inlines.Add(Run(futureText))

let scrollToCurrent (richTextBox: RichTextBox) (paragraphIdx: int) (charIdx: int) =
    try
        let paragraph =
            richTextBox.Document.Blocks
            |> Seq.item paragraphIdx
            :?> Paragraph

        let targetPosition =
            if paragraph.Inlines.Count = 1 && charIdx = 0 then
                //全白
                paragraph.ContentStart
            elif paragraph.Inlines.Count = 1 && charIdx > 0 then
                //全绿
                paragraph.ContentEnd
            else
                //绿白
                let whiteRun = paragraph.Inlines |> Seq.item 1 :?> Run
                whiteRun.ContentStart

        // ok!
        let charRect = targetPosition.GetCharacterRect(LogicalDirection.Forward)
        //Debug.WriteLine($"charRect.Height:{charRect.Height}")
        //Debug.WriteLine($"richTextBox.ViewportHeight:{richTextBox.ViewportHeight}")

        if charRect.Bottom > richTextBox.ViewportHeight then

            let targetOffset = richTextBox.VerticalOffset + charRect.Height * 2.0
            let maxOffset =
                richTextBox.ExtentHeight
                - richTextBox.ViewportHeight
                |> max 0.0

            if targetOffset >= maxOffset then
                richTextBox.ScrollToEnd()
            else
                richTextBox.ScrollToVerticalOffset(targetOffset)
    with _ ->
        ()

module Articles.Essay

open System
open System.Diagnostics
open System.IO
open System.Text
open System.Windows
open System.Windows.Controls
open System.Windows.Documents
open System.Windows.Media

//let readContent fileName =
//    File.ReadAllText(fileName, Encoding.UTF8).ToCharArray()
//    |> Array.filter(fun c -> Hanzi.fulls.ContainsKey c)
//    |> String

///// 显示带有换行格式的文本
//let initialArticle (flowDoc: FlowDocument) (content: string) =
//    FSharp.ReactiveWpf.GreenWhite.initialArticle flowDoc content

//    //flowDoc.Blocks.Clear()
//    ////Margin = Thickness(0.0, 2.0, 0.0, 12.0),
//    //let paragraph = Paragraph(TextAlignment = TextAlignment.Left)
//    //paragraph.Inlines.Add((Run(content)))
//    //flowDoc.Blocks.Add(paragraph)

///// 根据字符索引c生成绿白段落
//let updateParagraph (paragraph: Paragraph) (text: string) (charIndex: int) =
//    FSharp.ReactiveWpf.GreenWhite.updateParagraph paragraph text charIndex
//    //let pastText = text.Substring(0, charIndex)
//    //let futureText = text.Substring(charIndex)

//    //paragraph.Inlines.Clear()
//    //paragraph.Inlines.Add(Run(Foreground = Brushes.Lime, Text = pastText))
//    //paragraph.Inlines.Add(Run(futureText))

///// 计算Run在段落中的字符偏移量（前面所有Run的总长度）
//let getRunOffsetInParagraph (paragraph: Paragraph) (run: Run) =
//    FSharp.ReactiveWpf.GreenWhite.getRunOffsetInParagraph paragraph run
//    //paragraph.Inlines
//    //|> Seq.cast<Inline>
//    //|> Seq.choose(fun inlineObj ->
//    //    match inlineObj with
//    //    | :? Run as run -> Some run
//    //    | _ -> None
//    //)
//    //|> Seq.takeWhile(fun u -> not(Object.ReferenceEquals(u, run)))
//    //|> Seq.sumBy(fun run -> run.Text.Length)

//let baseScrollToCurrent (richTextBox: RichTextBox) (targetPosition: TextPointer) =
//    FSharp.ReactiveWpf.GreenWhite.baseScrollToCurrent richTextBox targetPosition
////    let charRect = targetPosition.GetCharacterRect(LogicalDirection.Forward)

////    if charRect.Bottom > richTextBox.ViewportHeight then
////        let targetOffset =
////            richTextBox.VerticalOffset
////            + charRect.Height * 2.0
////        let maxOffset =
////            richTextBox.ExtentHeight
////            - richTextBox.ViewportHeight
////            |> max 0.0

////        if targetOffset >= maxOffset then
////            richTextBox.ScrollToEnd()
////        else
////            richTextBox.ScrollToVerticalOffset(targetOffset)

/////白绿交界处的位置
//let getPos (paragraph: Paragraph) (charIdx: int) =
//    FSharp.ReactiveWpf.GreenWhite.getPos
//    //if
//    //    paragraph.Inlines.Count = 1
//    //    && charIdx = 0
//    //then
//    //    paragraph.ContentStart
//    //elif
//    //    paragraph.Inlines.Count = 1
//    //    && charIdx > 0
//    //then
//    //    paragraph.ContentEnd
//    //else
//    //    let whiteRun = paragraph.Inlines |> Seq.item 1 :?> Run
//    //    whiteRun.ContentStart


//let scrollToCurrent (richTextBox: RichTextBox) (charIdx: int) =
//    try
//        let targetPosition =
//            let paragraph = richTextBox.Document.Blocks |> Seq.head :?> Paragraph
//            getPos paragraph charIdx
//        FSharp.ReactiveWpf.Essay.baseScrollToCurrent richTextBox targetPosition
//    with _ ->
//        ()

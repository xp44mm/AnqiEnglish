module AnqiEnglish.Essay

open System
open System.Diagnostics
open System.IO
open System.Text
open System.Windows
open System.Windows.Controls
open System.Windows.Documents
open System.Windows.Media

let readContent fileName =
    File.ReadAllLines(fileName, Encoding.UTF8)
    |> Array.filter(String.IsNullOrWhiteSpace >> not)
    |> Array.map(fun ln -> ln.Trim())
    |> String.concat " "

///// 显示带有换行格式的文本
//let initialArticle (flowDoc: FlowDocument) (content: string) =
//    flowDoc.Blocks.Clear()
//    //Margin = Thickness(0.0, 2.0, 0.0, 12.0), 
//    let paragraph =
//        Paragraph(TextAlignment = TextAlignment.Left)
//    paragraph.Inlines.Add((Run(content)))
//    flowDoc.Blocks.Add(paragraph)

///// 根据字符索引c生成绿白段落
//let updateParagraph (paragraph: Paragraph) (text: string) (charIndex: int) =
//    let pastText = text.Substring(0, charIndex)
//    let futureText = text.Substring(charIndex)

//    paragraph.Inlines.Clear()
//    paragraph.Inlines.Add(Run(Foreground = Brushes.Lime, Text = pastText))
//    paragraph.Inlines.Add(Run(futureText))

///// 计算Run在段落中的字符偏移量（前面所有Run的总长度）
//let getRunOffsetInParagraph (run: Run) (paragraph: Paragraph) =
//    paragraph.Inlines
//    |> Seq.cast<Inline>
//    |> Seq.choose(fun inlineObj ->
//        match inlineObj with
//        | :? Run as run -> Some run
//        | _ -> None
//    )
//    |> Seq.takeWhile(fun run1 -> not(Object.ReferenceEquals(run1, run)))
//    |> Seq.sumBy(fun run -> run.Text.Length)

////垂直滚动视口到白绿交界处
//let scrollToCurrent (richTextBox: RichTextBox) (charIdx: int) =
//    try
//        let paragraph = richTextBox.Document.Blocks |> Seq.head :?> Paragraph

//        let targetPosition =
//            if
//                paragraph.Inlines.Count = 1
//                && charIdx = 0
//            then
//                //全白
//                paragraph.ContentStart
//            elif
//                paragraph.Inlines.Count = 1
//                && charIdx > 0
//            then
//                //全绿
//                paragraph.ContentEnd
//            else
//                //绿白
//                let whiteRun = paragraph.Inlines |> Seq.item 1 :?> Run
//                whiteRun.ContentStart

//        // ok!
//        let charRect = targetPosition.GetCharacterRect(LogicalDirection.Forward)

//        if charRect.Bottom > richTextBox.ViewportHeight then
//            let targetOffset =
//                richTextBox.VerticalOffset
//                + charRect.Height * 2.0
//            let maxOffset =
//                richTextBox.ExtentHeight
//                - richTextBox.ViewportHeight
//                |> max 0.0

//            if targetOffset >= maxOffset then
//                richTextBox.ScrollToEnd()
//            else
//                richTextBox.ScrollToVerticalOffset(targetOffset)
//    with _ ->
//        ()

let ignoreShift c s =
    false
    || c = '<' && s = ","
    || c = '>' && s = "."
    || c = '?' && s = "/"
    || c = ':' && s = ";"
    || c = '\"' && s = "'"
    || c = '{' && s = "["
    || c = '}' && s = "]"
    || c = '|' && s = "\\"
    || c = '+' && s = "="
    || c = '_' && s = "-"
    || c = '~' && s = "`"
    || c = '!' && s = "1"
    || c = '@' && s = "2"
    || c = '#' && s = "3"
    || c = '$' && s = "4"
    || c = '%' && s = "5"
    || c = '^' && s = "6"
    || c = '&' && s = "7"
    || c = '*' && s = "8"
    || c = '(' && s = "9"
    || c = ')' && s = "0"

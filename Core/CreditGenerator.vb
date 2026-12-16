Imports System.Text

Public Enum CreditStyle
Description = 0 ' 概要欄用(見出し付き)
ProductPage = 1 ' 商品説明用
OneLine = 2 ' 1行用
End Enum

Public Class CreditResult
Public Property Text As String = ""
Public Property Included As New List(Of FontEntry)()
Public Property ExcludedNotRequired As New List(Of FontEntry)()
Public Property Warnings As New List(Of String)()
End Class

''' <summary>
''' クレジット文生成。ユーザーの記録が正であり、未確認フォントは
''' 「未確認」として警告に明示する(可否を断定しない)。
''' クレジット不要と記録されたフォントは本文から外し、除外一覧に残す。
''' </summary>
Public Module CreditGenerator

Public Function StyleLabel(style As CreditStyle) As String
Select Case style
Case CreditStyle.ProductPage: Return "商品説明用"
Case CreditStyle.OneLine: Return "1行用"
Case Else: Return "概要欄用"
End Select
End Function

''' <summary>1フォント分のクレジット行。指定文があれば置換して使う。</summary>
Public Function CreditLine(font As FontEntry) As String
If Not String.IsNullOrWhiteSpace(font.CreditTemplate) Then
Return font.CreditTemplate.Trim().
Replace("{フォント名}", font.DisplayName).
Replace("{作者名}", If(font.Author, "").Trim()).
Replace("{作者}", If(font.Author, "").Trim()).
Replace("{配布元URL}", If(font.DistributorUrl, "").Trim()).
Replace("{URL}", If(font.DistributorUrl, "").Trim()).
Replace("{ライセンス名}", If(font.LicenseName, "").Trim())
End If
Dim sb As New StringBuilder()
sb.Append(font.DisplayName)
If Not String.IsNullOrWhiteSpace(font.Author) Then
sb.Append(" (").Append(font.Author.Trim()).Append(")")
End If
If Not String.IsNullOrWhiteSpace(font.DistributorUrl) Then
sb.Append(" ").Append(font.DistributorUrl.Trim())
End If
Return sb.ToString()
End Function

Public Function Generate(fonts As IEnumerable(Of FontEntry),
style As CreditStyle,
Optional workTitle As String = "") As CreditResult
Dim result As New CreditResult()
Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
For Each f In If(fonts, Enumerable.Empty(Of FontEntry)())
If f Is Nothing Then Continue For
Dim key = If(String.IsNullOrEmpty(f.Id), f.DisplayName, f.Id)
If Not seen.Add(key) Then Continue For
If f.Credit = CreditStatus.NotRequired Then
result.ExcludedNotRequired.Add(f)
Else
result.Included.Add(f)
End If
If f.HasUnconfirmed Then
result.Warnings.Add(
$"「{f.DisplayName}」は利用条件が未確認です。配布元で確認してから使ってください。")
End If
If f.CommercialUse = PermissionStatus.Denied Then
result.Warnings.Add(
$"「{f.DisplayName}」は商用利用不可と記録されています。")
End If
Next

result.Included = result.Included.
OrderBy(Function(f) f.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList()

Dim sb As New StringBuilder()
Select Case style
Case CreditStyle.OneLine
If result.Included.Count = 0 Then
sb.Append("使用フォント: なし(クレジット表記が必要なフォントはありません)")
Else
sb.Append("使用フォント: ")
sb.Append(String.Join(" / ",
result.Included.Select(Function(f) CreditLine(f))))
End If
Case CreditStyle.ProductPage
sb.AppendLine("■ 使用フォント")
If Not String.IsNullOrWhiteSpace(workTitle) Then
sb.AppendLine($"対象: {workTitle.Trim()}")
End If
AppendLines(sb, result)
Case Else
sb.AppendLine("")
If Not String.IsNullOrWhiteSpace(workTitle) Then
sb.AppendLine(workTitle.Trim())
End If
AppendLines(sb, result)
End Select
result.Text = sb.ToString().TrimEnd()
Return result
End Function

Private Sub AppendLines(sb As StringBuilder, result As CreditResult)
If result.Included.Count = 0 Then
sb.AppendLine("(クレジット表記が必要なフォントはありません)")
Return
End If
For Each f In result.Included
sb.Append("- ").AppendLine(CreditLine(f))
Next
End Sub
End Module

''' <summary>媒体別クレジット文の出力先。</summary>
Public Enum CreditMedia
VideoDescription = 0 ' 動画説明欄
GameCredit = 1 ' ゲームのクレジット画面
DoujinColophon = 2 ' 同人誌奥付
WebMarkdown = 3 ' Web掲載(Markdown)
WebHtml = 4 ' Web掲載(HTML)
XPost = 5 ' X投稿(1行・文字数警告付き)
End Enum

Public Module CreditMediaGenerator

Public Function MediaLabel(media As CreditMedia) As String
Select Case media
Case CreditMedia.GameCredit: Return "ゲームクレジット画面用"
Case CreditMedia.DoujinColophon: Return "同人誌奥付用"
Case CreditMedia.WebMarkdown: Return "Web掲載用(Markdown)"
Case CreditMedia.WebHtml: Return "Web掲載用(HTML)"
Case CreditMedia.XPost: Return "X投稿用(1行)"
Case Else: Return "動画説明欄用"
End Select
End Function

Public Function AllMedia() As List(Of CreditMedia)
Return New List(Of CreditMedia) From {
CreditMedia.VideoDescription, CreditMedia.GameCredit,
CreditMedia.DoujinColophon, CreditMedia.WebMarkdown,
CreditMedia.WebHtml, CreditMedia.XPost}
End Function

''' <summary>
''' 媒体別テンプレートでクレジット文を生成する。クレジット不要と
''' 記録されたフォントは本文から外し、未確認は警告に明示する。
''' 指定クレジット文の {フォント名} {作者名} {作者} {配布元URL}
''' {URL} {ライセンス名} 置換は CreditGenerator.CreditLine が行う。
''' </summary>
Public Function GenerateForMedia(fonts As IEnumerable(Of FontEntry),
media As CreditMedia,
Optional workTitle As String = "") As CreditResult
Dim base = CreditGenerator.Generate(fonts, CreditStyle.Description, workTitle)
Dim result As New CreditResult With {
.Included = base.Included,
.ExcludedNotRequired = base.ExcludedNotRequired,
.Warnings = New List(Of String)(base.Warnings)}
Dim sb As New StringBuilder()
Select Case media
Case CreditMedia.VideoDescription
sb.AppendLine("")
If Not String.IsNullOrWhiteSpace(workTitle) Then
sb.AppendLine(workTitle.Trim())
End If
AppendPlainLines(sb, result, "- ")
Case CreditMedia.GameCredit
sb.AppendLine("Fonts")
For Each f In result.Included
sb.AppendLine(f.DisplayName)
If Not String.IsNullOrWhiteSpace(f.Author) Then
sb.AppendLine($" by {f.Author.Trim()}")
End If
If Not String.IsNullOrWhiteSpace(f.LicenseName) Then
sb.AppendLine($" License: {f.LicenseName.Trim()}")
End If
Next
If result.Included.Count = 0 Then
sb.AppendLine("(クレジット表記が必要なフォントはありません)")
End If
Case CreditMedia.DoujinColophon
sb.AppendLine("使用フォント")
For Each f In result.Included
Dim line = f.DisplayName
If Not String.IsNullOrWhiteSpace(f.Author) Then
line &= $"({f.Author.Trim()})"
End If
sb.AppendLine(line)
Next
If result.Included.Count = 0 Then
sb.AppendLine("(クレジット表記が必要なフォントはありません)")
End If
Case CreditMedia.WebMarkdown
sb.AppendLine("## 使用フォント")
sb.AppendLine()
For Each f In result.Included
If Not String.IsNullOrWhiteSpace(f.CreditTemplate) Then
sb.AppendLine($"- {CreditGenerator.CreditLine(f)}")
ElseIf FontEntry.IsHttpUrl(f.DistributorUrl) Then
Dim author = If(String.IsNullOrWhiteSpace(f.Author), "",
$" ({f.Author.Trim()})")
sb.AppendLine($"- [{f.DisplayName}]({f.DistributorUrl.Trim()}){author}")
Else
sb.AppendLine($"- {CreditGenerator.CreditLine(f)}")
End If
Next
If result.Included.Count = 0 Then
sb.AppendLine("(クレジット表記が必要なフォントはありません)")
End If
Case CreditMedia.WebHtml
sb.AppendLine("<section class=""font-credits"">")
sb.AppendLine(" <h2>使用フォント</h2>")
sb.AppendLine(" <ul>")
For Each f In result.Included
Dim name = HtmlEscape(f.DisplayName)
Dim author = If(String.IsNullOrWhiteSpace(f.Author), "",
$" ({HtmlEscape(f.Author.Trim())})")
If Not String.IsNullOrWhiteSpace(f.CreditTemplate) Then
sb.AppendLine($" <li>{HtmlEscape(CreditGenerator.CreditLine(f))}</li>")
ElseIf FontEntry.IsHttpUrl(f.DistributorUrl) Then
sb.AppendLine($" <li><a href=""{HtmlEscape(f.DistributorUrl.Trim())}"">{name}</a>{author}</li>")
Else
sb.AppendLine($" <li>{name}{author}</li>")
End If
Next
sb.AppendLine(" </ul>")
sb.AppendLine("</section>")
Case CreditMedia.XPost
If result.Included.Count = 0 Then
sb.Append("使用フォント: なし")
Else
sb.Append("使用フォント: ")
sb.Append(String.Join(" / ",
result.Included.Select(Function(f) CreditGenerator.CreditLine(f))))
End If
If sb.Length > 280 Then
result.Warnings.Add(
$"X投稿用クレジット文が{sb.Length}文字あります(目安280文字を超えています)。短縮を検討してください。")
End If
End Select
result.Text = sb.ToString().TrimEnd()
Return result
End Function

Private Sub AppendPlainLines(sb As StringBuilder, result As CreditResult, prefix As String)
If result.Included.Count = 0 Then
sb.AppendLine("(クレジット表記が必要なフォントはありません)")
Return
End If
For Each f In result.Included
sb.Append(prefix).AppendLine(CreditGenerator.CreditLine(f))
Next
End Sub

Public Function HtmlEscape(text As String) As String
Return If(text, "").Replace("&", "&amp;").Replace("<", "&lt;").
Replace(">", "&gt;").Replace("""", "&quot;")
End Function
End Module

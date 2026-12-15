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
Replace("{作者}", If(font.Author, "").Trim()).
Replace("{URL}", If(font.DistributorUrl, "").Trim())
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

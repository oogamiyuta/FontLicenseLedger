Imports System.Text

''' <summary>
''' 台帳のCSV/JSON入出力。CSVはExcelで開けるよう呼び出し側でBOM付き
''' UTF-8で保存する。読み込みは未登録分だけを追加し、既存の条件記録を
''' 上書きしない(条件記録の正はユーザーの台帳)。
''' </summary>
Public Module LedgerExport

    Public ReadOnly CsvHeaders As String() = {
        "フォント名", "フルネーム", "ファイル名", "取得元", "作者/配布者",
        "配布元URL", "ライセンス名", "取得日", "条件確認日",
        "商用利用", "同人販売", "動画・配信", "ゲーム組込", "ロゴ利用",
        "クレジット", "再配布", "改変", "フォント埋め込み",
        "クレジット表記名", "指定クレジット文",
        "証跡ファイルパス", "証跡メモ", "メモ", "状態"}

    Public Function ExportCsv(data As LedgerData) As String
        Dim sb As New StringBuilder()
        sb.AppendLine(String.Join(",", CsvHeaders.Select(Function(h) CsvEscape(h))))
        For Each f In data.Fonts.OrderBy(Function(x) x.DisplayName,
                                         StringComparer.CurrentCultureIgnoreCase)
            Dim cells = {
                f.DisplayName, f.FullName, f.FileName, f.SourceKind, f.Author,
                f.DistributorUrl, f.LicenseName, f.AcquiredDate, f.CheckedDate,
                StatusLabels.PermissionLabel(f.CommercialUse),
                StatusLabels.PermissionLabel(f.DoujinSaleUse),
                StatusLabels.PermissionLabel(f.VideoUse),
                StatusLabels.PermissionLabel(f.GameEmbedUse),
                StatusLabels.PermissionLabel(f.LogoUse),
                StatusLabels.CreditLabel(f.Credit),
                StatusLabels.PermissionLabel(f.Redistribution),
                StatusLabels.PermissionLabel(f.Modification),
                StatusLabels.PermissionLabel(f.EmbeddingUse),
                f.CreditName, f.CreditTemplate,
                f.EvidenceFilePath, f.EvidenceNote, f.Notes, f.ReviewStateLabel}
            sb.AppendLine(String.Join(",", cells.Select(Function(c) CsvEscape(If(c, "")))))
        Next
        Return sb.ToString()
    End Function

    Public Function CsvEscape(text As String) As String
        Dim value = If(text, "")
        If value.Contains(",") OrElse value.Contains("""") OrElse
           value.Contains(vbLf) OrElse value.Contains(vbCr) Then
            Return """" & value.Replace("""", """""") & """"
        End If
        Return value
    End Function

    ''' <summary>CSV(引用符・改行入りセル対応)を行×列に分解する。</summary>
    Public Function ParseCsv(text As String) As List(Of List(Of String))
        Dim rows As New List(Of List(Of String))()
        If String.IsNullOrEmpty(text) Then Return rows
        Dim row As New List(Of String)()
        Dim cell As New StringBuilder()
        Dim inQuotes = False
        Dim i = 0
        Dim source = text.TrimStart(ChrW(&HFEFF))
        While i < source.Length
            Dim ch = source(i)
            If inQuotes Then
                If ch = """"c Then
                    If i + 1 < source.Length AndAlso source(i + 1) = """"c Then
                        cell.Append(""""c) : i += 2 : Continue While
                    End If
                    inQuotes = False : i += 1 : Continue While
                End If
                cell.Append(ch) : i += 1 : Continue While
            End If
            Select Case ch
                Case """"c
                    inQuotes = True : i += 1
                Case ","c
                    row.Add(cell.ToString()) : cell.Clear() : i += 1
                Case ChrW(13), ChrW(10)
                    row.Add(cell.ToString()) : cell.Clear()
                    rows.Add(row) : row = New List(Of String)()
                    If ch = ChrW(13) AndAlso i + 1 < source.Length AndAlso
                       source(i + 1) = ChrW(10) Then i += 1
                    i += 1
                Case Else
                    cell.Append(ch) : i += 1
            End Select
        End While
        If cell.Length > 0 OrElse row.Count > 0 Then
            row.Add(cell.ToString())
            rows.Add(row)
        End If
        Return rows.Where(Function(r) r.Any(Function(c) c.Trim() <> "")).ToList()
    End Function

    ''' <summary>
    ''' 本ソフトが書き出したCSV(見出し行あり)からフォント行を取り込む。
    ''' 見出し名で列を対応付けるため、列順が変わっても読める。
    ''' </summary>
    Public Function ImportCsvFonts(csvText As String) As List(Of FontEntry)
        Dim rows = ParseCsv(csvText)
        Dim result As New List(Of FontEntry)()
        If rows.Count < 2 Then Return result
        Dim header = rows(0)
        Dim indexOf = Function(name As String) header.FindIndex(
            Function(h) String.Equals(h.Trim(), name, StringComparison.Ordinal))
        Dim getCell = Function(row As List(Of String), name As String) As String
                          Dim idx = indexOf(name)
                          If idx < 0 OrElse idx >= row.Count Then Return ""
                          Return row(idx).Trim()
                      End Function
        For r = 1 To rows.Count - 1
            Dim row = rows(r)
            Dim family = getCell(row, "フォント名")
            If family = "" Then Continue For
            Dim entry As New FontEntry With {
                .FamilyName = family,
                .FullName = getCell(row, "フルネーム"),
                .FileName = getCell(row, "ファイル名"),
                .SourceKind = If(getCell(row, "取得元") = "", "CSV読み込み", getCell(row, "取得元")),
                .Author = getCell(row, "作者/配布者"),
                .DistributorUrl = getCell(row, "配布元URL"),
                .LicenseName = getCell(row, "ライセンス名"),
                .AcquiredDate = getCell(row, "取得日"),
                .CheckedDate = getCell(row, "条件確認日"),
                .CommercialUse = StatusLabels.ParsePermission(getCell(row, "商用利用")),
                .DoujinSaleUse = StatusLabels.ParsePermission(getCell(row, "同人販売")),
                .VideoUse = StatusLabels.ParsePermission(getCell(row, "動画・配信")),
                .GameEmbedUse = StatusLabels.ParsePermission(getCell(row, "ゲーム組込")),
                .LogoUse = StatusLabels.ParsePermission(getCell(row, "ロゴ利用")),
                .Credit = StatusLabels.ParseCredit(getCell(row, "クレジット")),
                .Redistribution = StatusLabels.ParsePermission(getCell(row, "再配布")),
                .Modification = StatusLabels.ParsePermission(getCell(row, "改変")),
                .EmbeddingUse = StatusLabels.ParsePermission(getCell(row, "フォント埋め込み")),
                .CreditName = getCell(row, "クレジット表記名"),
                .CreditTemplate = getCell(row, "指定クレジット文"),
                .EvidenceFilePath = getCell(row, "証跡ファイルパス"),
                .EvidenceNote = getCell(row, "証跡メモ"),
                .Notes = getCell(row, "メモ"),
                .UpdatedAt = LedgerStore.NowStamp()}
            result.Add(entry)
        Next
        Return result
    End Function

    ''' <summary>
    ''' 読み込んだフォント候補のうち未登録分だけを台帳へ追加する。
    ''' 既存行の条件記録は上書きしない。戻り値は(追加, 重複で見送り)。
    ''' </summary>
    Public Function AddMissingFonts(data As LedgerData,
                                    candidates As IEnumerable(Of FontEntry)) As Tuple(Of Integer, Integer)
        Dim added = 0
        Dim skipped = 0
        For Each candidate In If(candidates, Enumerable.Empty(Of FontEntry)())
            If candidate Is Nothing Then Continue For
            If data.Fonts.Any(Function(f) FontScanner.IsSameFont(f, candidate)) Then
                skipped += 1
            Else
                data.Fonts.Add(candidate)
                added += 1
            End If
        Next
        Return Tuple.Create(added, skipped)
    End Function
End Module

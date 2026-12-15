Imports System.IO
Imports System.Text

''' <summary>
''' 自動検証(無料版)。条件記録と未確認警告、クレジット生成、
''' 台帳JSON往復、フォント内メタデータ読み取り(合成TTF)、
''' フォルダ走査と重複取り込み、異常入力を確認し、架空サンプルを生成する。
''' </summary>
Public Module SelfTestRunner

    Private _passed As Integer
    Private _failed As Integer
    Private ReadOnly _log As New StringBuilder()

    Public Function Run(outputDir As String) As Integer
        _passed = 0
        _failed = 0
        _log.Clear()
        Directory.CreateDirectory(outputDir)

        TestStatusLabels()
        TestWarnings()
        TestCredit()
        TestLedgerRoundTrip(outputDir)
        TestMetadata()
        TestScanner(outputDir)
        TestEditionGates()
        TestSamples(outputDir)

        Dim summary = $"selftest: {_passed} passed, {_failed} failed"
        _log.AppendLine(summary)
        Console.WriteLine(_log.ToString())
        File.WriteAllText(Path.Combine(outputDir, "selftest-report.txt"),
                          _log.ToString(), New UTF8Encoding(False))
        Return If(_failed = 0, 0, 1)
    End Function

    Private Sub Check(name As String, condition As Boolean, Optional detail As String = "")
        If condition Then
            _passed += 1
            _log.AppendLine($"PASS {name}")
        Else
            _failed += 1
            _log.AppendLine($"FAIL {name} {detail}")
        End If
    End Sub

    Private Sub CheckEqual(name As String, expected As String, actual As String)
        Check(name, String.Equals(expected, actual, StringComparison.Ordinal),
              $"(expected=[{expected}] actual=[{actual}])")
    End Sub

    Private Sub TestStatusLabels()
        CheckEqual("label 商用可", "可", StatusLabels.PermissionLabel(PermissionStatus.Allowed))
        CheckEqual("label 商用不可", "不可", StatusLabels.PermissionLabel(PermissionStatus.Denied))
        CheckEqual("label 未確認", "未確認", StatusLabels.PermissionLabel(PermissionStatus.Unconfirmed))
        CheckEqual("label クレジット必要", "必要", StatusLabels.CreditLabel(CreditStatus.Required))
        CheckEqual("label クレジット不要", "不要", StatusLabels.CreditLabel(CreditStatus.NotRequired))
        Check("parse 可", StatusLabels.ParsePermission("可") = PermissionStatus.Allowed)
        Check("parse 不明は未確認", StatusLabels.ParsePermission("たぶん可") = PermissionStatus.Unconfirmed)
        Check("parse 空は未確認", StatusLabels.ParseCredit("") = CreditStatus.Unconfirmed)
        Check("date 正常", FontEntry.IsValidDate("2026-12-15"))
        Check("date 不正月", Not FontEntry.IsValidDate("2026-13-01"))
        Check("date 形式違い", Not FontEntry.IsValidDate("2026/12/15"))
        Check("url https", FontEntry.IsHttpUrl("https://example.invalid/fonts"))
        Check("url ftpは不可", Not FontEntry.IsHttpUrl("ftp://example.invalid"))
        Check("url 空は不可", Not FontEntry.IsHttpUrl(""))
    End Sub

    Private Sub TestWarnings()
        Dim sample = SampleData.CreateSampleLedger()
        Dim confirmed = sample.Fonts(0)
        Check("warning 記録済みは未確認でない", Not confirmed.HasUnconfirmed)
        Check("warning 記録済みは警告0件", confirmed.Warnings().Count = 0,
              $"({String.Join(",", confirmed.Warnings())})")
        Dim unconfirmed = sample.Fonts(2)
        Check("warning 未確認フォントは警告対象", unconfirmed.HasUnconfirmed)
        Check("warning 未確認の警告が複数", unconfirmed.Warnings().Count >= 5,
              $"({unconfirmed.Warnings().Count})")
        Dim partialEntry As New FontEntry With {
            .FamilyName = "一部だけ記録(架空)", .CheckedDate = "2026-12-01",
            .CommercialUse = PermissionStatus.Allowed,
            .DistributorUrl = "https://example.invalid/x"}
        Check("warning 一部未確認でも警告対象", partialEntry.HasUnconfirmed)
        Check("warning 商用記録済みは商用警告なし",
              Not partialEntry.Warnings().Any(Function(w) w.Contains("商用")))
        Check("work 未確認件数", sample.UnconfirmedCountOfWork(sample.Works(1)) = 1)
        Check("work 記録済み作品は未確認0件", sample.UnconfirmedCountOfWork(sample.Works(0)) = 0)
        Check("work 存在しないIDは無視",
              sample.FontsOfWork(New WorkEntry With {
                  .FontIds = New List(Of String) From {"no-such-id"}}).Count = 0)
    End Sub

    Private Sub TestCredit()
        Dim sample = SampleData.CreateSampleLedger()
        Dim workFonts = sample.FontsOfWork(sample.Works(0))
        Dim result = CreditGenerator.Generate(workFonts, CreditStyle.Description, sample.Works(0).Title)
        Check("credit 必要フォントだけ含む", result.Included.Count = 1 AndAlso
              result.Included(0).Id = "sample-font-a")
        Check("credit 不要フォントは除外一覧へ", result.ExcludedNotRequired.Count = 1)
        Check("credit 本文にフォント名とURL",
              result.Text.Contains("星屑ゴシック(架空)") AndAlso
              result.Text.Contains("https://example.invalid/fonts/hoshikuzu"))
        Check("credit 本文に不要フォントを含めない",
              Not result.Text.Contains("月明かり明朝"))
        Check("credit 記録済みだけなら警告なし", result.Warnings.Count = 0)

        Dim withUnconfirmed = CreditGenerator.Generate(
            sample.FontsOfWork(sample.Works(1)), CreditStyle.ProductPage)
        Check("credit 未確認は警告に出る",
              withUnconfirmed.Warnings.Any(Function(w) w.Contains("未確認")))
        Check("credit 未確認も本文には含める(断定しない)",
              withUnconfirmed.Text.Contains("未確認フォント(架空)"))

        Dim oneLine = CreditGenerator.Generate(workFonts, CreditStyle.OneLine)
        Check("credit 1行用は改行なし", Not oneLine.Text.Contains(vbLf))
        Check("credit 1行用は使用フォント見出し", oneLine.Text.StartsWith("使用フォント: "))

        Dim empty = CreditGenerator.Generate(New List(Of FontEntry)(), CreditStyle.Description)
        Check("credit 空でも生成できる", empty.Included.Count = 0 AndAlso
              empty.Text.Contains("ありません"))

        Dim duplicated = CreditGenerator.Generate(
            {sample.Fonts(0), sample.Fonts(0)}, CreditStyle.Description)
        Check("credit 重複は1件にまとめる", duplicated.Included.Count = 1)

        Dim templated = sample.Fonts(0).CloneEntry()
        templated.CreditTemplate = "フォント: {フォント名} / {作者} / {URL}"
        CheckEqual("credit 指定文の置換",
                   "フォント: 星屑ゴシック(架空) / 架空工房 / https://example.invalid/fonts/hoshikuzu",
                   CreditGenerator.CreditLine(templated))

        Dim denied = sample.Fonts(0).CloneEntry()
        denied.CommercialUse = PermissionStatus.Denied
        Dim deniedResult = CreditGenerator.Generate({denied}, CreditStyle.Description)
        Check("credit 商用不可記録は警告",
              deniedResult.Warnings.Any(Function(w) w.Contains("商用利用不可")))
    End Sub

    Private Sub TestLedgerRoundTrip(outputDir As String)
        Dim sample = SampleData.CreateSampleLedger()
        Dim path = IO.Path.Combine(outputDir, "roundtrip-ledger.json")
        LedgerStore.SaveLedger(path, sample)
        Dim loaded = LedgerStore.LoadLedger(path)
        Check("ledger フォント件数往復", loaded.Fonts.Count = 3)
        Check("ledger 作品件数往復", loaded.Works.Count = 2)
        CheckEqual("ledger 条件往復", "可",
                   StatusLabels.PermissionLabel(loaded.Fonts(0).CommercialUse))
        Check("ledger 紐付け往復", loaded.Works(0).FontIds.Contains("sample-font-a"))
        Check("ledger 存在しないファイルは空台帳",
              LedgerStore.LoadLedger(IO.Path.Combine(outputDir, "no-such.json")).Fonts.Count = 0)
        Dim brokenPath = IO.Path.Combine(outputDir, "broken-ledger.json")
        File.WriteAllText(brokenPath, "{壊れたJSON", New UTF8Encoding(False))
        Check("ledger 壊れたJSONは空台帳", LedgerStore.LoadLedger(brokenPath).Fonts.Count = 0)
        LedgerStore.SaveLedger(brokenPath, sample)
        Check("ledger 壊れた既存は退避される",
              Directory.GetFiles(outputDir, "broken-ledger.json.broken-*").Length >= 1)
        Check("ledger 空文字はNothing", LedgerStore.DeserializeLedger("") Is Nothing)
        Dim noIds = LedgerStore.DeserializeLedger(
            "{""Version"":1,""Fonts"":[{""FamilyName"":""IDなし(架空)""}],""Works"":[{""Title"":""作品(架空)""}]}")
        Check("ledger IDなしには採番", noIds IsNot Nothing AndAlso
              noIds.Fonts(0).Id <> "" AndAlso noIds.Works(0).FontIds IsNot Nothing)
    End Sub

    ''' <summary>nameテーブルだけを持つ合成TTFを作る(実在フォントではない)。</summary>
    Private Function BuildSyntheticTtf() As Byte()
        Dim records As New List(Of Tuple(Of Integer, String)) From {
            Tuple.Create(0, "Copyright (c) 2026 Fictional Works"),
            Tuple.Create(1, "Fictional Gothic"),
            Tuple.Create(2, "Regular"),
            Tuple.Create(4, "Fictional Gothic Regular"),
            Tuple.Create(5, "Version 1.000"),
            Tuple.Create(9, "Fictional Designer"),
            Tuple.Create(13, "Fictional license text for testing."),
            Tuple.Create(14, "https://example.invalid/license")}
        Dim storage As New List(Of Byte)()
        Dim recordBytes As New List(Of Byte)()
        For Each record In records
            Dim textBytes = Encoding.BigEndianUnicode.GetBytes(record.Item2)
            Dim offset = storage.Count
            storage.AddRange(textBytes)
            recordBytes.AddRange(U16(3))          ' platform Windows
            recordBytes.AddRange(U16(1))          ' encoding Unicode BMP
            recordBytes.AddRange(U16(&H409))      ' language en-US
            recordBytes.AddRange(U16(record.Item1))
            recordBytes.AddRange(U16(textBytes.Length))
            recordBytes.AddRange(U16(offset))
        Next
        Dim nameTable As New List(Of Byte)()
        nameTable.AddRange(U16(0))
        nameTable.AddRange(U16(records.Count))
        nameTable.AddRange(U16(6 + recordBytes.Count))
        nameTable.AddRange(recordBytes)
        nameTable.AddRange(storage)

        Dim data As New List(Of Byte)()
        data.AddRange(Encoding.ASCII.GetBytes("OTTO")) ' sfnt version
        data.AddRange(U16(1))                          ' numTables
        data.AddRange(U16(0)) : data.AddRange(U16(0)) : data.AddRange(U16(0))
        Dim nameOffset = 12 + 16
        data.AddRange(Encoding.ASCII.GetBytes("name"))
        data.AddRange(U32(0))
        data.AddRange(U32(nameOffset))
        data.AddRange(U32(nameTable.Count))
        data.AddRange(nameTable)
        Return data.ToArray()
    End Function

    Private Function U16(value As Integer) As Byte()
        Return {CByte((value >> 8) And &HFF), CByte(value And &HFF)}
    End Function

    Private Function U32(value As Integer) As Byte()
        Return {CByte((value >> 24) And &HFF), CByte((value >> 16) And &HFF),
                CByte((value >> 8) And &HFF), CByte(value And &HFF)}
    End Function

    Private Sub TestMetadata()
        Dim meta = FontMetadataReader.Parse(BuildSyntheticTtf())
        Check("meta 合成TTFが読める", meta.HasAny)
        CheckEqual("meta ファミリー名", "Fictional Gothic", meta.FamilyName)
        CheckEqual("meta フルネーム", "Fictional Gothic Regular", meta.FullName)
        CheckEqual("meta ライセンスURL", "https://example.invalid/license", meta.LicenseUrl)
        Check("meta 著作権表示", meta.Copyright.Contains("Fictional"))
        Check("meta 空データは空結果", Not FontMetadataReader.Parse(New Byte() {}).HasAny)
        Check("meta 壊れたデータは空結果",
              Not FontMetadataReader.Parse(Encoding.ASCII.GetBytes("not a font file at all")).HasAny)
        Check("meta Nothingは空結果", Not FontMetadataReader.Parse(Nothing).HasAny)
        Check("meta 存在しないファイルは空結果",
              Not FontMetadataReader.ReadFile("no-such-font-file.ttf").HasAny)
    End Sub

    Private Sub TestScanner(outputDir As String)
        Check("scan ttf判定", FontScanner.IsFontFile("a.ttf"))
        Check("scan OTF判定(大文字)", FontScanner.IsFontFile("a.OTF"))
        Check("scan txtは対象外", Not FontScanner.IsFontFile("a.txt"))
        Check("scan 空は対象外", Not FontScanner.IsFontFile(""))

        Dim folder = IO.Path.Combine(outputDir, "scan-sample")
        Directory.CreateDirectory(IO.Path.Combine(folder, "sub"))
        File.WriteAllBytes(IO.Path.Combine(folder, "fictional.ttf"), BuildSyntheticTtf())
        File.WriteAllBytes(IO.Path.Combine(folder, "sub", "fictional2.otf"), BuildSyntheticTtf())
        File.WriteAllText(IO.Path.Combine(folder, "memo.txt"), "not a font")
        Dim recursive = FontScanner.ScanFolder(folder, recursive:=True)
        Check("scan 再帰で2件", recursive.Count = 2, $"({recursive.Count})")
        Check("scan 非再帰で1件", FontScanner.ScanFolder(folder, recursive:=False).Count = 1)
        Check("scan 存在しないフォルダは0件",
              FontScanner.ScanFolder(IO.Path.Combine(folder, "nope"), True).Count = 0)

        Dim entry = FontScanner.EntryFromFile(IO.Path.Combine(folder, "fictional.ttf"))
        CheckEqual("scan メタデータから名前", "Fictional Gothic", entry.FamilyName)
        Check("scan 取り込み直後は未確認", entry.HasUnconfirmed)
        CheckEqual("scan 取得元はファイル", "ファイル", entry.SourceKind)

        Dim data As New LedgerData()
        Dim addedFirst = FontScanner.MergeCandidates(data, {entry})
        Dim addedSecond = FontScanner.MergeCandidates(
            data, {FontScanner.EntryFromFile(IO.Path.Combine(folder, "fictional.ttf"))})
        Check("scan 初回取り込みは1件追加", addedFirst = 1)
        Check("scan 重複取り込みは0件追加", addedSecond = 0 AndAlso data.Fonts.Count = 1)

        Dim installed = FontScanner.InstalledFamilyNames()
        Check("scan インストール済み一覧が取得できる", installed.Count > 0,
              $"({installed.Count})")
        Check("scan インストール済み行は未確認",
              FontScanner.EntryFromInstalled("架空フォント").HasUnconfirmed)
    End Sub

    Private Sub TestEditionGates()
        Check("edition 無料版である", Not EditionGate.IsPro AndAlso
              EditionGate.Current = Edition.Free)
        Check("edition 条件記録は可", EditionGate.CanRecordConditions)
        Check("edition クレジット生成は可", EditionGate.CanGenerateCredit)
        Check("edition 一括クレジットは有料版のみ", Not EditionGate.CanBulkWorkCredit)
        Check("edition リマインドは有料版のみ", Not EditionGate.CanReminder)
        Check("edition 同期は有料版のみ", Not EditionGate.CanSyncExportImport)
        Check("edition レポートは有料版のみ", Not EditionGate.CanUnconfirmedReport)
    End Sub

    Private Sub TestSamples(outputDir As String)
        Dim sample = SampleData.CreateSampleLedger()
        File.WriteAllText(IO.Path.Combine(outputDir, "sample-ledger.json"),
                          LedgerStore.SerializeLedger(sample), New UTF8Encoding(False))
        Dim credit = CreditGenerator.Generate(
            sample.FontsOfWork(sample.Works(0)), CreditStyle.Description, sample.Works(0).Title)
        File.WriteAllText(IO.Path.Combine(outputDir, "sample-credit.txt"),
                          credit.Text, New UTF8Encoding(False))
        Check("sample 台帳JSONを生成", File.Exists(IO.Path.Combine(outputDir, "sample-ledger.json")))
        Check("sample クレジット文を生成", credit.Text.Contains("星屑ゴシック(架空)"))
        Check("sample 架空であることが明示されている",
              credit.Text.Contains("(架空)"))
    End Sub
End Module

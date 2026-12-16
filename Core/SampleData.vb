''' <summary>
''' 架空のサンプルデータ。実在フォントの利用条件を断定する内容は含めない。
''' 条件値は「自分で確認して記録する例」として架空フォントに付けたもの。
''' </summary>
Public Module SampleData

    Public Function CreateSampleLedger() As LedgerData
        Dim data As New LedgerData()
        Dim a As New FontEntry With {
            .Id = "sample-font-a",
            .FamilyName = "星屑ゴシック(架空)",
            .FullName = "星屑ゴシック Regular(架空)",
            .FileName = "hoshikuzu-gothic.ttf",
            .SourceKind = "ファイル",
            .Author = "架空工房",
            .DistributorUrl = "https://example.invalid/fonts/hoshikuzu",
            .CheckedDate = "2026-12-01",
            .CommercialUse = PermissionStatus.Allowed,
            .Credit = CreditStatus.Required,
            .Redistribution = PermissionStatus.Denied,
            .Modification = PermissionStatus.Conditional,
            .DoujinSaleUse = PermissionStatus.Allowed,
            .VideoUse = PermissionStatus.Allowed,
            .GameEmbedUse = PermissionStatus.Conditional,
            .LogoUse = PermissionStatus.Denied,
            .EmbeddingUse = PermissionStatus.Conditional,
            .LicenseName = "架空ライセンスA",
            .AcquiredDate = "2026-12-01",
            .EvidenceFilePath = "evidence/hoshikuzu-license.txt",
            .EvidenceNote = "架空サンプル。取得時点の規約文を保存した例です。",
            .CreditName = "星屑ゴシック(架空)",
            .Notes = "架空サンプル。条件は配布元で確認して記録する例です。",
            .UpdatedAt = "2026-12-01 10:00:00"}
        Dim b As New FontEntry With {
            .Id = "sample-font-b",
            .FamilyName = "月明かり明朝(架空)",
            .FullName = "月明かり明朝(架空)",
            .FileName = "tsukiakari-mincho.otf",
            .SourceKind = "ファイル",
            .Author = "架空堂",
            .DistributorUrl = "https://example.invalid/fonts/tsukiakari",
            .CheckedDate = "2026-11-15",
            .CommercialUse = PermissionStatus.Conditional,
            .Credit = CreditStatus.NotRequired,
            .Redistribution = PermissionStatus.Denied,
            .Modification = PermissionStatus.Denied,
            .DoujinSaleUse = PermissionStatus.Allowed,
            .VideoUse = PermissionStatus.Allowed,
            .GameEmbedUse = PermissionStatus.Denied,
            .LogoUse = PermissionStatus.Allowed,
            .EmbeddingUse = PermissionStatus.Denied,
            .LicenseName = "架空ライセンスB",
            .AcquiredDate = "2026-11-15",
            .EvidenceFilePath = "evidence/tsukiakari-license.txt",
            .EvidenceNote = "架空サンプル。取得時点の規約文を保存した例です。",
            .Notes = "架空サンプル。クレジット不要と記録した例です。",
            .UpdatedAt = "2026-11-15 10:00:00"}
        Dim c As New FontEntry With {
            .Id = "sample-font-c",
            .FamilyName = "未確認フォント(架空)",
            .SourceKind = "インストール済み",
            .Notes = "架空サンプル。条件未確認のため警告表示になります。",
            .UpdatedAt = "2026-12-10 10:00:00"}
        data.Fonts.AddRange({a, b, c})
        data.Works.Add(New WorkEntry With {
            .Id = "sample-work-1",
            .Title = "架空サムネイル 2026-12-01",
            .Kind = "サムネイル",
            .FontIds = New List(Of String) From {"sample-font-a", "sample-font-b"},
            .Notes = "架空サンプル作品です。",
            .UpdatedAt = "2026-12-01 11:00:00"})
        data.Works.Add(New WorkEntry With {
            .Id = "sample-work-2",
            .Title = "架空BOOTH商品ページ",
            .Kind = "BOOTH商品",
            .FontIds = New List(Of String) From {"sample-font-a", "sample-font-c"},
            .Notes = "未確認フォントを含む架空サンプルです。",
            .UpdatedAt = "2026-12-10 11:00:00"})
        Return data
    End Function
End Module

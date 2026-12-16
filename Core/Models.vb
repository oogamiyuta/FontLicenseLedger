Imports System.Globalization

''' <summary>
''' 利用条件の記録値。判定はユーザーが配布元で確認して記録した内容が正であり、
''' 本ソフトはフォント内メタデータなどから可否を自動で断定しない。
''' </summary>
Public Enum PermissionStatus
    Unconfirmed = 0   ' 未確認
    Allowed = 1       ' 可
    Denied = 2        ' 不可
    Conditional = 3   ' 条件付き
End Enum

Public Enum CreditStatus
    Unconfirmed = 0   ' 未確認
    Required = 1      ' 必要
    NotRequired = 2   ' 不要
    Conditional = 3   ' 条件付き
End Enum

Public Module StatusLabels
    Public Function PermissionLabel(status As PermissionStatus) As String
        Select Case status
            Case PermissionStatus.Allowed : Return "可"
            Case PermissionStatus.Denied : Return "不可"
            Case PermissionStatus.Conditional : Return "条件付き"
            Case Else : Return "未確認"
        End Select
    End Function

    Public Function CreditLabel(status As CreditStatus) As String
        Select Case status
            Case CreditStatus.Required : Return "必要"
            Case CreditStatus.NotRequired : Return "不要"
            Case CreditStatus.Conditional : Return "条件付き"
            Case Else : Return "未確認"
        End Select
    End Function

    Public Function ParsePermission(text As String) As PermissionStatus
        Select Case If(text, "").Trim()
            Case "可" : Return PermissionStatus.Allowed
            Case "不可" : Return PermissionStatus.Denied
            Case "条件付き" : Return PermissionStatus.Conditional
            Case Else : Return PermissionStatus.Unconfirmed
        End Select
    End Function

    ''' <summary>○×△表示(可=○、不可=×、条件付き=△、未確認=?)。</summary>
    Public Function PermissionSymbol(status As PermissionStatus) As String
        Select Case status
            Case PermissionStatus.Allowed : Return "○"
            Case PermissionStatus.Denied : Return "×"
            Case PermissionStatus.Conditional : Return "△"
            Case Else : Return "?"
        End Select
    End Function

    Public Function ParseCredit(text As String) As CreditStatus
        Select Case If(text, "").Trim()
            Case "必要" : Return CreditStatus.Required
            Case "不要" : Return CreditStatus.NotRequired
            Case "条件付き" : Return CreditStatus.Conditional
            Case Else : Return CreditStatus.Unconfirmed
        End Select
    End Function
End Module

''' <summary>フォント1件分の台帳記録。</summary>
Public Class FontEntry
    Public Property Id As String = Guid.NewGuid().ToString("N")
    Public Property FamilyName As String = ""
    Public Property FullName As String = ""
    Public Property FileName As String = ""
    Public Property FilePath As String = ""
    ''' <summary>取得元: インストール済み / ファイル / 手動登録</summary>
    Public Property SourceKind As String = "手動登録"
    Public Property Author As String = ""
    Public Property DistributorUrl As String = ""
    ''' <summary>条件を確認した日(yyyy-MM-dd)。空欄は未確認扱い。</summary>
    Public Property CheckedDate As String = ""
    Public Property CommercialUse As PermissionStatus = PermissionStatus.Unconfirmed
    Public Property Credit As CreditStatus = CreditStatus.Unconfirmed
    Public Property Redistribution As PermissionStatus = PermissionStatus.Unconfirmed
    Public Property Modification As PermissionStatus = PermissionStatus.Unconfirmed
    ' --- 用途別可否(いずれもユーザーが配布元で確認して記録する) ---
    ''' <summary>同人販売での利用可否。</summary>
    Public Property DoujinSaleUse As PermissionStatus = PermissionStatus.Unconfirmed
    ''' <summary>動画・配信での利用可否。</summary>
    Public Property VideoUse As PermissionStatus = PermissionStatus.Unconfirmed
    ''' <summary>ゲームへの組み込み可否。</summary>
    Public Property GameEmbedUse As PermissionStatus = PermissionStatus.Unconfirmed
    ''' <summary>ロゴへの利用可否。</summary>
    Public Property LogoUse As PermissionStatus = PermissionStatus.Unconfirmed
    ''' <summary>フォント埋め込み(文書・アプリ等)可否。</summary>
    Public Property EmbeddingUse As PermissionStatus = PermissionStatus.Unconfirmed
    ''' <summary>ライセンス名(ユーザーの記録。クレジット文の{ライセンス名}置換に使う)。</summary>
    Public Property LicenseName As String = ""
    ''' <summary>フォントを取得した日(yyyy-MM-dd)。</summary>
    Public Property AcquiredDate As String = ""
    ''' <summary>ライセンス証跡ファイルの保存先パス(規約文の保存先など)。</summary>
    Public Property EvidenceFilePath As String = ""
    ''' <summary>証跡メモ(確認した規約の版・保存方法など)。</summary>
    Public Property EvidenceNote As String = ""

    ''' <summary>クレジットに書く表記名。空欄ならFamilyNameを使う。</summary>
    Public Property CreditName As String = ""
    ''' <summary>指定クレジット文。{フォント名} {作者} {URL} を置換する。空欄なら既定書式。</summary>
    Public Property CreditTemplate As String = ""
    Public Property Notes As String = ""
    ' --- フォント内メタデータ(表示のみ。条件判定には使わない) ---
    Public Property MetadataCopyright As String = ""
    Public Property MetadataLicense As String = ""
    Public Property MetadataLicenseUrl As String = ""
    Public Property MetadataVersion As String = ""
    Public Property MetadataDesigner As String = ""
    Public Property UpdatedAt As String = ""

    Public ReadOnly Property DisplayName As String
        Get
            If Not String.IsNullOrWhiteSpace(CreditName) Then Return CreditName.Trim()
            If Not String.IsNullOrWhiteSpace(FamilyName) Then Return FamilyName.Trim()
            If Not String.IsNullOrWhiteSpace(FullName) Then Return FullName.Trim()
            If Not String.IsNullOrWhiteSpace(FileName) Then Return FileName.Trim()
            Return "(名称未入力)"
        End Get
    End Property

    ''' <summary>条件が1つでも未確認、または確認日が空なら未確認として警告対象。</summary>
    Public ReadOnly Property HasUnconfirmed As Boolean
        Get
            Return CommercialUse = PermissionStatus.Unconfirmed OrElse
                   Credit = CreditStatus.Unconfirmed OrElse
                   Redistribution = PermissionStatus.Unconfirmed OrElse
                   Modification = PermissionStatus.Unconfirmed OrElse
                   DoujinSaleUse = PermissionStatus.Unconfirmed OrElse
                   VideoUse = PermissionStatus.Unconfirmed OrElse
                   GameEmbedUse = PermissionStatus.Unconfirmed OrElse
                   LogoUse = PermissionStatus.Unconfirmed OrElse
                   EmbeddingUse = PermissionStatus.Unconfirmed OrElse
                   String.IsNullOrWhiteSpace(CheckedDate)
        End Get
    End Property

    ''' <summary>用途別可否の一覧(表示名と値)。</summary>
    Public Function UsagePermissions() As List(Of KeyValuePair(Of String, PermissionStatus))
        Return New List(Of KeyValuePair(Of String, PermissionStatus)) From {
            New KeyValuePair(Of String, PermissionStatus)("商用利用", CommercialUse),
            New KeyValuePair(Of String, PermissionStatus)("同人販売", DoujinSaleUse),
            New KeyValuePair(Of String, PermissionStatus)("動画・配信", VideoUse),
            New KeyValuePair(Of String, PermissionStatus)("ゲーム組込", GameEmbedUse),
            New KeyValuePair(Of String, PermissionStatus)("ロゴ利用", LogoUse),
            New KeyValuePair(Of String, PermissionStatus)("再配布", Redistribution),
            New KeyValuePair(Of String, PermissionStatus)("改変", Modification),
            New KeyValuePair(Of String, PermissionStatus)("フォント埋め込み", EmbeddingUse)}
    End Function

    ''' <summary>条件付き(要連絡・要確認)が1つでもあるか。</summary>
    Public ReadOnly Property HasConditional As Boolean
        Get
            Return Credit = CreditStatus.Conditional OrElse
                   UsagePermissions().Any(Function(u) u.Value = PermissionStatus.Conditional)
        End Get
    End Property

    ''' <summary>要確認・未入力(未確認項目または証跡未記録)として絞り込み対象か。</summary>
    Public ReadOnly Property NeedsReview As Boolean
        Get
            Return HasUnconfirmed OrElse
                   String.IsNullOrWhiteSpace(DistributorUrl) OrElse
                   String.IsNullOrWhiteSpace(EvidenceFilePath)
        End Get
    End Property

    ''' <summary>一覧表示用の状態(要確認・未入力 / 要連絡(条件付き) / クレジット必須 / 記録済み)。</summary>
    Public ReadOnly Property ReviewStateLabel As String
        Get
            If NeedsReview Then Return "⚠ 要確認・未入力"
            If HasConditional Then Return "△ 要連絡(条件付き)"
            If Credit = CreditStatus.Required Then Return "クレジット必須"
            Return "記録済み"
        End Get
    End Property

    ''' <summary>
    ''' 作品種別に応じた用途の警告。記録が不可・未確認・条件付きの用途を挙げる。
    ''' 可否そのものはユーザーの記録が正であり、ここでは突き合わせだけを行う。
    ''' </summary>
    Public Function UsageWarningsFor(workKind As String) As List(Of String)
        Dim relevant As New List(Of String)()
        Select Case If(workKind, "").Trim()
            Case "動画" : relevant.AddRange({"動画・配信", "商用利用"})
            Case "BOOTH商品" : relevant.AddRange({"商用利用", "同人販売"})
            Case "サムネイル", "告知画像" : relevant.AddRange({"動画・配信", "商用利用"})
            Case Else : relevant.Add("商用利用")
        End Select
        Dim result As New List(Of String)()
        For Each usage In UsagePermissions()
            If Not relevant.Contains(usage.Key) Then Continue For
            Select Case usage.Value
                Case PermissionStatus.Denied
                    result.Add($"「{DisplayName}」は{usage.Key}が不可と記録されています")
                Case PermissionStatus.Unconfirmed
                    result.Add($"「{DisplayName}」は{usage.Key}が未確認です(要確認・未入力)")
                Case PermissionStatus.Conditional
                    result.Add($"「{DisplayName}」は{usage.Key}が条件付きです(条件と要連絡の要否を確認してください)")
            End Select
        Next
        Return result
    End Function

    Public Function Warnings() As List(Of String)
        Dim result As New List(Of String)()
        If String.IsNullOrWhiteSpace(FamilyName) AndAlso String.IsNullOrWhiteSpace(FullName) Then
            result.Add("フォント名が未入力です")
        End If
        If String.IsNullOrWhiteSpace(CheckedDate) Then
            result.Add("条件確認日が未入力です")
        ElseIf Not IsValidDate(CheckedDate) Then
            result.Add("条件確認日の形式が不正です(yyyy-MM-dd)")
        End If
        If CommercialUse = PermissionStatus.Unconfirmed Then result.Add("商用利用が未確認です")
        If Credit = CreditStatus.Unconfirmed Then result.Add("クレジット要否が未確認です")
        If Redistribution = PermissionStatus.Unconfirmed Then result.Add("再配布可否が未確認です")
        If Modification = PermissionStatus.Unconfirmed Then result.Add("改変可否が未確認です")
        If DoujinSaleUse = PermissionStatus.Unconfirmed Then result.Add("同人販売可否が未確認です(要確認・未入力)")
        If VideoUse = PermissionStatus.Unconfirmed Then result.Add("動画・配信可否が未確認です(要確認・未入力)")
        If GameEmbedUse = PermissionStatus.Unconfirmed Then result.Add("ゲーム組込可否が未確認です(要確認・未入力)")
        If LogoUse = PermissionStatus.Unconfirmed Then result.Add("ロゴ利用可否が未確認です(要確認・未入力)")
        If EmbeddingUse = PermissionStatus.Unconfirmed Then result.Add("フォント埋め込み可否が未確認です(要確認・未入力)")
        If Not String.IsNullOrWhiteSpace(AcquiredDate) AndAlso Not IsValidDate(AcquiredDate) Then
            result.Add("取得日の形式が不正です(yyyy-MM-dd)")
        End If
        If String.IsNullOrWhiteSpace(EvidenceFilePath) Then
            result.Add("ライセンス証跡の保存先が未入力です(要確認・未入力)")
        End If
        If String.IsNullOrWhiteSpace(DistributorUrl) Then
            result.Add("配布元URLが未入力です")
        ElseIf Not IsHttpUrl(DistributorUrl) Then
            result.Add("配布元URLの形式を確認してください")
        End If
        Return result
    End Function

    Public Shared Function IsValidDate(text As String) As Boolean
        Dim d As DateTime
        Return DateTime.TryParseExact(If(text, "").Trim(), "yyyy-MM-dd",
                                      CultureInfo.InvariantCulture,
                                      DateTimeStyles.None, d)
    End Function

    Public Shared Function IsHttpUrl(text As String) As Boolean
        Dim uri As Uri = Nothing
        Return Uri.TryCreate(If(text, "").Trim(), UriKind.Absolute, uri) AndAlso
               (uri.Scheme = Uri.UriSchemeHttp OrElse uri.Scheme = Uri.UriSchemeHttps)
    End Function

    Public Function CloneEntry() As FontEntry
        Return DirectCast(MemberwiseClone(), FontEntry)
    End Function
End Class

''' <summary>使用作品(サムネ・告知画像・BOOTH商品など)と使用フォントの紐付け。</summary>
Public Class WorkEntry
    Public Property Id As String = Guid.NewGuid().ToString("N")
    Public Property Title As String = ""
    ''' <summary>種別: サムネイル / 告知画像 / BOOTH商品 / 動画 / その他</summary>
    Public Property Kind As String = "その他"
    Public Property FontIds As New List(Of String)()
    Public Property Notes As String = ""
    Public Property UpdatedAt As String = ""

    Public Function CloneEntry() As WorkEntry
        Dim copy = DirectCast(MemberwiseClone(), WorkEntry)
        copy.FontIds = New List(Of String)(If(FontIds, New List(Of String)()))
        Return copy
    End Function
End Class

''' <summary>台帳全体。無料版/有料版で共通の保存形式。</summary>
Public Class LedgerData
    Public Property Version As Integer = 1
    Public Property Fonts As New List(Of FontEntry)()
    Public Property Works As New List(Of WorkEntry)()

    Public Function FindFont(id As String) As FontEntry
        If String.IsNullOrEmpty(id) Then Return Nothing
        Return Fonts.FirstOrDefault(Function(f) f.Id = id)
    End Function

    Public Function FontsOfWork(work As WorkEntry) As List(Of FontEntry)
        Dim result As New List(Of FontEntry)()
        If work Is Nothing OrElse work.FontIds Is Nothing Then Return result
        For Each id In work.FontIds
            Dim f = FindFont(id)
            If f IsNot Nothing AndAlso Not result.Contains(f) Then result.Add(f)
        Next
        Return result
    End Function

    ''' <summary>作品に紐付いた未確認フォントの件数(存在しないIDは数えない)。</summary>
    Public Function UnconfirmedCountOfWork(work As WorkEntry) As Integer
        Return FontsOfWork(work).Where(Function(f) f.HasUnconfirmed).Count()
    End Function
End Class

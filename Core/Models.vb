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
                   String.IsNullOrWhiteSpace(CheckedDate)
        End Get
    End Property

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

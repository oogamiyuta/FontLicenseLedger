Imports System.IO

''' <summary>
''' インストール済みフォントと手元フォントファイルの一覧化。
''' 一覧化しただけでは条件は未確認のまま(自動で可否を断定しない)。
''' </summary>
Public Module FontScanner

    Public ReadOnly FontExtensions As String() = {".ttf", ".otf", ".ttc", ".woff", ".woff2"}

    Public Function IsFontFile(path As String) As Boolean
        If String.IsNullOrWhiteSpace(path) Then Return False
        Dim ext = IO.Path.GetExtension(path).ToLowerInvariant()
        Return FontExtensions.Contains(ext)
    End Function

    ''' <summary>PCにインストール済みのフォントファミリー名一覧(重複なし、名前順)。</summary>
    Public Function InstalledFamilyNames() As List(Of String)
        Dim names As New SortedSet(Of String)(StringComparer.CurrentCultureIgnoreCase)
        Try
            For Each family In System.Drawing.FontFamily.Families
                If Not String.IsNullOrWhiteSpace(family.Name) Then names.Add(family.Name)
            Next
        Catch
            ' 取得できない環境では空を返す
        End Try
        Return names.ToList()
    End Function

    Public Function EntryFromInstalled(familyName As String) As FontEntry
        Return New FontEntry With {
            .FamilyName = If(familyName, "").Trim(),
            .SourceKind = "インストール済み",
            .UpdatedAt = LedgerStore.NowStamp()}
    End Function

    ''' <summary>フォントファイル1件から台帳行を作る(メタデータは表示用に取り込む)。</summary>
    Public Function EntryFromFile(path As String) As FontEntry
        Dim meta = FontMetadataReader.ReadFile(path)
        Dim entry As New FontEntry With {
            .FamilyName = If(String.IsNullOrWhiteSpace(meta.FamilyName),
                             IO.Path.GetFileNameWithoutExtension(path), meta.FamilyName),
            .FullName = meta.FullName,
            .FileName = IO.Path.GetFileName(path),
            .FilePath = path,
            .SourceKind = "ファイル",
            .Author = If(String.IsNullOrWhiteSpace(meta.Designer),
                         meta.Manufacturer, meta.Designer),
            .MetadataCopyright = meta.Copyright,
            .MetadataLicense = meta.License,
            .MetadataLicenseUrl = meta.LicenseUrl,
            .MetadataVersion = meta.Version,
            .MetadataDesigner = meta.Designer,
            .UpdatedAt = LedgerStore.NowStamp()}
        Return entry
    End Function

    ''' <summary>フォルダ内のフォントファイルを列挙する(サブフォルダ含む任意)。</summary>
    Public Function ScanFolder(folder As String, recursive As Boolean) As List(Of String)
        Dim result As New List(Of String)()
        If String.IsNullOrWhiteSpace(folder) OrElse Not Directory.Exists(folder) Then Return result
        Dim optionValue = If(recursive, SearchOption.AllDirectories, SearchOption.TopDirectoryOnly)
        Try
            For Each path In Directory.EnumerateFiles(folder, "*.*", optionValue)
                If IsFontFile(path) Then result.Add(path)
            Next
        Catch
            ' 読めないフォルダは途中までの結果を返す
        End Try
        result.Sort(StringComparer.CurrentCultureIgnoreCase)
        Return result
    End Function

    ''' <summary>
    ''' 既存台帳へ候補を取り込む。同じファミリー名+ファイル名(または同じ
    ''' ファイルパス)は重複として飛ばし、既存の条件記録は上書きしない。
    ''' 戻り値は追加件数。
    ''' </summary>
    Public Function MergeCandidates(data As LedgerData,
                                    candidates As IEnumerable(Of FontEntry)) As Integer
        Dim added = 0
        For Each candidate In If(candidates, Enumerable.Empty(Of FontEntry)())
            If candidate Is Nothing Then Continue For
            Dim duplicate = data.Fonts.Any(Function(f) IsSameFont(f, candidate))
            If duplicate Then Continue For
            data.Fonts.Add(candidate)
            added += 1
        Next
        Return added
    End Function

    Public Function IsSameFont(a As FontEntry, b As FontEntry) As Boolean
        If Not String.IsNullOrWhiteSpace(a.FilePath) AndAlso
           Not String.IsNullOrWhiteSpace(b.FilePath) AndAlso
           String.Equals(a.FilePath, b.FilePath, StringComparison.OrdinalIgnoreCase) Then
            Return True
        End If
        Return String.Equals(If(a.FamilyName, "").Trim(), If(b.FamilyName, "").Trim(),
                             StringComparison.OrdinalIgnoreCase) AndAlso
               String.Equals(If(a.FileName, "").Trim(), If(b.FileName, "").Trim(),
                             StringComparison.OrdinalIgnoreCase) AndAlso
               Not String.IsNullOrWhiteSpace(a.FamilyName)
    End Function
End Module

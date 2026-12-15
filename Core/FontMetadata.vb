Imports System.IO
Imports System.Text

''' <summary>
''' フォントファイル(TTF/OTF/TTC)の name テーブル読み取り。
''' 表示専用であり、利用条件の可否判定には使わない。
''' 条件はユーザーが配布元で確認して台帳へ記録した内容が正。
''' </summary>
Public Class FontMetadata
    Public Property FamilyName As String = ""
    Public Property Subfamily As String = ""
    Public Property FullName As String = ""
    Public Property Version As String = ""
    Public Property Copyright As String = ""
    Public Property Designer As String = ""
    Public Property Manufacturer As String = ""
    Public Property License As String = ""
    Public Property LicenseUrl As String = ""
    Public Property HasAny As Boolean = False
End Class

Public Module FontMetadataReader

    ''' <summary>ファイルからメタデータを読む。読めない場合は空の結果を返す(例外は投げない)。</summary>
    Public Function ReadFile(path As String) As FontMetadata
        Try
            If Not File.Exists(path) Then Return New FontMetadata()
            Return Parse(File.ReadAllBytes(path))
        Catch
            Return New FontMetadata()
        End Try
    End Function

    Public Function Parse(data As Byte()) As FontMetadata
        Dim result As New FontMetadata()
        Try
            If data Is Nothing OrElse data.Length < 12 Then Return result
            Dim baseOffset = 0
            ' TTC: 先頭フォントのオフセットを読む
            If Encoding.ASCII.GetString(data, 0, 4) = "ttcf" Then
                If data.Length < 16 Then Return result
                baseOffset = CInt(ReadU32(data, 12))
                If baseOffset < 0 OrElse baseOffset + 12 > data.Length Then Return result
            End If
            Dim numTables = ReadU16(data, baseOffset + 4)
            Dim nameOffset = -1
            Dim nameLength = 0
            For i = 0 To numTables - 1
                Dim rec = baseOffset + 12 + i * 16
                If rec + 16 > data.Length Then Exit For
                Dim tag = Encoding.ASCII.GetString(data, rec, 4)
                If tag = "name" Then
                    nameOffset = CInt(ReadU32(data, rec + 8))
                    nameLength = CInt(ReadU32(data, rec + 12))
                    Exit For
                End If
            Next
            If nameOffset < 0 OrElse nameOffset + 6 > data.Length Then Return result
            Dim count = ReadU16(data, nameOffset + 2)
            Dim storage = nameOffset + ReadU16(data, nameOffset + 4)
            ' nameIDごとに優先度(Windows Unicode > Mac)の高いものを採用する
            Dim best As New Dictionary(Of Integer, Tuple(Of Integer, String))()
            For i = 0 To count - 1
                Dim rec = nameOffset + 6 + i * 12
                If rec + 12 > data.Length Then Exit For
                Dim platformId = ReadU16(data, rec)
                Dim encodingId = ReadU16(data, rec + 2)
                Dim languageId = ReadU16(data, rec + 4)
                Dim nameId = ReadU16(data, rec + 6)
                Dim length = ReadU16(data, rec + 8)
                Dim offset = ReadU16(data, rec + 10)
                Dim start = storage + offset
                If length = 0 OrElse start < 0 OrElse start + length > data.Length Then Continue For
                If nameLength > 0 AndAlso start + length > nameOffset + nameLength Then Continue For
                Dim text As String = Nothing
                Dim priority = 0
                If platformId = 3 AndAlso (encodingId = 1 OrElse encodingId = 10) Then
                    text = Encoding.BigEndianUnicode.GetString(data, start, length)
                    priority = If(languageId = &H411, 40, 30) ' 日本語を優先
                ElseIf platformId = 0 Then
                    text = Encoding.BigEndianUnicode.GetString(data, start, length)
                    priority = 20
                ElseIf platformId = 1 AndAlso encodingId = 0 Then
                    text = Encoding.ASCII.GetString(data, start, length)
                    priority = 10
                Else
                    Continue For
                End If
                text = text.Trim(ChrW(0), " "c, ChrW(9), ChrW(13), ChrW(10))
                If String.IsNullOrWhiteSpace(text) Then Continue For
                Dim existing As Tuple(Of Integer, String) = Nothing
                If Not best.TryGetValue(nameId, existing) OrElse priority > existing.Item1 Then
                    best(nameId) = Tuple.Create(priority, text)
                End If
            Next
            result.Copyright = GetName(best, 0)
            result.FamilyName = GetName(best, 1)
            result.Subfamily = GetName(best, 2)
            result.FullName = GetName(best, 4)
            result.Version = GetName(best, 5)
            result.Manufacturer = GetName(best, 8)
            result.Designer = GetName(best, 9)
            result.License = GetName(best, 13)
            result.LicenseUrl = GetName(best, 14)
            ' Typographic Family(16)があれば優先する
            Dim typo = GetName(best, 16)
            If Not String.IsNullOrWhiteSpace(typo) Then result.FamilyName = typo
            result.HasAny = best.Count > 0
        Catch
            Return New FontMetadata()
        End Try
        Return result
    End Function

    Private Function GetName(best As Dictionary(Of Integer, Tuple(Of Integer, String)),
                             nameId As Integer) As String
        Dim value As Tuple(Of Integer, String) = Nothing
        If best.TryGetValue(nameId, value) Then Return value.Item2
        Return ""
    End Function

    Private Function ReadU16(data As Byte(), offset As Integer) As Integer
        If offset < 0 OrElse offset + 2 > data.Length Then Return 0
        Return (CInt(data(offset)) << 8) Or CInt(data(offset + 1))
    End Function

    Private Function ReadU32(data As Byte(), offset As Integer) As Long
        If offset < 0 OrElse offset + 4 > data.Length Then Return 0
        Return (CLng(data(offset)) << 24) Or (CLng(data(offset + 1)) << 16) Or
               (CLng(data(offset + 2)) << 8) Or CLng(data(offset + 3))
    End Function
End Module

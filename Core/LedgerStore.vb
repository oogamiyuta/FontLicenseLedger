Imports System.IO
Imports System.Text
Imports System.Text.Json

''' <summary>台帳の読み書き(%AppData%\FontLicenseLedger\ledger.json)。無料版/有料版で共通。</summary>
Public Module LedgerStore

    Public ReadOnly JsonOptions As New JsonSerializerOptions With {
        .WriteIndented = True,
        .Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}

    Public Function SettingsDirectory() As String
        Return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FontLicenseLedger")
    End Function

    Public Function DefaultLedgerPath() As String
        Return Path.Combine(SettingsDirectory(), "ledger.json")
    End Function

    Public Function LoadLedger(path As String) As LedgerData
        Try
            If File.Exists(path) Then
                Dim loaded = DeserializeLedger(File.ReadAllText(path, Encoding.UTF8))
                If loaded IsNot Nothing Then Return loaded
            End If
        Catch
            ' 壊れた台帳は空に戻す(元ファイルは上書きしないよう保存時に別名退避する)
        End Try
        Return New LedgerData()
    End Function

    Public Function DeserializeLedger(json As String) As LedgerData
        If String.IsNullOrWhiteSpace(json) Then Return Nothing
        Dim loaded = JsonSerializer.Deserialize(Of LedgerData)(json, JsonOptions)
        If loaded Is Nothing Then Return Nothing
        If loaded.Fonts Is Nothing Then loaded.Fonts = New List(Of FontEntry)()
        If loaded.Works Is Nothing Then loaded.Works = New List(Of WorkEntry)()
        For Each f In loaded.Fonts
            If String.IsNullOrEmpty(f.Id) Then f.Id = Guid.NewGuid().ToString("N")
        Next
        For Each w In loaded.Works
            If String.IsNullOrEmpty(w.Id) Then w.Id = Guid.NewGuid().ToString("N")
            If w.FontIds Is Nothing Then w.FontIds = New List(Of String)()
        Next
        Return loaded
    End Function

    Public Function SerializeLedger(data As LedgerData) As String
        Return JsonSerializer.Serialize(data, JsonOptions)
    End Function

    Public Sub SaveLedger(path As String, data As LedgerData)
        Dim full = IO.Path.GetFullPath(path)
        Directory.CreateDirectory(IO.Path.GetDirectoryName(full))
        ' 既存ファイルが壊れている場合は上書き前に退避する
        If File.Exists(full) Then
            Try
                DeserializeLedger(File.ReadAllText(full, Encoding.UTF8))
            Catch
                File.Copy(full, full & ".broken-" &
                          DateTime.Now.ToString("yyyyMMdd-HHmmss"), True)
            End Try
        End If
        Dim tmp = full & ".tmp"
        File.WriteAllText(tmp, SerializeLedger(data), New UTF8Encoding(False))
        If File.Exists(full) Then File.Delete(full)
        File.Move(tmp, full)
    End Sub

    Public Function NowStamp() As String
        Return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
    End Function
End Module

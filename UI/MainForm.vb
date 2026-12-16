Imports System.IO
Imports System.Windows.Forms

''' <summary>
''' メイン画面(無料版)。有料版はこの画面を継承し、一括クレジット・
''' リマインド・同期・レポートのUIを追加する(有料機能の実装は有料版側)。
''' 利用条件の可否はユーザーの記録が正であり、未確認は警告表示する。
''' </summary>
Public Class MainForm
    Inherits Form

    Protected _ledger As LedgerData
    Protected _extraToolbar As FlowLayoutPanel

    Private _fontGrid As DataGridView
    Private _workList As ListBox
    Private _workFonts As CheckedListBox
    Private _creditFonts As CheckedListBox
    Private _creditWorkCombo As ComboBox
    Private _creditStyleCombo As ComboBox
    Private _creditMediaCombo As ComboBox
    Private _creditText As TextBox
    Private _creditWarnings As TextBox
    Private _statusLabel As ToolStripStatusLabel
    Private _filterUnconfirmed As CheckBox
    Private _searchText As TextBox

    ' 詳細編集
    Private _txtFamily As TextBox
    Private _txtFull As TextBox
    Private _txtFile As TextBox
    Private _txtAuthor As TextBox
    Private _txtUrl As TextBox
    Private _txtChecked As TextBox
    Private _cmbCommercial As ComboBox
    Private _cmbCredit As ComboBox
    Private _cmbRedistribution As ComboBox
    Private _cmbModification As ComboBox
    Private _cmbDoujin As ComboBox
    Private _cmbVideo As ComboBox
    Private _cmbGameEmbed As ComboBox
    Private _cmbLogo As ComboBox
    Private _cmbEmbedding As ComboBox
    Private _txtLicenseName As TextBox
    Private _txtAcquired As TextBox
    Private _txtEvidencePath As TextBox
    Private _txtEvidenceNote As TextBox
    Private _txtCreditName As TextBox
    Private _txtCreditTemplate As TextBox
    Private _txtNotes As TextBox
    Private _txtMetadata As TextBox
    Private _lblWarning As Label

    ' 作品編集
    Private _txtWorkTitle As TextBox
    Private _cmbWorkKind As ComboBox
    Private _txtWorkNotes As TextBox

    Private _loading As Boolean = False

    Public Sub New()
        _ledger = LedgerStore.LoadLedger(LedgerStore.DefaultLedgerPath())
        BuildUi()
        RefreshAll()
        SetStatus("フォントを取り込み、配布元で確認した利用条件を記録してください。未確認のフォントは警告表示されます。")
    End Sub

    ' ---------- UI構築 ----------

    Private Sub BuildUi()
        Text = $"フォント台帳工房 ({EditionGate.DisplayName})"
        Width = 1240
        Height = 760
        MinimumSize = New Drawing.Size(980, 600)
        StartPosition = FormStartPosition.CenterScreen
        AddHandler FormClosing, Sub() SaveLedgerData(showMessage:=False)

        Dim root As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4}
        root.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        root.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        root.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Controls.Add(root)

        Dim toolbar As New FlowLayoutPanel With {
            .Dock = DockStyle.Fill, .AutoSize = True, .Padding = New Padding(6, 6, 6, 0)}
        toolbar.Controls.Add(MakeButton("インストール済みを取り込む", AddressOf OnImportInstalled))
        toolbar.Controls.Add(MakeButton("フォントファイルを追加", AddressOf OnAddFiles))
        toolbar.Controls.Add(MakeButton("フォルダから追加", AddressOf OnAddFolder))
        toolbar.Controls.Add(MakeButton("手動で追加", AddressOf OnAddManual))
        toolbar.Controls.Add(MakeButton("選択フォントを削除", AddressOf OnDeleteFont))
        toolbar.Controls.Add(MakeButton("台帳を保存", Sub() SaveLedgerData(showMessage:=True)))
        toolbar.Controls.Add(MakeButton("CSVへ書き出す", AddressOf OnExportCsv))
        toolbar.Controls.Add(MakeButton("JSONへ書き出す", AddressOf OnExportJson))
        toolbar.Controls.Add(MakeButton("CSV/JSONを読み込む", AddressOf OnImportLedgerFile))
        If Not EditionGate.IsPro Then
            toolbar.Controls.Add(MakeButton("有料版の案内", AddressOf OnProNotice))
        End If
        root.Controls.Add(toolbar, 0, 0)

        _extraToolbar = New FlowLayoutPanel With {
            .Dock = DockStyle.Fill, .AutoSize = True,
            .Padding = New Padding(6, 0, 6, 0), .Visible = False}
        root.Controls.Add(_extraToolbar, 0, 1)

        Dim tabs As New TabControl With {.Dock = DockStyle.Fill}
        tabs.TabPages.Add(BuildFontTab())
        tabs.TabPages.Add(BuildWorkTab())
        tabs.TabPages.Add(BuildCreditTab())
        root.Controls.Add(tabs, 0, 2)

        Dim status As New StatusStrip()
        _statusLabel = New ToolStripStatusLabel With {.Spring = True, .TextAlign = Drawing.ContentAlignment.MiddleLeft}
        status.Items.Add(_statusLabel)
        root.Controls.Add(status, 0, 3)
    End Sub

    Private Function BuildFontTab() As TabPage
        Dim page As New TabPage("フォント台帳")
        Dim layout As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2}
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        page.Controls.Add(layout)

        Dim filterBar As New FlowLayoutPanel With {
            .Dock = DockStyle.Fill, .AutoSize = True, .Padding = New Padding(6, 6, 6, 0)}
        filterBar.Controls.Add(New Label With {.Text = "検索:", .AutoSize = True,
                                               .Padding = New Padding(0, 6, 0, 0)})
        _searchText = New TextBox With {.Width = 220}
        AddHandler _searchText.TextChanged, Sub() RefreshFontGrid()
        filterBar.Controls.Add(_searchText)
        _filterUnconfirmed = New CheckBox With {.Text = "要確認・未入力のみ表示", .AutoSize = True,
                                                .Padding = New Padding(8, 4, 0, 0)}
        AddHandler _filterUnconfirmed.CheckedChanged, Sub() RefreshFontGrid()
        filterBar.Controls.Add(_filterUnconfirmed)
        layout.Controls.Add(filterBar, 0, 0)

        Dim split As New SplitContainer With {.Dock = DockStyle.Fill, .SplitterDistance = 640}
        AddHandler Shown, Sub()
                              Try
                                  split.Panel1MinSize = 460
                                  split.Panel2MinSize = 380
                                  Dim target = split.Width - 460
                                  If target > split.Panel1MinSize Then split.SplitterDistance = target
                              Catch
                              End Try
                          End Sub
        layout.Controls.Add(split, 0, 1)

        _fontGrid = New DataGridView With {
            .Dock = DockStyle.Fill, .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False, .ReadOnly = True,
            .RowHeadersVisible = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells}
        AddColumn(_fontGrid, "Name", "フォント名", 200)
        AddColumn(_fontGrid, "Source", "取得元", 110)
        AddColumn(_fontGrid, "Checked", "確認日", 90)
        AddColumn(_fontGrid, "Commercial", "商用", 70)
        AddColumn(_fontGrid, "Credit", "クレジット", 90)
        AddColumn(_fontGrid, "Redistribution", "再配布", 70)
        AddColumn(_fontGrid, "State", "状態", 150)
        AddHandler _fontGrid.SelectionChanged, AddressOf OnFontSelectionChanged
        split.Panel1.Controls.Add(_fontGrid)

        Dim detail As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 2, .AutoScroll = True,
            .Padding = New Padding(8)}
        detail.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 130))
        detail.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        split.Panel2.Controls.Add(detail)

        _lblWarning = New Label With {.AutoSize = True, .ForeColor = Drawing.Color.DarkRed,
                                      .Font = New Drawing.Font(Font, Drawing.FontStyle.Bold)}
        AddRow(detail, "警告", _lblWarning)
        _txtFamily = AddTextRow(detail, "ファミリー名")
        _txtFull = AddTextRow(detail, "フルネーム")
        _txtFile = AddTextRow(detail, "ファイル名")
        _txtAuthor = AddTextRow(detail, "作者/配布者")
        _txtUrl = AddTextRow(detail, "配布元URL")
        _txtChecked = AddTextRow(detail, "条件確認日(yyyy-MM-dd)")
        _cmbCommercial = AddComboRow(detail, "商用利用", {"未確認", "可", "不可", "条件付き"})
        _cmbCredit = AddComboRow(detail, "クレジット", {"未確認", "必要", "不要", "条件付き"})
        _cmbRedistribution = AddComboRow(detail, "再配布", {"未確認", "可", "不可", "条件付き"})
        _cmbModification = AddComboRow(detail, "改変", {"未確認", "可", "不可", "条件付き"})
        _cmbDoujin = AddComboRow(detail, "同人販売", {"未確認", "可", "不可", "条件付き"})
        _cmbVideo = AddComboRow(detail, "動画・配信", {"未確認", "可", "不可", "条件付き"})
        _cmbGameEmbed = AddComboRow(detail, "ゲーム組込", {"未確認", "可", "不可", "条件付き"})
        _cmbLogo = AddComboRow(detail, "ロゴ利用", {"未確認", "可", "不可", "条件付き"})
        _cmbEmbedding = AddComboRow(detail, "フォント埋め込み", {"未確認", "可", "不可", "条件付き"})
        _txtLicenseName = AddTextRow(detail, "ライセンス名")
        _txtAcquired = AddTextRow(detail, "取得日(yyyy-MM-dd)")
        _txtEvidencePath = AddTextRow(detail, "証跡ファイルパス")
        _txtEvidenceNote = AddTextRow(detail, "証跡メモ", multiline:=True)
        _txtCreditName = AddTextRow(detail, "クレジット表記名")
        _txtCreditTemplate = AddTextRow(detail, "指定クレジット文")
        _txtNotes = AddTextRow(detail, "メモ", multiline:=True)
        _txtMetadata = AddTextRow(detail, "フォント内情報(表示のみ)", multiline:=True)
        _txtMetadata.ReadOnly = True

        Dim buttons As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill}
        buttons.Controls.Add(MakeButton("編集内容を反映して保存", AddressOf OnApplyDetail))
        buttons.Controls.Add(MakeButton("確認日を今日にする",
            Sub() _txtChecked.Text = DateTime.Today.ToString("yyyy-MM-dd")))
        buttons.Controls.Add(MakeButton("配布元URLを開く", AddressOf OnOpenUrl))
        detail.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        detail.Controls.Add(buttons, 0, detail.RowCount)
        detail.SetColumnSpan(buttons, 2)
        detail.RowCount += 1

        Dim note As New Label With {
            .AutoSize = True,
            .Text = "※ 条件の可否は配布元で自分で確認した記録が正です。" & vbLf &
                    "フォント内情報から本ソフトが可否を断定することはありません。" & vbLf &
                    "指定クレジット文では {フォント名} {作者名} {配布元URL} {ライセンス名} が置換されます。"}
        detail.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        detail.Controls.Add(note, 0, detail.RowCount)
        detail.SetColumnSpan(note, 2)
        detail.RowCount += 1
        Return page
    End Function

    Private Function BuildWorkTab() As TabPage
        Dim page As New TabPage("作品")
        Dim split As New SplitContainer With {.Dock = DockStyle.Fill, .SplitterDistance = 320}
        page.Controls.Add(split)

        Dim left As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2}
        left.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        left.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        _workList = New ListBox With {.Dock = DockStyle.Fill}
        AddHandler _workList.SelectedIndexChanged, AddressOf OnWorkSelectionChanged
        left.Controls.Add(_workList, 0, 0)
        Dim workButtons As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill}
        workButtons.Controls.Add(MakeButton("作品を追加", AddressOf OnAddWork))
        workButtons.Controls.Add(MakeButton("作品を削除", AddressOf OnDeleteWork))
        left.Controls.Add(workButtons, 0, 1)
        split.Panel1.Controls.Add(left)

        Dim detail As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 2, .Padding = New Padding(8)}
        detail.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 130))
        detail.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        split.Panel2.Controls.Add(detail)
        _txtWorkTitle = AddTextRow(detail, "作品名")
        _cmbWorkKind = AddComboRow(detail, "種別",
            {"サムネイル", "告知画像", "BOOTH商品", "動画", "その他"})
        _txtWorkNotes = AddTextRow(detail, "メモ", multiline:=True)
        Dim fontsLabel As New Label With {.Text = "使用フォント(チェック)", .AutoSize = True}
        _workFonts = New CheckedListBox With {.Dock = DockStyle.Fill, .CheckOnClick = True}
        detail.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        detail.Controls.Add(fontsLabel, 0, detail.RowCount)
        detail.Controls.Add(_workFonts, 1, detail.RowCount)
        detail.RowCount += 1
        Dim saveButton = MakeButton("作品を保存", AddressOf OnSaveWork)
        detail.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        detail.Controls.Add(saveButton, 1, detail.RowCount)
        detail.RowCount += 1
        Return page
    End Function

    Private Function BuildCreditTab() As TabPage
        Dim page As New TabPage("クレジット生成")
        Dim layout As New TableLayoutPanel With {
            .Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 4, .Padding = New Padding(8)}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 360))
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 110))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        page.Controls.Add(layout)

        Dim topBar As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill}
        topBar.Controls.Add(New Label With {.Text = "作品:", .AutoSize = True,
                                            .Padding = New Padding(0, 6, 0, 0)})
        _creditWorkCombo = New ComboBox With {.Width = 260, .DropDownStyle = ComboBoxStyle.DropDownList}
        topBar.Controls.Add(_creditWorkCombo)
        topBar.Controls.Add(MakeButton("作品のフォントをチェック", AddressOf OnCheckWorkFonts))
        topBar.Controls.Add(New Label With {.Text = "書式:", .AutoSize = True,
                                            .Padding = New Padding(8, 6, 0, 0)})
        _creditStyleCombo = New ComboBox With {.Width = 140, .DropDownStyle = ComboBoxStyle.DropDownList}
        _creditStyleCombo.Items.AddRange({"概要欄用", "商品説明用", "1行用"})
        _creditStyleCombo.SelectedIndex = 0
        topBar.Controls.Add(_creditStyleCombo)
        topBar.Controls.Add(MakeButton("クレジット文を生成", AddressOf OnGenerateCredit))
        topBar.Controls.Add(New Label With {.Text = "媒体:", .AutoSize = True,
                                            .Padding = New Padding(8, 6, 0, 0)})
        _creditMediaCombo = New ComboBox With {.Width = 190, .DropDownStyle = ComboBoxStyle.DropDownList}
        For Each mediaKind In CreditMediaGenerator.AllMedia()
            _creditMediaCombo.Items.Add(CreditMediaGenerator.MediaLabel(mediaKind))
        Next
        _creditMediaCombo.SelectedIndex = 0
        topBar.Controls.Add(_creditMediaCombo)
        topBar.Controls.Add(MakeButton("媒体別に生成してコピー", AddressOf OnGenerateMediaCreditCopy))
        layout.Controls.Add(topBar, 0, 0)
        layout.SetColumnSpan(topBar, 2)

        _creditFonts = New CheckedListBox With {.Dock = DockStyle.Fill, .CheckOnClick = True}
        layout.Controls.Add(_creditFonts, 0, 1)
        _creditText = New TextBox With {
            .Dock = DockStyle.Fill, .Multiline = True, .ScrollBars = ScrollBars.Vertical}
        layout.Controls.Add(_creditText, 1, 1)

        Dim warnLabel As New Label With {.Text = "警告(未確認など)", .AutoSize = True,
                                         .ForeColor = Drawing.Color.DarkRed}
        layout.Controls.Add(warnLabel, 0, 2)
        _creditWarnings = New TextBox With {
            .Dock = DockStyle.Fill, .Multiline = True, .ReadOnly = True,
            .ScrollBars = ScrollBars.Vertical}
        layout.Controls.Add(_creditWarnings, 1, 2)

        Dim buttons As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill}
        buttons.Controls.Add(MakeButton("クレジット文をコピー", AddressOf OnCopyCredit))
        buttons.Controls.Add(MakeButton("テキストファイルへ保存", AddressOf OnSaveCredit))
        layout.Controls.Add(buttons, 1, 3)
        Return page
    End Function

    ' ---------- 共通ヘルパー ----------

    Protected Function MakeButton(text As String, handler As EventHandler) As Button
        Dim button As New Button With {.Text = text, .AutoSize = True,
                                       .Padding = New Padding(8, 4, 8, 4),
                                       .Margin = New Padding(3)}
        AddHandler button.Click, handler
        Return button
    End Function

    Private Sub AddColumn(grid As DataGridView, name As String, header As String, width As Integer)
        grid.Columns.Add(New DataGridViewTextBoxColumn With {
            .Name = name, .HeaderText = header, .Width = width})
    End Sub

    Private Sub AddRow(detail As TableLayoutPanel, label As String, control As Control)
        detail.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        detail.Controls.Add(New Label With {.Text = label, .AutoSize = True,
                                            .Padding = New Padding(0, 6, 0, 0)},
                            0, detail.RowCount)
        control.Dock = DockStyle.Fill
        detail.Controls.Add(control, 1, detail.RowCount)
        detail.RowCount += 1
    End Sub

    Private Function AddTextRow(detail As TableLayoutPanel, label As String,
                                Optional multiline As Boolean = False) As TextBox
        Dim box As New TextBox With {.Multiline = multiline}
        If multiline Then
            box.Height = 64
            box.ScrollBars = ScrollBars.Vertical
        End If
        AddRow(detail, label, box)
        Return box
    End Function

    Private Function AddComboRow(detail As TableLayoutPanel, label As String,
                                 items As String()) As ComboBox
        Dim combo As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 160}
        combo.Items.AddRange(items)
        combo.SelectedIndex = 0
        AddRow(detail, label, combo)
        Return combo
    End Function

    Protected Sub SetStatus(message As String)
        If _statusLabel IsNot Nothing Then _statusLabel.Text = message
    End Sub

    Protected Sub SaveLedgerData(showMessage As Boolean)
        Try
            LedgerStore.SaveLedger(LedgerStore.DefaultLedgerPath(), _ledger)
            If showMessage Then SetStatus($"台帳を保存しました(フォント{_ledger.Fonts.Count}件、作品{_ledger.Works.Count}件)。")
        Catch ex As Exception
            MessageBox.Show($"台帳を保存できませんでした。{vbLf}{ex.Message}", "エラー",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Protected Sub ShowText(title As String, text As String)
        Using form As New Form With {
            .Text = title, .Width = 820, .Height = 600,
            .StartPosition = FormStartPosition.CenterParent}
            Dim box As New TextBox With {
                .Dock = DockStyle.Fill, .Multiline = True, .ReadOnly = True,
                .ScrollBars = ScrollBars.Both, .WordWrap = False, .Text = text}
            Dim panel As New FlowLayoutPanel With {.Dock = DockStyle.Bottom, .AutoSize = True}
            Dim copyButton As New Button With {.Text = "コピー", .AutoSize = True}
            AddHandler copyButton.Click, Sub() Clipboard.SetText(text)
            Dim saveButton As New Button With {.Text = "テキストファイルへ保存", .AutoSize = True}
            AddHandler saveButton.Click,
                Sub()
                    Using dialog As New SaveFileDialog With {
                        .Filter = "テキスト (*.txt)|*.txt", .FileName = title & ".txt"}
                        If dialog.ShowDialog(form) = DialogResult.OK Then
                            File.WriteAllText(dialog.FileName, text,
                                              New System.Text.UTF8Encoding(True))
                        End If
                    End Using
                End Sub
            panel.Controls.Add(copyButton)
            panel.Controls.Add(saveButton)
            form.Controls.Add(box)
            form.Controls.Add(panel)
            form.ShowDialog(Me)
        End Using
    End Sub

    ' ---------- 表示更新 ----------

    Protected Sub RefreshAll()
        RefreshFontGrid()
        RefreshWorks()
        RefreshCreditLists()
    End Sub

    Private Function VisibleFonts() As List(Of FontEntry)
        Dim query = If(_searchText Is Nothing, "", _searchText.Text.Trim())
        Dim result = _ledger.Fonts.AsEnumerable()
        If _filterUnconfirmed IsNot Nothing AndAlso _filterUnconfirmed.Checked Then
            result = result.Where(Function(f) f.NeedsReview)
        End If
        If query <> "" Then
            result = result.Where(Function(f)
                                      Return f.DisplayName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                                             If(f.FileName, "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                                             If(f.Author, "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                                  End Function)
        End If
        Return result.OrderBy(Function(f) f.DisplayName,
                              StringComparer.CurrentCultureIgnoreCase).ToList()
    End Function

    Private Sub RefreshFontGrid()
        If _fontGrid Is Nothing Then Return
        _loading = True
        Try
            Dim selectedId = If(SelectedFont() Is Nothing, "", SelectedFont().Id)
            _fontGrid.Rows.Clear()
            For Each f In VisibleFonts()
                Dim index = _fontGrid.Rows.Add(
                    f.DisplayName, f.SourceKind, f.CheckedDate,
                    StatusLabels.PermissionLabel(f.CommercialUse),
                    StatusLabels.CreditLabel(f.Credit),
                    StatusLabels.PermissionLabel(f.Redistribution),
                    f.ReviewStateLabel)
                _fontGrid.Rows(index).Tag = f
                If f.NeedsReview Then
                    _fontGrid.Rows(index).DefaultCellStyle.BackColor =
                        Drawing.Color.FromArgb(255, 243, 205)
                ElseIf f.HasConditional Then
                    _fontGrid.Rows(index).DefaultCellStyle.BackColor =
                        Drawing.Color.FromArgb(220, 235, 255)
                ElseIf f.Credit = CreditStatus.Required Then
                    _fontGrid.Rows(index).DefaultCellStyle.BackColor =
                        Drawing.Color.FromArgb(230, 245, 230)
                End If
                If f.Id = selectedId Then _fontGrid.Rows(index).Selected = True
            Next
        Finally
            _loading = False
        End Try
        LoadDetail(SelectedFont())
        Dim unconfirmed = _ledger.Fonts.Where(Function(f) f.HasUnconfirmed).Count()
        SetStatus($"フォント{_ledger.Fonts.Count}件(未確認{unconfirmed}件)、作品{_ledger.Works.Count}件。")
    End Sub

    Protected Function SelectedFont() As FontEntry
        If _fontGrid Is Nothing OrElse _fontGrid.SelectedRows.Count = 0 Then Return Nothing
        Return TryCast(_fontGrid.SelectedRows(0).Tag, FontEntry)
    End Function

    Private Sub OnFontSelectionChanged(sender As Object, e As EventArgs)
        If _loading Then Return
        LoadDetail(SelectedFont())
    End Sub

    Private Sub LoadDetail(font As FontEntry)
        If font Is Nothing Then
            _lblWarning.Text = "(フォントが選択されていません)"
            Return
        End If
        _txtFamily.Text = font.FamilyName
        _txtFull.Text = font.FullName
        _txtFile.Text = font.FileName
        _txtAuthor.Text = font.Author
        _txtUrl.Text = font.DistributorUrl
        _txtChecked.Text = font.CheckedDate
        _cmbCommercial.SelectedItem = StatusLabels.PermissionLabel(font.CommercialUse)
        _cmbCredit.SelectedItem = StatusLabels.CreditLabel(font.Credit)
        _cmbRedistribution.SelectedItem = StatusLabels.PermissionLabel(font.Redistribution)
        _cmbModification.SelectedItem = StatusLabels.PermissionLabel(font.Modification)
        _cmbDoujin.SelectedItem = StatusLabels.PermissionLabel(font.DoujinSaleUse)
        _cmbVideo.SelectedItem = StatusLabels.PermissionLabel(font.VideoUse)
        _cmbGameEmbed.SelectedItem = StatusLabels.PermissionLabel(font.GameEmbedUse)
        _cmbLogo.SelectedItem = StatusLabels.PermissionLabel(font.LogoUse)
        _cmbEmbedding.SelectedItem = StatusLabels.PermissionLabel(font.EmbeddingUse)
        _txtLicenseName.Text = font.LicenseName
        _txtAcquired.Text = font.AcquiredDate
        _txtEvidencePath.Text = font.EvidenceFilePath
        _txtEvidenceNote.Text = font.EvidenceNote
        _txtCreditName.Text = font.CreditName
        _txtCreditTemplate.Text = font.CreditTemplate
        _txtNotes.Text = font.Notes
        Dim meta As New System.Text.StringBuilder()
        If font.MetadataCopyright <> "" Then meta.AppendLine($"著作権表示: {font.MetadataCopyright}")
        If font.MetadataVersion <> "" Then meta.AppendLine($"バージョン: {font.MetadataVersion}")
        If font.MetadataDesigner <> "" Then meta.AppendLine($"デザイナー: {font.MetadataDesigner}")
        If font.MetadataLicense <> "" Then meta.AppendLine($"ライセンス文: {font.MetadataLicense}")
        If font.MetadataLicenseUrl <> "" Then meta.AppendLine($"ライセンスURL: {font.MetadataLicenseUrl}")
        If font.FilePath <> "" Then meta.AppendLine($"ファイルパス: {font.FilePath}")
        If meta.Length = 0 Then meta.AppendLine("(フォント内情報はありません)")
        meta.AppendLine("※ 表示のみです。条件の可否判定には使いません。")
        _txtMetadata.Text = meta.ToString()
        Dim warnings = font.Warnings()
        _lblWarning.Text = If(warnings.Count = 0, "警告なし",
                              "⚠ " & String.Join(vbLf & "⚠ ", warnings))
    End Sub

    Private Sub RefreshWorks()
        If _workList Is Nothing Then Return
        _loading = True
        Try
            Dim selectedId = If(SelectedWork() Is Nothing, "", SelectedWork().Id)
            _workList.Items.Clear()
            For Each w In _ledger.Works.OrderBy(Function(x) x.Title,
                                                StringComparer.CurrentCultureIgnoreCase)
                Dim warn = _ledger.UnconfirmedCountOfWork(w)
                Dim label = $"[{w.Kind}] {w.Title}" &
                            If(warn > 0, $" (⚠未確認{warn}件)", "")
                _workList.Items.Add(New WorkListItem(w, label))
                If w.Id = selectedId Then _workList.SelectedIndex = _workList.Items.Count - 1
            Next
        Finally
            _loading = False
        End Try
        LoadWorkDetail(SelectedWork())
    End Sub

    Protected Function SelectedWork() As WorkEntry
        Dim item = TryCast(If(_workList Is Nothing, Nothing, _workList.SelectedItem),
                           WorkListItem)
        Return If(item Is Nothing, Nothing, item.Work)
    End Function

    Private Sub OnWorkSelectionChanged(sender As Object, e As EventArgs)
        If _loading Then Return
        LoadWorkDetail(SelectedWork())
    End Sub

    Private Sub LoadWorkDetail(work As WorkEntry)
        _workFonts.Items.Clear()
        For Each f In _ledger.Fonts.OrderBy(Function(x) x.DisplayName,
                                            StringComparer.CurrentCultureIgnoreCase)
            Dim label = f.DisplayName & If(f.HasUnconfirmed, " (⚠未確認)", "")
            Dim index = _workFonts.Items.Add(New FontListItem(f, label))
            If work IsNot Nothing AndAlso work.FontIds.Contains(f.Id) Then
                _workFonts.SetItemChecked(index, True)
            End If
        Next
        If work Is Nothing Then
            _txtWorkTitle.Text = ""
            _txtWorkNotes.Text = ""
            Return
        End If
        _txtWorkTitle.Text = work.Title
        _cmbWorkKind.SelectedItem = work.Kind
        If _cmbWorkKind.SelectedIndex < 0 Then _cmbWorkKind.SelectedIndex = 4
        _txtWorkNotes.Text = work.Notes
    End Sub

    Private Sub RefreshCreditLists()
        If _creditFonts Is Nothing Then Return
        Dim checkedIds As New HashSet(Of String)(
            _creditFonts.CheckedItems.Cast(Of FontListItem)().
                Select(Function(i) i.Font.Id))
        _creditFonts.Items.Clear()
        For Each f In _ledger.Fonts.OrderBy(Function(x) x.DisplayName,
                                            StringComparer.CurrentCultureIgnoreCase)
            Dim label = f.DisplayName &
                        $" [クレジット: {StatusLabels.CreditLabel(f.Credit)}]" &
                        If(f.HasUnconfirmed, " (⚠未確認)", "")
            Dim index = _creditFonts.Items.Add(New FontListItem(f, label))
            If checkedIds.Contains(f.Id) Then _creditFonts.SetItemChecked(index, True)
        Next
        Dim selectedWorkId = ""
        Dim selectedItem = TryCast(_creditWorkCombo.SelectedItem, WorkListItem)
        If selectedItem IsNot Nothing Then selectedWorkId = selectedItem.Work.Id
        _creditWorkCombo.Items.Clear()
        For Each w In _ledger.Works.OrderBy(Function(x) x.Title,
                                            StringComparer.CurrentCultureIgnoreCase)
            Dim index = _creditWorkCombo.Items.Add(New WorkListItem(w, $"[{w.Kind}] {w.Title}"))
            If w.Id = selectedWorkId Then _creditWorkCombo.SelectedIndex = index
        Next
    End Sub

    ' ---------- フォント操作 ----------

    Private Sub OnImportInstalled(sender As Object, e As EventArgs)
        Dim candidates = FontScanner.InstalledFamilyNames().
            Select(Function(name) FontScanner.EntryFromInstalled(name)).ToList()
        Dim added = FontScanner.MergeCandidates(_ledger, candidates)
        SaveLedgerData(showMessage:=False)
        RefreshAll()
        SetStatus($"インストール済みフォント{candidates.Count}件を確認し、{added}件を台帳へ追加しました。条件は未確認のままです。")
    End Sub

    Private Sub OnAddFiles(sender As Object, e As EventArgs)
        Using dialog As New OpenFileDialog With {
            .Title = "フォントファイルを選ぶ", .Multiselect = True,
            .Filter = "フォント (*.ttf;*.otf;*.ttc;*.woff;*.woff2)|*.ttf;*.otf;*.ttc;*.woff;*.woff2|すべてのファイル (*.*)|*.*"}
            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return
            AddFontFiles(dialog.FileNames)
        End Using
    End Sub

    Private Sub OnAddFolder(sender As Object, e As EventArgs)
        Using dialog As New FolderBrowserDialog With {
            .Description = "フォントファイルのあるフォルダを選ぶ(サブフォルダも含みます)"}
            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim files = FontScanner.ScanFolder(dialog.SelectedPath, recursive:=True)
            If files.Count = 0 Then
                MessageBox.Show("フォントファイルが見つかりませんでした。", "フォント台帳工房",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            AddFontFiles(files)
        End Using
    End Sub

    Private Sub AddFontFiles(paths As IEnumerable(Of String))
        Dim candidates = paths.Where(Function(p) FontScanner.IsFontFile(p)).
            Select(Function(p) FontScanner.EntryFromFile(p)).ToList()
        Dim added = FontScanner.MergeCandidates(_ledger, candidates)
        SaveLedgerData(showMessage:=False)
        RefreshAll()
        SetStatus($"フォントファイル{candidates.Count}件を確認し、{added}件を台帳へ追加しました。条件は未確認のままです。")
    End Sub

    Private Sub OnAddManual(sender As Object, e As EventArgs)
        Dim entry As New FontEntry With {
            .FamilyName = "新しいフォント", .SourceKind = "手動登録",
            .UpdatedAt = LedgerStore.NowStamp()}
        _ledger.Fonts.Add(entry)
        SaveLedgerData(showMessage:=False)
        RefreshAll()
        For Each row As DataGridViewRow In _fontGrid.Rows
            Dim f = TryCast(row.Tag, FontEntry)
            If f IsNot Nothing AndAlso f.Id = entry.Id Then
                row.Selected = True
                _fontGrid.CurrentCell = row.Cells(0)
            End If
        Next
        LoadDetail(entry)
        SetStatus("手動登録のフォントを追加しました。右側で名前と条件を編集して保存してください。")
    End Sub

    Private Sub OnDeleteFont(sender As Object, e As EventArgs)
        Dim font = SelectedFont()
        If font Is Nothing Then Return
        If MessageBox.Show($"「{font.DisplayName}」を台帳から削除しますか?{vbLf}作品との紐付けも外れます。",
                           "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <>
           DialogResult.Yes Then Return
        _ledger.Fonts.Remove(font)
        For Each w In _ledger.Works
            w.FontIds.Remove(font.Id)
        Next
        SaveLedgerData(showMessage:=False)
        RefreshAll()
        SetStatus($"「{font.DisplayName}」を削除しました。")
    End Sub

    Private Sub OnApplyDetail(sender As Object, e As EventArgs)
        Dim font = SelectedFont()
        If font Is Nothing Then
            MessageBox.Show("先にフォントを選択してください。", "フォント台帳工房",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        Dim acquiredDate = _txtAcquired.Text.Trim()
        If acquiredDate <> "" AndAlso Not FontEntry.IsValidDate(acquiredDate) Then
            MessageBox.Show("取得日は yyyy-MM-dd 形式で入力してください(例: 2026-12-15)。",
                            "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Dim checkedDate = _txtChecked.Text.Trim()
        If checkedDate <> "" AndAlso Not FontEntry.IsValidDate(checkedDate) Then
            MessageBox.Show("条件確認日は yyyy-MM-dd 形式で入力してください(例: 2026-12-15)。",
                            "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        font.FamilyName = _txtFamily.Text.Trim()
        font.FullName = _txtFull.Text.Trim()
        font.FileName = _txtFile.Text.Trim()
        font.Author = _txtAuthor.Text.Trim()
        font.DistributorUrl = _txtUrl.Text.Trim()
        font.CheckedDate = checkedDate
        font.CommercialUse = StatusLabels.ParsePermission(CStr(_cmbCommercial.SelectedItem))
        font.Credit = StatusLabels.ParseCredit(CStr(_cmbCredit.SelectedItem))
        font.Redistribution = StatusLabels.ParsePermission(CStr(_cmbRedistribution.SelectedItem))
        font.Modification = StatusLabels.ParsePermission(CStr(_cmbModification.SelectedItem))
        font.DoujinSaleUse = StatusLabels.ParsePermission(CStr(_cmbDoujin.SelectedItem))
        font.VideoUse = StatusLabels.ParsePermission(CStr(_cmbVideo.SelectedItem))
        font.GameEmbedUse = StatusLabels.ParsePermission(CStr(_cmbGameEmbed.SelectedItem))
        font.LogoUse = StatusLabels.ParsePermission(CStr(_cmbLogo.SelectedItem))
        font.EmbeddingUse = StatusLabels.ParsePermission(CStr(_cmbEmbedding.SelectedItem))
        font.LicenseName = _txtLicenseName.Text.Trim()
        font.AcquiredDate = _txtAcquired.Text.Trim()
        font.EvidenceFilePath = _txtEvidencePath.Text.Trim()
        font.EvidenceNote = _txtEvidenceNote.Text
        font.CreditName = _txtCreditName.Text.Trim()
        font.CreditTemplate = _txtCreditTemplate.Text.Trim()
        font.Notes = _txtNotes.Text
        font.UpdatedAt = LedgerStore.NowStamp()
        SaveLedgerData(showMessage:=False)
        RefreshAll()
        SetStatus($"「{font.DisplayName}」の記録を保存しました。")
    End Sub

    Private Sub OnOpenUrl(sender As Object, e As EventArgs)
        Dim url = _txtUrl.Text.Trim()
        If Not FontEntry.IsHttpUrl(url) Then
            MessageBox.Show("配布元URL(http/https)を入力してください。", "入力確認",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Try
            System.Diagnostics.Process.Start(
                New System.Diagnostics.ProcessStartInfo(url) With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show($"ブラウザを開けませんでした。{vbLf}{ex.Message}", "エラー",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' ---------- 作品操作 ----------

    Private Sub OnAddWork(sender As Object, e As EventArgs)
        Dim work As New WorkEntry With {
            .Title = "新しい作品", .Kind = "サムネイル",
            .UpdatedAt = LedgerStore.NowStamp()}
        _ledger.Works.Add(work)
        SaveLedgerData(showMessage:=False)
        RefreshAll()
        For i = 0 To _workList.Items.Count - 1
            Dim item = DirectCast(_workList.Items(i), WorkListItem)
            If item.Work.Id = work.Id Then _workList.SelectedIndex = i
        Next
        SetStatus("作品を追加しました。名前と使用フォントを設定して保存してください。")
    End Sub

    Private Sub OnDeleteWork(sender As Object, e As EventArgs)
        Dim work = SelectedWork()
        If work Is Nothing Then Return
        If MessageBox.Show($"作品「{work.Title}」を削除しますか?",
                           "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <>
           DialogResult.Yes Then Return
        _ledger.Works.Remove(work)
        SaveLedgerData(showMessage:=False)
        RefreshAll()
        SetStatus($"作品「{work.Title}」を削除しました。")
    End Sub

    Private Sub OnSaveWork(sender As Object, e As EventArgs)
        Dim work = SelectedWork()
        If work Is Nothing Then
            MessageBox.Show("先に作品を選択するか、作品を追加してください。", "フォント台帳工房",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        work.Title = If(String.IsNullOrWhiteSpace(_txtWorkTitle.Text),
                        "(無題の作品)", _txtWorkTitle.Text.Trim())
        work.Kind = CStr(_cmbWorkKind.SelectedItem)
        work.Notes = _txtWorkNotes.Text
        work.FontIds = _workFonts.CheckedItems.Cast(Of FontListItem)().
            Select(Function(i) i.Font.Id).ToList()
        work.UpdatedAt = LedgerStore.NowStamp()
        SaveLedgerData(showMessage:=False)
        RefreshAll()
        SetStatus($"作品「{work.Title}」を保存しました(使用フォント{work.FontIds.Count}件)。")
    End Sub

    ' ---------- クレジット生成 ----------

    Private Sub OnCheckWorkFonts(sender As Object, e As EventArgs)
        Dim item = TryCast(_creditWorkCombo.SelectedItem, WorkListItem)
        If item Is Nothing Then
            MessageBox.Show("先に作品を選んでください。", "フォント台帳工房",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        For i = 0 To _creditFonts.Items.Count - 1
            Dim fontItem = DirectCast(_creditFonts.Items(i), FontListItem)
            _creditFonts.SetItemChecked(i, item.Work.FontIds.Contains(fontItem.Font.Id))
        Next
        SetStatus($"作品「{item.Work.Title}」の使用フォントをチェックしました。")
    End Sub

    Private Sub OnGenerateCredit(sender As Object, e As EventArgs)
        Dim fonts = _creditFonts.CheckedItems.Cast(Of FontListItem)().
            Select(Function(i) i.Font).ToList()
        If fonts.Count = 0 Then
            MessageBox.Show("クレジット対象のフォントをチェックしてください。",
                            "フォント台帳工房", MessageBoxButtons.OK,
                            MessageBoxIcon.Information)
            Return
        End If
        Dim style = CType(Math.Max(0, _creditStyleCombo.SelectedIndex), CreditStyle)
        Dim workItem = TryCast(_creditWorkCombo.SelectedItem, WorkListItem)
        Dim result = CreditGenerator.Generate(
            fonts, style, If(workItem Is Nothing, "", workItem.Work.Title))
        _creditText.Text = result.Text
        Dim warn As New System.Text.StringBuilder()
        For Each w In result.Warnings
            warn.AppendLine("⚠ " & w)
        Next
        For Each f In result.ExcludedNotRequired
            warn.AppendLine($"(クレジット不要と記録のため除外: {f.DisplayName})")
        Next
        If warn.Length = 0 Then warn.AppendLine("警告はありません。")
        _creditWarnings.Text = warn.ToString()
        SetStatus($"クレジット文を生成しました(対象{result.Included.Count}件、警告{result.Warnings.Count}件)。")
    End Sub

    ''' <summary>媒体別テンプレートで生成し、そのままクリップボードへコピーする(ワンクリック)。</summary>
    Private Sub OnGenerateMediaCreditCopy(sender As Object, e As EventArgs)
        Dim fonts = _creditFonts.CheckedItems.Cast(Of FontListItem)().
            Select(Function(i) i.Font).ToList()
        If fonts.Count = 0 Then
            MessageBox.Show("クレジット対象のフォントをチェックしてください。",
                            "フォント台帳工房", MessageBoxButtons.OK,
                            MessageBoxIcon.Information)
            Return
        End If
        Dim mediaKind = CType(Math.Max(0, _creditMediaCombo.SelectedIndex), CreditMedia)
        Dim workItem = TryCast(_creditWorkCombo.SelectedItem, WorkListItem)
        Dim result = CreditMediaGenerator.GenerateForMedia(
            fonts, mediaKind, If(workItem Is Nothing, "", workItem.Work.Title))
        _creditText.Text = result.Text
        Dim warn As New System.Text.StringBuilder()
        For Each w In result.Warnings
            warn.AppendLine("⚠ " & w)
        Next
        For Each f In result.ExcludedNotRequired
            warn.AppendLine($"(クレジット不要と記録のため除外: {f.DisplayName})")
        Next
        If warn.Length = 0 Then warn.AppendLine("警告はありません。")
        _creditWarnings.Text = warn.ToString()
        Clipboard.SetText(result.Text)
        SetStatus($"{CreditMediaGenerator.MediaLabel(mediaKind)}のクレジット文を生成してコピーしました(対象{result.Included.Count}件、警告{result.Warnings.Count}件)。")
    End Sub

    Private Sub OnExportCsv(sender As Object, e As EventArgs)
        Using dialog As New SaveFileDialog With {
            .Filter = "CSV (*.csv)|*.csv",
            .FileName = $"font-ledger-{DateTime.Now:yyyyMMdd}.csv"}
            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                ' Excelで文字化けしないようBOM付きUTF-8で保存する
                File.WriteAllText(dialog.FileName, LedgerExport.ExportCsv(_ledger),
                                  New System.Text.UTF8Encoding(True))
                SetStatus($"CSVへ書き出しました(フォント{_ledger.Fonts.Count}件)。")
            Catch ex As Exception
                MessageBox.Show($"書き出せませんでした。{vbLf}{ex.Message}", "エラー",
                                MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

    Private Sub OnExportJson(sender As Object, e As EventArgs)
        Using dialog As New SaveFileDialog With {
            .Filter = "台帳JSON (*.json)|*.json",
            .FileName = $"font-ledger-{DateTime.Now:yyyyMMdd}.json"}
            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                File.WriteAllText(dialog.FileName, LedgerStore.SerializeLedger(_ledger),
                                  New System.Text.UTF8Encoding(False))
                SetStatus($"JSONへ書き出しました(フォント{_ledger.Fonts.Count}件、作品{_ledger.Works.Count}件)。")
            Catch ex As Exception
                MessageBox.Show($"書き出せませんでした。{vbLf}{ex.Message}", "エラー",
                                MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

    ''' <summary>CSV/JSONから未登録フォントだけを追加する(既存の条件記録は上書きしない)。</summary>
    Private Sub OnImportLedgerFile(sender As Object, e As EventArgs)
        Using dialog As New OpenFileDialog With {
            .Title = "読み込むCSV/JSONを選ぶ",
            .Filter = "台帳ファイル (*.csv;*.json)|*.csv;*.json|すべてのファイル (*.*)|*.*"}
            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                Dim text = File.ReadAllText(dialog.FileName, System.Text.Encoding.UTF8)
                Dim candidates As List(Of FontEntry)
                If dialog.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) Then
                    Dim imported = LedgerStore.DeserializeLedger(text)
                    If imported Is Nothing Then
                        MessageBox.Show("台帳JSONとして読み込めませんでした。", "エラー",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return
                    End If
                    candidates = imported.Fonts
                Else
                    candidates = LedgerExport.ImportCsvFonts(text)
                End If
                If candidates.Count = 0 Then
                    MessageBox.Show("読み込めるフォント行がありませんでした。", "フォント台帳工房",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Return
                End If
                Dim outcome = LedgerExport.AddMissingFonts(_ledger, candidates)
                SaveLedgerData(showMessage:=False)
                RefreshAll()
                SetStatus($"読み込み完了: {outcome.Item1}件追加、{outcome.Item2}件は登録済みのため見送り(既存の条件記録は上書きしていません)。")
            Catch ex As Exception
                MessageBox.Show($"読み込めませんでした。{vbLf}{ex.Message}", "エラー",
                                MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

    Private Sub OnCopyCredit(sender As Object, e As EventArgs)
        If String.IsNullOrWhiteSpace(_creditText.Text) Then Return
        Clipboard.SetText(_creditText.Text)
        SetStatus("クレジット文をコピーしました。")
    End Sub

    Private Sub OnSaveCredit(sender As Object, e As EventArgs)
        If String.IsNullOrWhiteSpace(_creditText.Text) Then Return
        Using dialog As New SaveFileDialog With {
            .Filter = "テキスト (*.txt)|*.txt", .FileName = "credit.txt"}
            If dialog.ShowDialog(Me) = DialogResult.OK Then
                File.WriteAllText(dialog.FileName, _creditText.Text,
                                  New System.Text.UTF8Encoding(True))
                SetStatus("クレジット文を保存しました。")
            End If
        End Using
    End Sub

    Private Sub OnProNotice(sender As Object, e As EventArgs)
        MessageBox.Show(
            "有料版では次の機能が使えます。" & vbLf & vbLf &
            "・作品別の一括クレジット生成" & vbLf &
            "・条件確認日の期限リマインド" & vbLf &
            "・複数PC間の台帳同期用書き出し/読み込み" & vbLf &
            "・未確認フォントの定期レポート" & vbLf &
            "・取得時点の証跡保管とZIP一括バックアップ" & vbLf &
            "・インストール済みフォント一括取り込みと作者・ライセンス情報の自動入力" & vbLf &
            "・作品プロジェクト単位で必須クレジットだけを生成" & vbLf & vbLf &
            "無料版で記録した台帳は有料版でもそのまま使えます。",
            "有料版の案内", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Class FontListItem
        Public ReadOnly Font As FontEntry
        Private ReadOnly _label As String
        Public Sub New(font As FontEntry, label As String)
            Me.Font = font
            _label = label
        End Sub
        Public Overrides Function ToString() As String
            Return _label
        End Function
    End Class

    Private Class WorkListItem
        Public ReadOnly Work As WorkEntry
        Private ReadOnly _label As String
        Public Sub New(work As WorkEntry, label As String)
            Me.Work = work
            _label = label
        End Sub
        Public Overrides Function ToString() As String
            Return _label
        End Function
    End Class
End Class

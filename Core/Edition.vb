' 無料版/有料版の出し分け(無料版ビルド)。
' 無料版: フォント一覧(インストール済み/ファイル)と条件記録、作品紐付け、
' クレジット文生成、未確認警告。
' 有料版(BOOTHで販売予定): 作品別の一括クレジット、条件確認日の期限
' リマインド、複数PC間の台帳同期用書き出し/読み込み、未確認フォントの
' 定期レポート。
' 有料版の実装はこのリポジトリには含まれず、無料版では案内表示のみ行う。
' 版はビルドで固定され、実行時の切替はない。

Public Enum Edition
    Free = 0
    Pro = 1
End Enum

Public Module EditionGate

    Public ReadOnly Property Current As Edition
        Get
            Return Edition.Free
        End Get
    End Property

    Public ReadOnly Property IsPro As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property DisplayName As String
        Get
            Return "無料版"
        End Get
    End Property

    ' --- 無料版で使えるもの ---
    Public ReadOnly Property CanRecordConditions As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanGenerateCredit As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanLinkWorks As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanMediaCredit As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanExportLedger As Boolean
        Get
            Return True
        End Get
    End Property

    ' --- 有料版のみ(無料版では案内表示だけ) ---
    Public ReadOnly Property CanBulkWorkCredit As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanReminder As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanSyncExportImport As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanUnconfirmedReport As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanEvidenceZip As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanInstalledBulkAutoFill As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanProjectCredit As Boolean
        Get
            Return False
        End Get
    End Property

End Module

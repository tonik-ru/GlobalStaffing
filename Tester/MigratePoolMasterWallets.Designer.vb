<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class MigratePoolMasterWallets
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.Label8 = New System.Windows.Forms.Label()
        Me.txtLog = New System.Windows.Forms.TextBox()
        Me.cbNetwork = New System.Windows.Forms.ComboBox()
        Me.Label6 = New System.Windows.Forms.Label()
        Me.btnRun = New System.Windows.Forms.Button()
        Me.txtMinTxSize = New System.Windows.Forms.TextBox()
        Me.Label3 = New System.Windows.Forms.Label()
        Me.txtTargetWalletsCount = New System.Windows.Forms.TextBox()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.txtFromPoolId = New System.Windows.Forms.TextBox()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.SuspendLayout()
        '
        'Label8
        '
        Me.Label8.AutoSize = True
        Me.Label8.Location = New System.Drawing.Point(8, 129)
        Me.Label8.Name = "Label8"
        Me.Label8.Size = New System.Drawing.Size(40, 20)
        Me.Label8.TabIndex = 35
        Me.Label8.Text = "Log:"
        '
        'txtLog
        '
        Me.txtLog.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) _
            Or System.Windows.Forms.AnchorStyles.Left) _
            Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.txtLog.Location = New System.Drawing.Point(12, 152)
        Me.txtLog.Multiline = True
        Me.txtLog.Name = "txtLog"
        Me.txtLog.ReadOnly = True
        Me.txtLog.Size = New System.Drawing.Size(787, 314)
        Me.txtLog.TabIndex = 34
        '
        'cbNetwork
        '
        Me.cbNetwork.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cbNetwork.FormattingEnabled = True
        Me.cbNetwork.Items.AddRange(New Object() {"None", "Exchange", "Monero"})
        Me.cbNetwork.Location = New System.Drawing.Point(176, 70)
        Me.cbNetwork.Name = "cbNetwork"
        Me.cbNetwork.Size = New System.Drawing.Size(161, 28)
        Me.cbNetwork.TabIndex = 33
        '
        'Label6
        '
        Me.Label6.AutoSize = True
        Me.Label6.Location = New System.Drawing.Point(12, 70)
        Me.Label6.Name = "Label6"
        Me.Label6.Size = New System.Drawing.Size(71, 20)
        Me.Label6.TabIndex = 32
        Me.Label6.Text = "Network:"
        '
        'btnRun
        '
        Me.btnRun.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnRun.Location = New System.Drawing.Point(686, 479)
        Me.btnRun.Name = "btnRun"
        Me.btnRun.Size = New System.Drawing.Size(113, 37)
        Me.btnRun.TabIndex = 31
        Me.btnRun.Text = "Run"
        Me.btnRun.UseVisualStyleBackColor = True
        '
        'txtMinTxSize
        '
        Me.txtMinTxSize.Location = New System.Drawing.Point(176, 104)
        Me.txtMinTxSize.Name = "txtMinTxSize"
        Me.txtMinTxSize.Size = New System.Drawing.Size(161, 26)
        Me.txtMinTxSize.TabIndex = 24
        Me.txtMinTxSize.Text = "50000"
        Me.txtMinTxSize.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label3
        '
        Me.Label3.AutoSize = True
        Me.Label3.Location = New System.Drawing.Point(12, 107)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(129, 20)
        Me.Label3.TabIndex = 23
        Me.Label3.Text = "Min Tx size USD:"
        '
        'txtTargetWalletsCount
        '
        Me.txtTargetWalletsCount.Location = New System.Drawing.Point(176, 38)
        Me.txtTargetWalletsCount.Name = "txtTargetWalletsCount"
        Me.txtTargetWalletsCount.Size = New System.Drawing.Size(161, 26)
        Me.txtTargetWalletsCount.TabIndex = 22
        Me.txtTargetWalletsCount.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(12, 41)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(109, 20)
        Me.Label2.TabIndex = 21
        Me.Label2.Text = "Wallets count:"
        '
        'txtFromPoolId
        '
        Me.txtFromPoolId.Location = New System.Drawing.Point(176, 6)
        Me.txtFromPoolId.Name = "txtFromPoolId"
        Me.txtFromPoolId.Size = New System.Drawing.Size(161, 26)
        Me.txtFromPoolId.TabIndex = 20
        Me.txtFromPoolId.Text = "1"
        Me.txtFromPoolId.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(12, 9)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(62, 20)
        Me.Label1.TabIndex = 19
        Me.Label1.Text = "Pool Id:"
        '
        'MigratePoolMasterWallets
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(9.0!, 20.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(808, 528)
        Me.Controls.Add(Me.Label8)
        Me.Controls.Add(Me.txtLog)
        Me.Controls.Add(Me.cbNetwork)
        Me.Controls.Add(Me.Label6)
        Me.Controls.Add(Me.btnRun)
        Me.Controls.Add(Me.txtMinTxSize)
        Me.Controls.Add(Me.Label3)
        Me.Controls.Add(Me.txtTargetWalletsCount)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.txtFromPoolId)
        Me.Controls.Add(Me.Label1)
        Me.Name = "MigratePoolMasterWallets"
        Me.Text = "MigratePoolMasterWallets"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label8 As Label
    Friend WithEvents txtLog As TextBox
    Friend WithEvents cbNetwork As ComboBox
    Friend WithEvents Label6 As Label
    Friend WithEvents btnRun As Button
    Friend WithEvents txtMinTxSize As TextBox
    Friend WithEvents Label3 As Label
    Friend WithEvents txtTargetWalletsCount As TextBox
    Friend WithEvents Label2 As Label
    Friend WithEvents txtFromPoolId As TextBox
    Friend WithEvents Label1 As Label
End Class

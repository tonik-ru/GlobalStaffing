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
        Me.txtMaxTxSize = New System.Windows.Forms.TextBox()
        Me.Label4 = New System.Windows.Forms.Label()
        Me.txtDelayMin = New System.Windows.Forms.TextBox()
        Me.Label5 = New System.Windows.Forms.Label()
        Me.txtDelayMax = New System.Windows.Forms.TextBox()
        Me.Label7 = New System.Windows.Forms.Label()
        Me.cbTryNotToOverlap = New System.Windows.Forms.CheckBox()
        Me.SuspendLayout()
        '
        'Label8
        '
        Me.Label8.AutoSize = True
        Me.Label8.Location = New System.Drawing.Point(12, 272)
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
        Me.txtLog.Location = New System.Drawing.Point(12, 295)
        Me.txtLog.Multiline = True
        Me.txtLog.Name = "txtLog"
        Me.txtLog.ReadOnly = True
        Me.txtLog.Size = New System.Drawing.Size(787, 297)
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
        Me.Label6.Location = New System.Drawing.Point(12, 73)
        Me.Label6.Name = "Label6"
        Me.Label6.Size = New System.Drawing.Size(71, 20)
        Me.Label6.TabIndex = 32
        Me.Label6.Text = "Network:"
        '
        'btnRun
        '
        Me.btnRun.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnRun.Location = New System.Drawing.Point(686, 605)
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
        Me.txtMinTxSize.Text = "15000"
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
        'txtMaxTxSize
        '
        Me.txtMaxTxSize.Enabled = False
        Me.txtMaxTxSize.Location = New System.Drawing.Point(176, 136)
        Me.txtMaxTxSize.Name = "txtMaxTxSize"
        Me.txtMaxTxSize.Size = New System.Drawing.Size(161, 26)
        Me.txtMaxTxSize.TabIndex = 37
        Me.txtMaxTxSize.Text = "50000"
        Me.txtMaxTxSize.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label4
        '
        Me.Label4.AutoSize = True
        Me.Label4.Enabled = False
        Me.Label4.Location = New System.Drawing.Point(12, 139)
        Me.Label4.Name = "Label4"
        Me.Label4.Size = New System.Drawing.Size(133, 20)
        Me.Label4.TabIndex = 36
        Me.Label4.Text = "Max Tx size USD:"
        '
        'txtDelayMin
        '
        Me.txtDelayMin.Location = New System.Drawing.Point(176, 168)
        Me.txtDelayMin.Name = "txtDelayMin"
        Me.txtDelayMin.Size = New System.Drawing.Size(161, 26)
        Me.txtDelayMin.TabIndex = 39
        Me.txtDelayMin.Text = "25"
        Me.txtDelayMin.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label5
        '
        Me.Label5.AutoSize = True
        Me.Label5.Location = New System.Drawing.Point(12, 171)
        Me.Label5.Name = "Label5"
        Me.Label5.Size = New System.Drawing.Size(82, 20)
        Me.Label5.TabIndex = 38
        Me.Label5.Text = "Delay min:"
        '
        'txtDelayMax
        '
        Me.txtDelayMax.Location = New System.Drawing.Point(176, 200)
        Me.txtDelayMax.Name = "txtDelayMax"
        Me.txtDelayMax.Size = New System.Drawing.Size(161, 26)
        Me.txtDelayMax.TabIndex = 41
        Me.txtDelayMax.Text = "40"
        Me.txtDelayMax.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label7
        '
        Me.Label7.AutoSize = True
        Me.Label7.Location = New System.Drawing.Point(12, 203)
        Me.Label7.Name = "Label7"
        Me.Label7.Size = New System.Drawing.Size(86, 20)
        Me.Label7.TabIndex = 40
        Me.Label7.Text = "Delay max:"
        '
        'cbTryNotToOverlap
        '
        Me.cbTryNotToOverlap.CheckAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.cbTryNotToOverlap.Location = New System.Drawing.Point(12, 240)
        Me.cbTryNotToOverlap.Name = "cbTryNotToOverlap"
        Me.cbTryNotToOverlap.Size = New System.Drawing.Size(182, 29)
        Me.cbTryNotToOverlap.TabIndex = 42
        Me.cbTryNotToOverlap.Text = "Try not to overlap"
        Me.cbTryNotToOverlap.UseVisualStyleBackColor = True
        '
        'MigratePoolMasterWallets
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(9.0!, 20.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(808, 654)
        Me.Controls.Add(Me.cbTryNotToOverlap)
        Me.Controls.Add(Me.txtDelayMax)
        Me.Controls.Add(Me.Label7)
        Me.Controls.Add(Me.txtDelayMin)
        Me.Controls.Add(Me.Label5)
        Me.Controls.Add(Me.txtMaxTxSize)
        Me.Controls.Add(Me.Label4)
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
    Friend WithEvents txtMaxTxSize As TextBox
    Friend WithEvents Label4 As Label
    Friend WithEvents txtDelayMin As TextBox
    Friend WithEvents Label5 As Label
    Friend WithEvents txtDelayMax As TextBox
    Friend WithEvents Label7 As Label
    Friend WithEvents cbTryNotToOverlap As CheckBox
End Class

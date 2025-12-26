<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Form1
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
        Me.SplitContainer1 = New System.Windows.Forms.SplitContainer()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.cboLooseInter = New System.Windows.Forms.ComboBox()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.cboLoose = New System.Windows.Forms.ComboBox()
        Me.btnLooseBalance = New System.Windows.Forms.Button()
        Me.chkAdjust = New System.Windows.Forms.CheckBox()
        Me.btnEtherscan = New System.Windows.Forms.Button()
        Me.btnAddGasWallet = New System.Windows.Forms.Button()
        Me.btnInitialMint = New System.Windows.Forms.Button()
        Me.btnAdjustLedger = New System.Windows.Forms.Button()
        Me.btnCheckLedger = New System.Windows.Forms.Button()
        Me.txtLog = New System.Windows.Forms.TextBox()
        Me.bw_CheckLedger = New System.ComponentModel.BackgroundWorker()
        Me.bw_AdjustLedger = New System.ComponentModel.BackgroundWorker()
        Me.bw_LooseBalance = New System.ComponentModel.BackgroundWorker()
        Me.bw_InitialMint = New System.ComponentModel.BackgroundWorker()
        CType(Me.SplitContainer1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SplitContainer1.Panel1.SuspendLayout()
        Me.SplitContainer1.Panel2.SuspendLayout()
        Me.SplitContainer1.SuspendLayout()
        Me.SuspendLayout()
        '
        'SplitContainer1
        '
        Me.SplitContainer1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.SplitContainer1.FixedPanel = System.Windows.Forms.FixedPanel.Panel1
        Me.SplitContainer1.Location = New System.Drawing.Point(0, 0)
        Me.SplitContainer1.Margin = New System.Windows.Forms.Padding(4)
        Me.SplitContainer1.Name = "SplitContainer1"
        '
        'SplitContainer1.Panel1
        '
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label2)
        Me.SplitContainer1.Panel1.Controls.Add(Me.cboLooseInter)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label1)
        Me.SplitContainer1.Panel1.Controls.Add(Me.cboLoose)
        Me.SplitContainer1.Panel1.Controls.Add(Me.btnLooseBalance)
        Me.SplitContainer1.Panel1.Controls.Add(Me.chkAdjust)
        Me.SplitContainer1.Panel1.Controls.Add(Me.btnEtherscan)
        Me.SplitContainer1.Panel1.Controls.Add(Me.btnAddGasWallet)
        Me.SplitContainer1.Panel1.Controls.Add(Me.btnInitialMint)
        Me.SplitContainer1.Panel1.Controls.Add(Me.btnAdjustLedger)
        Me.SplitContainer1.Panel1.Controls.Add(Me.btnCheckLedger)
        '
        'SplitContainer1.Panel2
        '
        Me.SplitContainer1.Panel2.Controls.Add(Me.txtLog)
        Me.SplitContainer1.Size = New System.Drawing.Size(943, 729)
        Me.SplitContainer1.SplitterDistance = 202
        Me.SplitContainer1.SplitterWidth = 11
        Me.SplitContainer1.TabIndex = 0
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(24, 471)
        Me.Label2.Margin = New System.Windows.Forms.Padding(5, 0, 5, 0)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(221, 25)
        Me.Label2.TabIndex = 6
        Me.Label2.Text = "Inter GAS Transfer To"
        '
        'cboLooseInter
        '
        Me.cboLooseInter.FormattingEnabled = True
        Me.cboLooseInter.Location = New System.Drawing.Point(24, 502)
        Me.cboLooseInter.Margin = New System.Windows.Forms.Padding(5, 6, 5, 6)
        Me.cboLooseInter.Name = "cboLooseInter"
        Me.cboLooseInter.Size = New System.Drawing.Size(212, 33)
        Me.cboLooseInter.TabIndex = 5
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(24, 379)
        Me.Label1.Margin = New System.Windows.Forms.Padding(5, 0, 5, 0)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(173, 25)
        Me.Label1.TabIndex = 4
        Me.Label1.Text = "GAS Transfer To"
        '
        'cboLoose
        '
        Me.cboLoose.FormattingEnabled = True
        Me.cboLoose.Location = New System.Drawing.Point(24, 410)
        Me.cboLoose.Margin = New System.Windows.Forms.Padding(5, 6, 5, 6)
        Me.cboLoose.Name = "cboLoose"
        Me.cboLoose.Size = New System.Drawing.Size(212, 33)
        Me.cboLoose.TabIndex = 3
        '
        'btnLooseBalance
        '
        Me.btnLooseBalance.Location = New System.Drawing.Point(24, 331)
        Me.btnLooseBalance.Margin = New System.Windows.Forms.Padding(4)
        Me.btnLooseBalance.Name = "btnLooseBalance"
        Me.btnLooseBalance.Size = New System.Drawing.Size(216, 44)
        Me.btnLooseBalance.TabIndex = 2
        Me.btnLooseBalance.Text = "Loose Balances"
        Me.btnLooseBalance.UseVisualStyleBackColor = True
        '
        'chkAdjust
        '
        Me.chkAdjust.AutoSize = True
        Me.chkAdjust.Checked = True
        Me.chkAdjust.CheckState = System.Windows.Forms.CheckState.Checked
        Me.chkAdjust.Location = New System.Drawing.Point(24, 196)
        Me.chkAdjust.Margin = New System.Windows.Forms.Padding(5, 6, 5, 6)
        Me.chkAdjust.Name = "chkAdjust"
        Me.chkAdjust.Size = New System.Drawing.Size(155, 29)
        Me.chkAdjust.TabIndex = 1
        Me.chkAdjust.Text = "Check Only"
        Me.chkAdjust.UseVisualStyleBackColor = True
        '
        'btnEtherscan
        '
        Me.btnEtherscan.Location = New System.Drawing.Point(24, 611)
        Me.btnEtherscan.Margin = New System.Windows.Forms.Padding(4)
        Me.btnEtherscan.Name = "btnEtherscan"
        Me.btnEtherscan.Size = New System.Drawing.Size(216, 44)
        Me.btnEtherscan.TabIndex = 0
        Me.btnEtherscan.Text = "etherscan.io data"
        Me.btnEtherscan.UseVisualStyleBackColor = True
        '
        'btnAddGasWallet
        '
        Me.btnAddGasWallet.Location = New System.Drawing.Point(24, 559)
        Me.btnAddGasWallet.Margin = New System.Windows.Forms.Padding(4)
        Me.btnAddGasWallet.Name = "btnAddGasWallet"
        Me.btnAddGasWallet.Size = New System.Drawing.Size(216, 44)
        Me.btnAddGasWallet.TabIndex = 0
        Me.btnAddGasWallet.Text = "AddGasWallet"
        Me.btnAddGasWallet.UseVisualStyleBackColor = True
        '
        'btnInitialMint
        '
        Me.btnInitialMint.Location = New System.Drawing.Point(24, 664)
        Me.btnInitialMint.Margin = New System.Windows.Forms.Padding(4)
        Me.btnInitialMint.Name = "btnInitialMint"
        Me.btnInitialMint.Size = New System.Drawing.Size(216, 44)
        Me.btnInitialMint.TabIndex = 0
        Me.btnInitialMint.Text = "Initial Mint"
        Me.btnInitialMint.UseVisualStyleBackColor = True
        '
        'btnAdjustLedger
        '
        Me.btnAdjustLedger.Location = New System.Drawing.Point(24, 142)
        Me.btnAdjustLedger.Margin = New System.Windows.Forms.Padding(4)
        Me.btnAdjustLedger.Name = "btnAdjustLedger"
        Me.btnAdjustLedger.Size = New System.Drawing.Size(216, 44)
        Me.btnAdjustLedger.TabIndex = 0
        Me.btnAdjustLedger.Text = "Adjust Ledger"
        Me.btnAdjustLedger.UseVisualStyleBackColor = True
        '
        'btnCheckLedger
        '
        Me.btnCheckLedger.Location = New System.Drawing.Point(24, 22)
        Me.btnCheckLedger.Margin = New System.Windows.Forms.Padding(4)
        Me.btnCheckLedger.Name = "btnCheckLedger"
        Me.btnCheckLedger.Size = New System.Drawing.Size(216, 44)
        Me.btnCheckLedger.TabIndex = 0
        Me.btnCheckLedger.Text = "Check Ledger"
        Me.btnCheckLedger.UseVisualStyleBackColor = True
        '
        'txtLog
        '
        Me.txtLog.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtLog.Location = New System.Drawing.Point(0, 0)
        Me.txtLog.Margin = New System.Windows.Forms.Padding(4)
        Me.txtLog.Multiline = True
        Me.txtLog.Name = "txtLog"
        Me.txtLog.ReadOnly = True
        Me.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Both
        Me.txtLog.Size = New System.Drawing.Size(730, 729)
        Me.txtLog.TabIndex = 0
        '
        'bw_CheckLedger
        '
        Me.bw_CheckLedger.WorkerReportsProgress = True
        '
        'bw_AdjustLedger
        '
        Me.bw_AdjustLedger.WorkerReportsProgress = True
        '
        'bw_LooseBalance
        '
        Me.bw_LooseBalance.WorkerReportsProgress = True
        '
        'bw_InitialMint
        '
        Me.bw_InitialMint.WorkerReportsProgress = True
        '
        'Form1
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(12.0!, 25.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(943, 729)
        Me.Controls.Add(Me.SplitContainer1)
        Me.Margin = New System.Windows.Forms.Padding(4)
        Me.Name = "Form1"
        Me.Text = "Checker"
        Me.SplitContainer1.Panel1.ResumeLayout(False)
        Me.SplitContainer1.Panel1.PerformLayout()
        Me.SplitContainer1.Panel2.ResumeLayout(False)
        Me.SplitContainer1.Panel2.PerformLayout()
        CType(Me.SplitContainer1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.SplitContainer1.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents SplitContainer1 As SplitContainer
    Friend WithEvents btnCheckLedger As Button
    Friend WithEvents txtLog As TextBox
    Friend WithEvents bw_CheckLedger As System.ComponentModel.BackgroundWorker
    Friend WithEvents btnAdjustLedger As Button
    Friend WithEvents bw_AdjustLedger As System.ComponentModel.BackgroundWorker
    Friend WithEvents chkAdjust As CheckBox
    Friend WithEvents btnLooseBalance As Button
    Friend WithEvents bw_LooseBalance As System.ComponentModel.BackgroundWorker
    Friend WithEvents cboLoose As ComboBox
    Friend WithEvents Label1 As Label
    Friend WithEvents Label2 As Label
    Friend WithEvents cboLooseInter As ComboBox
    Friend WithEvents btnInitialMint As Button
    Friend WithEvents bw_InitialMint As System.ComponentModel.BackgroundWorker
    Friend WithEvents btnEtherscan As Button
    Friend WithEvents btnAddGasWallet As Button
End Class

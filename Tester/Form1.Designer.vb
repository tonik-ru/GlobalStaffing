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
        Me.btnTest = New System.Windows.Forms.Button()
        Me.txtFrom = New System.Windows.Forms.TextBox()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.txtTo = New System.Windows.Forms.TextBox()
        Me.txtRate = New System.Windows.Forms.TextBox()
        Me.Label3 = New System.Windows.Forms.Label()
        Me.btnTest2 = New System.Windows.Forms.Button()
        Me.btnRun = New System.Windows.Forms.Button()
        Me.btnRefund = New System.Windows.Forms.Button()
        Me.Button1 = New System.Windows.Forms.Button()
        Me.txtPrivateKey = New System.Windows.Forms.TextBox()
        Me.txtWallet = New System.Windows.Forms.TextBox()
        Me.Button2 = New System.Windows.Forms.Button()
        Me.Button3 = New System.Windows.Forms.Button()
        Me.txtSecretKeyID = New System.Windows.Forms.TextBox()
        Me.Button5 = New System.Windows.Forms.Button()
        Me.Button4 = New System.Windows.Forms.Button()
        Me.Button6 = New System.Windows.Forms.Button()
        Me.Button7 = New System.Windows.Forms.Button()
        Me.Button8 = New System.Windows.Forms.Button()
        Me.btnBtcRefund = New System.Windows.Forms.Button()
        Me.ButtonCreateApplicant = New System.Windows.Forms.Button()
        Me.btnMintBB = New System.Windows.Forms.Button()
        Me.btnBurnBB = New System.Windows.Forms.Button()
        Me.btnAnalyze = New System.Windows.Forms.Button()
        Me.Button9 = New System.Windows.Forms.Button()
        Me.btnMoveReserves = New System.Windows.Forms.Button()
        Me.btnRefundBB = New System.Windows.Forms.Button()
        Me.btnReplenishGas = New System.Windows.Forms.Button()
        Me.btnMassiveMove = New System.Windows.Forms.Button()
        Me.btnSetExchangeTaskState = New System.Windows.Forms.Button()
        Me.btnSendTransaction = New System.Windows.Forms.Button()
        Me.btnLostTransaction = New System.Windows.Forms.Button()
        Me.SuspendLayout()
        '
        'btnTest
        '
        Me.btnTest.Location = New System.Drawing.Point(24, 21)
        Me.btnTest.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnTest.Name = "btnTest"
        Me.btnTest.Size = New System.Drawing.Size(220, 44)
        Me.btnTest.TabIndex = 0
        Me.btnTest.Text = "Test Get Rate"
        Me.btnTest.UseVisualStyleBackColor = True
        '
        'txtFrom
        '
        Me.txtFrom.Location = New System.Drawing.Point(96, 79)
        Me.txtFrom.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtFrom.Name = "txtFrom"
        Me.txtFrom.Size = New System.Drawing.Size(144, 31)
        Me.txtFrom.TabIndex = 1
        Me.txtFrom.Text = "USDC"
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(24, 85)
        Me.Label1.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(61, 25)
        Me.Label1.TabIndex = 2
        Me.Label1.Text = "From"
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(24, 135)
        Me.Label2.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(37, 25)
        Me.Label2.TabIndex = 4
        Me.Label2.Text = "To"
        '
        'txtTo
        '
        Me.txtTo.Location = New System.Drawing.Point(96, 129)
        Me.txtTo.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtTo.Name = "txtTo"
        Me.txtTo.Size = New System.Drawing.Size(144, 31)
        Me.txtTo.TabIndex = 3
        Me.txtTo.Text = "USD"
        '
        'txtRate
        '
        Me.txtRate.Location = New System.Drawing.Point(96, 179)
        Me.txtRate.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtRate.Name = "txtRate"
        Me.txtRate.ReadOnly = True
        Me.txtRate.Size = New System.Drawing.Size(400, 31)
        Me.txtRate.TabIndex = 3
        '
        'Label3
        '
        Me.Label3.AutoSize = True
        Me.Label3.Location = New System.Drawing.Point(24, 185)
        Me.Label3.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(57, 25)
        Me.Label3.TabIndex = 4
        Me.Label3.Text = "Rate"
        '
        'btnTest2
        '
        Me.btnTest2.Location = New System.Drawing.Point(24, 229)
        Me.btnTest2.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnTest2.Name = "btnTest2"
        Me.btnTest2.Size = New System.Drawing.Size(220, 44)
        Me.btnTest2.TabIndex = 0
        Me.btnTest2.Text = "Test 2"
        Me.btnTest2.UseVisualStyleBackColor = True
        '
        'btnRun
        '
        Me.btnRun.Location = New System.Drawing.Point(280, 21)
        Me.btnRun.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnRun.Name = "btnRun"
        Me.btnRun.Size = New System.Drawing.Size(220, 44)
        Me.btnRun.TabIndex = 0
        Me.btnRun.Text = "Run"
        Me.btnRun.UseVisualStyleBackColor = True
        '
        'btnRefund
        '
        Me.btnRefund.Location = New System.Drawing.Point(24, 285)
        Me.btnRefund.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnRefund.Name = "btnRefund"
        Me.btnRefund.Size = New System.Drawing.Size(220, 44)
        Me.btnRefund.TabIndex = 0
        Me.btnRefund.Text = "Refund"
        Me.btnRefund.UseVisualStyleBackColor = True
        '
        'Button1
        '
        Me.Button1.Location = New System.Drawing.Point(652, 21)
        Me.Button1.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button1.Name = "Button1"
        Me.Button1.Size = New System.Drawing.Size(220, 44)
        Me.Button1.TabIndex = 5
        Me.Button1.Text = "Create Wallet"
        Me.Button1.UseVisualStyleBackColor = True
        '
        'txtPrivateKey
        '
        Me.txtPrivateKey.Location = New System.Drawing.Point(652, 135)
        Me.txtPrivateKey.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtPrivateKey.Name = "txtPrivateKey"
        Me.txtPrivateKey.Size = New System.Drawing.Size(408, 31)
        Me.txtPrivateKey.TabIndex = 6
        '
        'txtWallet
        '
        Me.txtWallet.Location = New System.Drawing.Point(652, 85)
        Me.txtWallet.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtWallet.Name = "txtWallet"
        Me.txtWallet.Size = New System.Drawing.Size(408, 31)
        Me.txtWallet.TabIndex = 7
        '
        'Button2
        '
        Me.Button2.Location = New System.Drawing.Point(24, 340)
        Me.Button2.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button2.Name = "Button2"
        Me.Button2.Size = New System.Drawing.Size(220, 44)
        Me.Button2.TabIndex = 8
        Me.Button2.Text = "PDF Invoice"
        Me.Button2.UseVisualStyleBackColor = True
        '
        'Button3
        '
        Me.Button3.Location = New System.Drawing.Point(652, 288)
        Me.Button3.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button3.Name = "Button3"
        Me.Button3.Size = New System.Drawing.Size(220, 44)
        Me.Button3.TabIndex = 9
        Me.Button3.Text = "Get Private Key"
        Me.Button3.UseVisualStyleBackColor = True
        '
        'txtSecretKeyID
        '
        Me.txtSecretKeyID.Location = New System.Drawing.Point(652, 344)
        Me.txtSecretKeyID.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtSecretKeyID.Name = "txtSecretKeyID"
        Me.txtSecretKeyID.Size = New System.Drawing.Size(408, 31)
        Me.txtSecretKeyID.TabIndex = 10
        '
        'Button5
        '
        Me.Button5.Location = New System.Drawing.Point(884, 288)
        Me.Button5.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button5.Name = "Button5"
        Me.Button5.Size = New System.Drawing.Size(220, 44)
        Me.Button5.TabIndex = 12
        Me.Button5.Text = "Set Private Key"
        Me.Button5.UseVisualStyleBackColor = True
        '
        'Button4
        '
        Me.Button4.Location = New System.Drawing.Point(24, 396)
        Me.Button4.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button4.Name = "Button4"
        Me.Button4.Size = New System.Drawing.Size(220, 44)
        Me.Button4.TabIndex = 13
        Me.Button4.Text = "IP Fraud Score"
        Me.Button4.UseVisualStyleBackColor = True
        '
        'Button6
        '
        Me.Button6.Location = New System.Drawing.Point(24, 452)
        Me.Button6.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button6.Name = "Button6"
        Me.Button6.Size = New System.Drawing.Size(220, 44)
        Me.Button6.TabIndex = 14
        Me.Button6.Text = "Email Check"
        Me.Button6.UseVisualStyleBackColor = True
        '
        'Button7
        '
        Me.Button7.Location = New System.Drawing.Point(652, 452)
        Me.Button7.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button7.Name = "Button7"
        Me.Button7.Size = New System.Drawing.Size(220, 44)
        Me.Button7.TabIndex = 15
        Me.Button7.Text = "Send RighSignature"
        Me.Button7.UseVisualStyleBackColor = True
        '
        'Button8
        '
        Me.Button8.Location = New System.Drawing.Point(884, 452)
        Me.Button8.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button8.Name = "Button8"
        Me.Button8.Size = New System.Drawing.Size(220, 44)
        Me.Button8.TabIndex = 16
        Me.Button8.Text = "CloudFlare"
        Me.Button8.UseVisualStyleBackColor = True
        '
        'btnBtcRefund
        '
        Me.btnBtcRefund.Location = New System.Drawing.Point(276, 285)
        Me.btnBtcRefund.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnBtcRefund.Name = "btnBtcRefund"
        Me.btnBtcRefund.Size = New System.Drawing.Size(220, 44)
        Me.btnBtcRefund.TabIndex = 0
        Me.btnBtcRefund.Text = "BTC Refund"
        Me.btnBtcRefund.UseVisualStyleBackColor = True
        '
        'ButtonCreateApplicant
        '
        Me.ButtonCreateApplicant.Location = New System.Drawing.Point(652, 529)
        Me.ButtonCreateApplicant.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.ButtonCreateApplicant.Name = "ButtonCreateApplicant"
        Me.ButtonCreateApplicant.Size = New System.Drawing.Size(292, 44)
        Me.ButtonCreateApplicant.TabIndex = 17
        Me.ButtonCreateApplicant.Text = "SumSub CreateApplicant"
        Me.ButtonCreateApplicant.UseVisualStyleBackColor = True
        '
        'btnMintBB
        '
        Me.btnMintBB.Location = New System.Drawing.Point(276, 396)
        Me.btnMintBB.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnMintBB.Name = "btnMintBB"
        Me.btnMintBB.Size = New System.Drawing.Size(220, 44)
        Me.btnMintBB.TabIndex = 0
        Me.btnMintBB.Text = "Mint BB"
        Me.btnMintBB.UseVisualStyleBackColor = True
        '
        'btnBurnBB
        '
        Me.btnBurnBB.Location = New System.Drawing.Point(276, 452)
        Me.btnBurnBB.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnBurnBB.Name = "btnBurnBB"
        Me.btnBurnBB.Size = New System.Drawing.Size(220, 44)
        Me.btnBurnBB.TabIndex = 0
        Me.btnBurnBB.Text = "Burn BB"
        Me.btnBurnBB.UseVisualStyleBackColor = True
        '
        'btnAnalyze
        '
        Me.btnAnalyze.Location = New System.Drawing.Point(276, 229)
        Me.btnAnalyze.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnAnalyze.Name = "btnAnalyze"
        Me.btnAnalyze.Size = New System.Drawing.Size(220, 44)
        Me.btnAnalyze.TabIndex = 0
        Me.btnAnalyze.Text = "Analyze"
        Me.btnAnalyze.UseVisualStyleBackColor = True
        '
        'Button9
        '
        Me.Button9.Location = New System.Drawing.Point(956, 529)
        Me.Button9.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button9.Name = "Button9"
        Me.Button9.Size = New System.Drawing.Size(148, 44)
        Me.Button9.TabIndex = 18
        Me.Button9.Text = "JSON"
        Me.Button9.UseVisualStyleBackColor = True
        '
        'btnMoveReserves
        '
        Me.btnMoveReserves.Location = New System.Drawing.Point(24, 509)
        Me.btnMoveReserves.Margin = New System.Windows.Forms.Padding(4)
        Me.btnMoveReserves.Name = "btnMoveReserves"
        Me.btnMoveReserves.Size = New System.Drawing.Size(220, 44)
        Me.btnMoveReserves.TabIndex = 19
        Me.btnMoveReserves.Text = "Migrate from WYRE"
        Me.btnMoveReserves.UseVisualStyleBackColor = True
        '
        'btnRefundBB
        '
        Me.btnRefundBB.Location = New System.Drawing.Point(276, 509)
        Me.btnRefundBB.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnRefundBB.Name = "btnRefundBB"
        Me.btnRefundBB.Size = New System.Drawing.Size(220, 44)
        Me.btnRefundBB.TabIndex = 0
        Me.btnRefundBB.Text = "Refund BB"
        Me.btnRefundBB.UseVisualStyleBackColor = True
        '
        'btnReplenishGas
        '
        Me.btnReplenishGas.Location = New System.Drawing.Point(276, 340)
        Me.btnReplenishGas.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnReplenishGas.Name = "btnReplenishGas"
        Me.btnReplenishGas.Size = New System.Drawing.Size(220, 44)
        Me.btnReplenishGas.TabIndex = 0
        Me.btnReplenishGas.Text = "Replenish Gas"
        Me.btnReplenishGas.UseVisualStyleBackColor = True
        '
        'btnMassiveMove
        '
        Me.btnMassiveMove.Location = New System.Drawing.Point(24, 566)
        Me.btnMassiveMove.Margin = New System.Windows.Forms.Padding(4)
        Me.btnMassiveMove.Name = "btnMassiveMove"
        Me.btnMassiveMove.Size = New System.Drawing.Size(220, 44)
        Me.btnMassiveMove.TabIndex = 19
        Me.btnMassiveMove.Text = "Massive Move"
        Me.btnMassiveMove.UseVisualStyleBackColor = True
        '
        'btnSetExchangeTaskState
        '
        Me.btnSetExchangeTaskState.Location = New System.Drawing.Point(276, 566)
        Me.btnSetExchangeTaskState.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnSetExchangeTaskState.Name = "btnSetExchangeTaskState"
        Me.btnSetExchangeTaskState.Size = New System.Drawing.Size(220, 44)
        Me.btnSetExchangeTaskState.TabIndex = 20
        Me.btnSetExchangeTaskState.Text = "SetExchageTaskState"
        Me.btnSetExchangeTaskState.UseVisualStyleBackColor = True
        '
        'btnSendTransaction
        '
        Me.btnSendTransaction.Location = New System.Drawing.Point(652, 229)
        Me.btnSendTransaction.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnSendTransaction.Name = "btnSendTransaction"
        Me.btnSendTransaction.Size = New System.Drawing.Size(220, 44)
        Me.btnSendTransaction.TabIndex = 0
        Me.btnSendTransaction.Text = "Send Transaction"
        Me.btnSendTransaction.UseVisualStyleBackColor = True
        '
        'btnLostTransaction
        '
        Me.btnLostTransaction.Location = New System.Drawing.Point(884, 229)
        Me.btnLostTransaction.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnLostTransaction.Name = "btnLostTransaction"
        Me.btnLostTransaction.Size = New System.Drawing.Size(220, 44)
        Me.btnLostTransaction.TabIndex = 0
        Me.btnLostTransaction.Text = "Lost Transaction"
        Me.btnLostTransaction.UseVisualStyleBackColor = True
        '
        'Form1
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(12.0!, 25.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1156, 636)
        Me.Controls.Add(Me.btnSetExchangeTaskState)
        Me.Controls.Add(Me.btnMassiveMove)
        Me.Controls.Add(Me.btnMoveReserves)
        Me.Controls.Add(Me.Button9)
        Me.Controls.Add(Me.ButtonCreateApplicant)
        Me.Controls.Add(Me.Button8)
        Me.Controls.Add(Me.Button7)
        Me.Controls.Add(Me.Button6)
        Me.Controls.Add(Me.Button4)
        Me.Controls.Add(Me.Button5)
        Me.Controls.Add(Me.txtSecretKeyID)
        Me.Controls.Add(Me.Button3)
        Me.Controls.Add(Me.Button2)
        Me.Controls.Add(Me.txtWallet)
        Me.Controls.Add(Me.txtPrivateKey)
        Me.Controls.Add(Me.Button1)
        Me.Controls.Add(Me.Label3)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.txtRate)
        Me.Controls.Add(Me.txtTo)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.txtFrom)
        Me.Controls.Add(Me.btnRun)
        Me.Controls.Add(Me.btnBtcRefund)
        Me.Controls.Add(Me.btnRefund)
        Me.Controls.Add(Me.btnRefundBB)
        Me.Controls.Add(Me.btnBurnBB)
        Me.Controls.Add(Me.btnReplenishGas)
        Me.Controls.Add(Me.btnMintBB)
        Me.Controls.Add(Me.btnAnalyze)
        Me.Controls.Add(Me.btnLostTransaction)
        Me.Controls.Add(Me.btnSendTransaction)
        Me.Controls.Add(Me.btnTest2)
        Me.Controls.Add(Me.btnTest)
        Me.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Name = "Form1"
        Me.Text = "GS Tester"
        Me.ResumeLayout(false)
        Me.PerformLayout

End Sub

    Friend WithEvents btnTest As Button
    Friend WithEvents txtFrom As TextBox
    Friend WithEvents Label1 As Label
    Friend WithEvents Label2 As Label
    Friend WithEvents txtTo As TextBox
    Friend WithEvents txtRate As TextBox
    Friend WithEvents Label3 As Label
    Friend WithEvents btnTest2 As Button
    Friend WithEvents btnRun As Button
    Friend WithEvents btnRefund As Button
    Friend WithEvents Button1 As Button
    Friend WithEvents txtPrivateKey As TextBox
    Friend WithEvents txtWallet As TextBox
    Friend WithEvents Button2 As Button
    Friend WithEvents Button3 As Button
    Friend WithEvents txtSecretKeyID As TextBox
    Friend WithEvents Button5 As Button
    Friend WithEvents Button4 As Button
    Friend WithEvents Button6 As Button
    Friend WithEvents Button7 As Button
    Friend WithEvents Button8 As Button
    Friend WithEvents btnBtcRefund As Button
    Friend WithEvents ButtonCreateApplicant As Button
    Friend WithEvents btnMintBB As Button
    Friend WithEvents btnBurnBB As Button
    Friend WithEvents btnAnalyze As Button
    Friend WithEvents Button9 As Button
    Friend WithEvents btnMoveReserves As Button
    Friend WithEvents btnRefundBB As Button
    Friend WithEvents btnReplenishGas As Button
    Friend WithEvents btnMassiveMove As Button
    Friend WithEvents btnSetExchangeTaskState As Button
    Friend WithEvents btnSendTransaction As Button
    Friend WithEvents btnLostTransaction As Button
End Class

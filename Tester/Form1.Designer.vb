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
        Me.btnInitReserves = New System.Windows.Forms.Button()
        Me.btnRefundBB = New System.Windows.Forms.Button()
        Me.btnReplenishGas = New System.Windows.Forms.Button()
        Me.SuspendLayout()
        '
        'btnTest
        '
        Me.btnTest.Location = New System.Drawing.Point(22, 20)
        Me.btnTest.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnTest.Name = "btnTest"
        Me.btnTest.Size = New System.Drawing.Size(202, 42)
        Me.btnTest.TabIndex = 0
        Me.btnTest.Text = "Test Get Rate"
        Me.btnTest.UseVisualStyleBackColor = True
        '
        'txtFrom
        '
        Me.txtFrom.Location = New System.Drawing.Point(88, 76)
        Me.txtFrom.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtFrom.Name = "txtFrom"
        Me.txtFrom.Size = New System.Drawing.Size(132, 29)
        Me.txtFrom.TabIndex = 1
        Me.txtFrom.Text = "USDC"
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(22, 82)
        Me.Label1.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(57, 25)
        Me.Label1.TabIndex = 2
        Me.Label1.Text = "From"
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(22, 130)
        Me.Label2.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(36, 25)
        Me.Label2.TabIndex = 4
        Me.Label2.Text = "To"
        '
        'txtTo
        '
        Me.txtTo.Location = New System.Drawing.Point(88, 124)
        Me.txtTo.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtTo.Name = "txtTo"
        Me.txtTo.Size = New System.Drawing.Size(132, 29)
        Me.txtTo.TabIndex = 3
        Me.txtTo.Text = "USD"
        '
        'txtRate
        '
        Me.txtRate.Location = New System.Drawing.Point(88, 172)
        Me.txtRate.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtRate.Name = "txtRate"
        Me.txtRate.ReadOnly = True
        Me.txtRate.Size = New System.Drawing.Size(367, 29)
        Me.txtRate.TabIndex = 3
        '
        'Label3
        '
        Me.Label3.AutoSize = True
        Me.Label3.Location = New System.Drawing.Point(22, 178)
        Me.Label3.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(52, 25)
        Me.Label3.TabIndex = 4
        Me.Label3.Text = "Rate"
        '
        'btnTest2
        '
        Me.btnTest2.Location = New System.Drawing.Point(22, 220)
        Me.btnTest2.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnTest2.Name = "btnTest2"
        Me.btnTest2.Size = New System.Drawing.Size(202, 42)
        Me.btnTest2.TabIndex = 0
        Me.btnTest2.Text = "Test 2"
        Me.btnTest2.UseVisualStyleBackColor = True
        '
        'btnRun
        '
        Me.btnRun.Location = New System.Drawing.Point(257, 20)
        Me.btnRun.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnRun.Name = "btnRun"
        Me.btnRun.Size = New System.Drawing.Size(202, 42)
        Me.btnRun.TabIndex = 0
        Me.btnRun.Text = "Run"
        Me.btnRun.UseVisualStyleBackColor = True
        '
        'btnRefund
        '
        Me.btnRefund.Location = New System.Drawing.Point(22, 274)
        Me.btnRefund.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnRefund.Name = "btnRefund"
        Me.btnRefund.Size = New System.Drawing.Size(202, 42)
        Me.btnRefund.TabIndex = 0
        Me.btnRefund.Text = "Refund"
        Me.btnRefund.UseVisualStyleBackColor = True
        '
        'Button1
        '
        Me.Button1.Location = New System.Drawing.Point(598, 20)
        Me.Button1.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button1.Name = "Button1"
        Me.Button1.Size = New System.Drawing.Size(202, 42)
        Me.Button1.TabIndex = 5
        Me.Button1.Text = "Create Wallet"
        Me.Button1.UseVisualStyleBackColor = True
        '
        'txtPrivateKey
        '
        Me.txtPrivateKey.Location = New System.Drawing.Point(598, 130)
        Me.txtPrivateKey.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtPrivateKey.Name = "txtPrivateKey"
        Me.txtPrivateKey.Size = New System.Drawing.Size(374, 29)
        Me.txtPrivateKey.TabIndex = 6
        '
        'txtWallet
        '
        Me.txtWallet.Location = New System.Drawing.Point(598, 82)
        Me.txtWallet.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtWallet.Name = "txtWallet"
        Me.txtWallet.Size = New System.Drawing.Size(374, 29)
        Me.txtWallet.TabIndex = 7
        '
        'Button2
        '
        Me.Button2.Location = New System.Drawing.Point(22, 326)
        Me.Button2.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button2.Name = "Button2"
        Me.Button2.Size = New System.Drawing.Size(202, 42)
        Me.Button2.TabIndex = 8
        Me.Button2.Text = "PDF Invoice"
        Me.Button2.UseVisualStyleBackColor = True
        '
        'Button3
        '
        Me.Button3.Location = New System.Drawing.Point(598, 276)
        Me.Button3.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button3.Name = "Button3"
        Me.Button3.Size = New System.Drawing.Size(202, 42)
        Me.Button3.TabIndex = 9
        Me.Button3.Text = "Get Private Key"
        Me.Button3.UseVisualStyleBackColor = True
        '
        'txtSecretKeyID
        '
        Me.txtSecretKeyID.Location = New System.Drawing.Point(598, 330)
        Me.txtSecretKeyID.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.txtSecretKeyID.Name = "txtSecretKeyID"
        Me.txtSecretKeyID.Size = New System.Drawing.Size(374, 29)
        Me.txtSecretKeyID.TabIndex = 10
        '
        'Button5
        '
        Me.Button5.Location = New System.Drawing.Point(810, 276)
        Me.Button5.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button5.Name = "Button5"
        Me.Button5.Size = New System.Drawing.Size(202, 42)
        Me.Button5.TabIndex = 12
        Me.Button5.Text = "Set Private Key"
        Me.Button5.UseVisualStyleBackColor = True
        '
        'Button4
        '
        Me.Button4.Location = New System.Drawing.Point(22, 380)
        Me.Button4.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button4.Name = "Button4"
        Me.Button4.Size = New System.Drawing.Size(202, 42)
        Me.Button4.TabIndex = 13
        Me.Button4.Text = "IP Fraud Score"
        Me.Button4.UseVisualStyleBackColor = True
        '
        'Button6
        '
        Me.Button6.Location = New System.Drawing.Point(22, 434)
        Me.Button6.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button6.Name = "Button6"
        Me.Button6.Size = New System.Drawing.Size(202, 42)
        Me.Button6.TabIndex = 14
        Me.Button6.Text = "Email Check"
        Me.Button6.UseVisualStyleBackColor = True
        '
        'Button7
        '
        Me.Button7.Location = New System.Drawing.Point(598, 434)
        Me.Button7.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button7.Name = "Button7"
        Me.Button7.Size = New System.Drawing.Size(202, 42)
        Me.Button7.TabIndex = 15
        Me.Button7.Text = "Send RighSignature"
        Me.Button7.UseVisualStyleBackColor = True
        '
        'Button8
        '
        Me.Button8.Location = New System.Drawing.Point(810, 434)
        Me.Button8.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button8.Name = "Button8"
        Me.Button8.Size = New System.Drawing.Size(202, 42)
        Me.Button8.TabIndex = 16
        Me.Button8.Text = "CloudFlare"
        Me.Button8.UseVisualStyleBackColor = True
        '
        'btnBtcRefund
        '
        Me.btnBtcRefund.Location = New System.Drawing.Point(253, 274)
        Me.btnBtcRefund.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnBtcRefund.Name = "btnBtcRefund"
        Me.btnBtcRefund.Size = New System.Drawing.Size(202, 42)
        Me.btnBtcRefund.TabIndex = 0
        Me.btnBtcRefund.Text = "BTC Refund"
        Me.btnBtcRefund.UseVisualStyleBackColor = True
        '
        'ButtonCreateApplicant
        '
        Me.ButtonCreateApplicant.Location = New System.Drawing.Point(598, 508)
        Me.ButtonCreateApplicant.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.ButtonCreateApplicant.Name = "ButtonCreateApplicant"
        Me.ButtonCreateApplicant.Size = New System.Drawing.Size(268, 42)
        Me.ButtonCreateApplicant.TabIndex = 17
        Me.ButtonCreateApplicant.Text = "SumSub CreateApplicant"
        Me.ButtonCreateApplicant.UseVisualStyleBackColor = True
        '
        'btnMintBB
        '
        Me.btnMintBB.Location = New System.Drawing.Point(253, 380)
        Me.btnMintBB.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnMintBB.Name = "btnMintBB"
        Me.btnMintBB.Size = New System.Drawing.Size(202, 42)
        Me.btnMintBB.TabIndex = 0
        Me.btnMintBB.Text = "Mint BB"
        Me.btnMintBB.UseVisualStyleBackColor = True
        '
        'btnBurnBB
        '
        Me.btnBurnBB.Location = New System.Drawing.Point(253, 434)
        Me.btnBurnBB.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnBurnBB.Name = "btnBurnBB"
        Me.btnBurnBB.Size = New System.Drawing.Size(202, 42)
        Me.btnBurnBB.TabIndex = 0
        Me.btnBurnBB.Text = "Burn BB"
        Me.btnBurnBB.UseVisualStyleBackColor = True
        '
        'btnAnalyze
        '
        Me.btnAnalyze.Location = New System.Drawing.Point(253, 220)
        Me.btnAnalyze.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnAnalyze.Name = "btnAnalyze"
        Me.btnAnalyze.Size = New System.Drawing.Size(202, 42)
        Me.btnAnalyze.TabIndex = 0
        Me.btnAnalyze.Text = "Analyze"
        Me.btnAnalyze.UseVisualStyleBackColor = True
        '
        'Button9
        '
        Me.Button9.Location = New System.Drawing.Point(876, 508)
        Me.Button9.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.Button9.Name = "Button9"
        Me.Button9.Size = New System.Drawing.Size(136, 42)
        Me.Button9.TabIndex = 18
        Me.Button9.Text = "JSON"
        Me.Button9.UseVisualStyleBackColor = True
        '
        'btnInitReserves
        '
        Me.btnInitReserves.Location = New System.Drawing.Point(22, 488)
        Me.btnInitReserves.Margin = New System.Windows.Forms.Padding(4)
        Me.btnInitReserves.Name = "btnInitReserves"
        Me.btnInitReserves.Size = New System.Drawing.Size(202, 42)
        Me.btnInitReserves.TabIndex = 19
        Me.btnInitReserves.Text = "Init Reserves"
        Me.btnInitReserves.UseVisualStyleBackColor = True
        '
        'btnRefundBB
        '
        Me.btnRefundBB.Location = New System.Drawing.Point(253, 488)
        Me.btnRefundBB.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnRefundBB.Name = "btnRefundBB"
        Me.btnRefundBB.Size = New System.Drawing.Size(202, 42)
        Me.btnRefundBB.TabIndex = 0
        Me.btnRefundBB.Text = "Refund BB"
        Me.btnRefundBB.UseVisualStyleBackColor = True
        '
        'btnReplenishGas
        '
        Me.btnReplenishGas.Location = New System.Drawing.Point(253, 326)
        Me.btnReplenishGas.Margin = New System.Windows.Forms.Padding(4, 6, 4, 6)
        Me.btnReplenishGas.Name = "btnReplenishGas"
        Me.btnReplenishGas.Size = New System.Drawing.Size(202, 42)
        Me.btnReplenishGas.TabIndex = 0
        Me.btnReplenishGas.Text = "Replenish Gas"
        Me.btnReplenishGas.UseVisualStyleBackColor = True
        '
        'Form1
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(11.0!, 24.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1060, 572)
        Me.Controls.Add(Me.btnInitReserves)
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
    Friend WithEvents btnInitReserves As Button
    Friend WithEvents btnRefundBB As Button
    Friend WithEvents btnReplenishGas As Button
End Class

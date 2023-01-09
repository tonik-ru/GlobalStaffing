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
        Me.SuspendLayout()
        '
        'btnTest
        '
        Me.btnTest.Location = New System.Drawing.Point(18, 17)
        Me.btnTest.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnTest.Name = "btnTest"
        Me.btnTest.Size = New System.Drawing.Size(165, 35)
        Me.btnTest.TabIndex = 0
        Me.btnTest.Text = "Test Get Rate"
        Me.btnTest.UseVisualStyleBackColor = True
        '
        'txtFrom
        '
        Me.txtFrom.Location = New System.Drawing.Point(72, 63)
        Me.txtFrom.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.txtFrom.Name = "txtFrom"
        Me.txtFrom.Size = New System.Drawing.Size(109, 26)
        Me.txtFrom.TabIndex = 1
        Me.txtFrom.Text = "USDC"
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(18, 68)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(46, 20)
        Me.Label1.TabIndex = 2
        Me.Label1.Text = "From"
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(18, 108)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(27, 20)
        Me.Label2.TabIndex = 4
        Me.Label2.Text = "To"
        '
        'txtTo
        '
        Me.txtTo.Location = New System.Drawing.Point(72, 103)
        Me.txtTo.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.txtTo.Name = "txtTo"
        Me.txtTo.Size = New System.Drawing.Size(109, 26)
        Me.txtTo.TabIndex = 3
        Me.txtTo.Text = "USD"
        '
        'txtRate
        '
        Me.txtRate.Location = New System.Drawing.Point(72, 143)
        Me.txtRate.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.txtRate.Name = "txtRate"
        Me.txtRate.ReadOnly = True
        Me.txtRate.Size = New System.Drawing.Size(301, 26)
        Me.txtRate.TabIndex = 3
        '
        'Label3
        '
        Me.Label3.AutoSize = True
        Me.Label3.Location = New System.Drawing.Point(18, 148)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(44, 20)
        Me.Label3.TabIndex = 4
        Me.Label3.Text = "Rate"
        '
        'btnTest2
        '
        Me.btnTest2.Location = New System.Drawing.Point(18, 183)
        Me.btnTest2.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnTest2.Name = "btnTest2"
        Me.btnTest2.Size = New System.Drawing.Size(165, 35)
        Me.btnTest2.TabIndex = 0
        Me.btnTest2.Text = "Test 2"
        Me.btnTest2.UseVisualStyleBackColor = True
        '
        'btnRun
        '
        Me.btnRun.Location = New System.Drawing.Point(210, 17)
        Me.btnRun.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnRun.Name = "btnRun"
        Me.btnRun.Size = New System.Drawing.Size(165, 35)
        Me.btnRun.TabIndex = 0
        Me.btnRun.Text = "Run"
        Me.btnRun.UseVisualStyleBackColor = True
        '
        'btnRefund
        '
        Me.btnRefund.Location = New System.Drawing.Point(18, 228)
        Me.btnRefund.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnRefund.Name = "btnRefund"
        Me.btnRefund.Size = New System.Drawing.Size(165, 35)
        Me.btnRefund.TabIndex = 0
        Me.btnRefund.Text = "Refund"
        Me.btnRefund.UseVisualStyleBackColor = True
        '
        'Button1
        '
        Me.Button1.Location = New System.Drawing.Point(489, 17)
        Me.Button1.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.Button1.Name = "Button1"
        Me.Button1.Size = New System.Drawing.Size(165, 35)
        Me.Button1.TabIndex = 5
        Me.Button1.Text = "Create Wallet"
        Me.Button1.UseVisualStyleBackColor = True
        '
        'txtPrivateKey
        '
        Me.txtPrivateKey.Location = New System.Drawing.Point(489, 108)
        Me.txtPrivateKey.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.txtPrivateKey.Name = "txtPrivateKey"
        Me.txtPrivateKey.Size = New System.Drawing.Size(307, 26)
        Me.txtPrivateKey.TabIndex = 6
        '
        'txtWallet
        '
        Me.txtWallet.Location = New System.Drawing.Point(489, 68)
        Me.txtWallet.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.txtWallet.Name = "txtWallet"
        Me.txtWallet.Size = New System.Drawing.Size(307, 26)
        Me.txtWallet.TabIndex = 7
        '
        'Button2
        '
        Me.Button2.Location = New System.Drawing.Point(18, 272)
        Me.Button2.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.Button2.Name = "Button2"
        Me.Button2.Size = New System.Drawing.Size(165, 35)
        Me.Button2.TabIndex = 8
        Me.Button2.Text = "PDF Invoice"
        Me.Button2.UseVisualStyleBackColor = True
        '
        'Button3
        '
        Me.Button3.Location = New System.Drawing.Point(489, 230)
        Me.Button3.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.Button3.Name = "Button3"
        Me.Button3.Size = New System.Drawing.Size(165, 35)
        Me.Button3.TabIndex = 9
        Me.Button3.Text = "Get Private Key"
        Me.Button3.UseVisualStyleBackColor = True
        '
        'txtSecretKeyID
        '
        Me.txtSecretKeyID.Location = New System.Drawing.Point(489, 275)
        Me.txtSecretKeyID.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.txtSecretKeyID.Name = "txtSecretKeyID"
        Me.txtSecretKeyID.Size = New System.Drawing.Size(307, 26)
        Me.txtSecretKeyID.TabIndex = 10
        '
        'Button5
        '
        Me.Button5.Location = New System.Drawing.Point(663, 230)
        Me.Button5.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.Button5.Name = "Button5"
        Me.Button5.Size = New System.Drawing.Size(165, 35)
        Me.Button5.TabIndex = 12
        Me.Button5.Text = "Set Private Key"
        Me.Button5.UseVisualStyleBackColor = True
        '
        'Button4
        '
        Me.Button4.Location = New System.Drawing.Point(18, 317)
        Me.Button4.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.Button4.Name = "Button4"
        Me.Button4.Size = New System.Drawing.Size(165, 35)
        Me.Button4.TabIndex = 13
        Me.Button4.Text = "IP Fraud Score"
        Me.Button4.UseVisualStyleBackColor = True
        '
        'Button6
        '
        Me.Button6.Location = New System.Drawing.Point(18, 362)
        Me.Button6.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.Button6.Name = "Button6"
        Me.Button6.Size = New System.Drawing.Size(165, 35)
        Me.Button6.TabIndex = 14
        Me.Button6.Text = "Email Check"
        Me.Button6.UseVisualStyleBackColor = True
        '
        'Button7
        '
        Me.Button7.Location = New System.Drawing.Point(489, 362)
        Me.Button7.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.Button7.Name = "Button7"
        Me.Button7.Size = New System.Drawing.Size(165, 35)
        Me.Button7.TabIndex = 15
        Me.Button7.Text = "Send RighSignature"
        Me.Button7.UseVisualStyleBackColor = True
        '
        'Button8
        '
        Me.Button8.Location = New System.Drawing.Point(663, 362)
        Me.Button8.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.Button8.Name = "Button8"
        Me.Button8.Size = New System.Drawing.Size(165, 35)
        Me.Button8.TabIndex = 16
        Me.Button8.Text = "CloudFlare"
        Me.Button8.UseVisualStyleBackColor = True
        '
        'btnBtcRefund
        '
        Me.btnBtcRefund.Location = New System.Drawing.Point(207, 228)
        Me.btnBtcRefund.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnBtcRefund.Name = "btnBtcRefund"
        Me.btnBtcRefund.Size = New System.Drawing.Size(165, 35)
        Me.btnBtcRefund.TabIndex = 0
        Me.btnBtcRefund.Text = "BTC Refund"
        Me.btnBtcRefund.UseVisualStyleBackColor = True
        '
        'ButtonCreateApplicant
        '
        Me.ButtonCreateApplicant.Location = New System.Drawing.Point(489, 423)
        Me.ButtonCreateApplicant.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.ButtonCreateApplicant.Name = "ButtonCreateApplicant"
        Me.ButtonCreateApplicant.Size = New System.Drawing.Size(219, 35)
        Me.ButtonCreateApplicant.TabIndex = 17
        Me.ButtonCreateApplicant.Text = "SumSub CreateApplicant"
        Me.ButtonCreateApplicant.UseVisualStyleBackColor = True
        '
        'btnMintBB
        '
        Me.btnMintBB.Location = New System.Drawing.Point(207, 317)
        Me.btnMintBB.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnMintBB.Name = "btnMintBB"
        Me.btnMintBB.Size = New System.Drawing.Size(165, 35)
        Me.btnMintBB.TabIndex = 0
        Me.btnMintBB.Text = "Mint BB"
        Me.btnMintBB.UseVisualStyleBackColor = True
        '
        'btnBurnBB
        '
        Me.btnBurnBB.Location = New System.Drawing.Point(207, 362)
        Me.btnBurnBB.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnBurnBB.Name = "btnBurnBB"
        Me.btnBurnBB.Size = New System.Drawing.Size(165, 35)
        Me.btnBurnBB.TabIndex = 0
        Me.btnBurnBB.Text = "Burn BB"
        Me.btnBurnBB.UseVisualStyleBackColor = True
        '
        'btnAnalyze
        '
        Me.btnAnalyze.Location = New System.Drawing.Point(207, 183)
        Me.btnAnalyze.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnAnalyze.Name = "btnAnalyze"
        Me.btnAnalyze.Size = New System.Drawing.Size(165, 35)
        Me.btnAnalyze.TabIndex = 0
        Me.btnAnalyze.Text = "Analyze"
        Me.btnAnalyze.UseVisualStyleBackColor = True
        '
        'Button9
        '
        Me.Button9.Location = New System.Drawing.Point(717, 423)
        Me.Button9.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.Button9.Name = "Button9"
        Me.Button9.Size = New System.Drawing.Size(111, 35)
        Me.Button9.TabIndex = 18
        Me.Button9.Text = "JSON"
        Me.Button9.UseVisualStyleBackColor = True
        '
        'btnMoveReserves
        '
        Me.btnMoveReserves.Location = New System.Drawing.Point(18, 407)
        Me.btnMoveReserves.Name = "btnMoveReserves"
        Me.btnMoveReserves.Size = New System.Drawing.Size(165, 35)
        Me.btnMoveReserves.TabIndex = 19
        Me.btnMoveReserves.Text = "Migrate from WYRE"
        Me.btnMoveReserves.UseVisualStyleBackColor = True
        '
        'btnRefundBB
        '
        Me.btnRefundBB.Location = New System.Drawing.Point(207, 407)
        Me.btnRefundBB.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnRefundBB.Name = "btnRefundBB"
        Me.btnRefundBB.Size = New System.Drawing.Size(165, 35)
        Me.btnRefundBB.TabIndex = 0
        Me.btnRefundBB.Text = "Refund BB"
        Me.btnRefundBB.UseVisualStyleBackColor = True
        '
        'btnReplenishGas
        '
        Me.btnReplenishGas.Location = New System.Drawing.Point(207, 272)
        Me.btnReplenishGas.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
        Me.btnReplenishGas.Name = "btnReplenishGas"
        Me.btnReplenishGas.Size = New System.Drawing.Size(165, 35)
        Me.btnReplenishGas.TabIndex = 0
        Me.btnReplenishGas.Text = "Replenish Gas"
        Me.btnReplenishGas.UseVisualStyleBackColor = True
        '
        'Form1
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(9.0!, 20.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(867, 477)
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
        Me.Controls.Add(Me.btnTest2)
        Me.Controls.Add(Me.btnTest)
        Me.Margin = New System.Windows.Forms.Padding(3, 5, 3, 5)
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
End Class

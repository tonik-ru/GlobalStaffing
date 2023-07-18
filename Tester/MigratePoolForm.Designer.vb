<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class MigratePoolForm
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
        Me.Label1 = New System.Windows.Forms.Label()
        Me.txtFromPoolId = New System.Windows.Forms.TextBox()
        Me.txtToPoolId = New System.Windows.Forms.TextBox()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.txtMaxTxSize = New System.Windows.Forms.TextBox()
        Me.Label3 = New System.Windows.Forms.Label()
        Me.txtMaxVolume24h = New System.Windows.Forms.TextBox()
        Me.Label4 = New System.Windows.Forms.Label()
        Me.txtDestProfileId = New System.Windows.Forms.TextBox()
        Me.Label5 = New System.Windows.Forms.Label()
        Me.Label7 = New System.Windows.Forms.Label()
        Me.cbAnonymous = New System.Windows.Forms.ComboBox()
        Me.btnRun = New System.Windows.Forms.Button()
        Me.cbCoin = New System.Windows.Forms.ComboBox()
        Me.Label6 = New System.Windows.Forms.Label()
        Me.txtLog = New System.Windows.Forms.TextBox()
        Me.Label8 = New System.Windows.Forms.Label()
        Me.SuspendLayout()
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(12, 18)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(103, 20)
        Me.Label1.TabIndex = 0
        Me.Label1.Text = "From Pool Id:"
        '
        'txtFromPoolId
        '
        Me.txtFromPoolId.Location = New System.Drawing.Point(176, 15)
        Me.txtFromPoolId.Name = "txtFromPoolId"
        Me.txtFromPoolId.Size = New System.Drawing.Size(161, 26)
        Me.txtFromPoolId.TabIndex = 1
        Me.txtFromPoolId.Text = "1"
        Me.txtFromPoolId.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'txtToPoolId
        '
        Me.txtToPoolId.Location = New System.Drawing.Point(176, 47)
        Me.txtToPoolId.Name = "txtToPoolId"
        Me.txtToPoolId.Size = New System.Drawing.Size(161, 26)
        Me.txtToPoolId.TabIndex = 3
        Me.txtToPoolId.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(12, 50)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(84, 20)
        Me.Label2.TabIndex = 2
        Me.Label2.Text = "To Pool Id:"
        '
        'txtMaxTxSize
        '
        Me.txtMaxTxSize.Location = New System.Drawing.Point(176, 79)
        Me.txtMaxTxSize.Name = "txtMaxTxSize"
        Me.txtMaxTxSize.Size = New System.Drawing.Size(161, 26)
        Me.txtMaxTxSize.TabIndex = 5
        Me.txtMaxTxSize.Text = "50000"
        Me.txtMaxTxSize.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label3
        '
        Me.Label3.AutoSize = True
        Me.Label3.Location = New System.Drawing.Point(12, 82)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(133, 20)
        Me.Label3.TabIndex = 4
        Me.Label3.Text = "Max Tx size USD:"
        '
        'txtMaxVolume24h
        '
        Me.txtMaxVolume24h.Location = New System.Drawing.Point(176, 111)
        Me.txtMaxVolume24h.Name = "txtMaxVolume24h"
        Me.txtMaxVolume24h.Size = New System.Drawing.Size(161, 26)
        Me.txtMaxVolume24h.TabIndex = 7
        Me.txtMaxVolume24h.Text = "500000"
        Me.txtMaxVolume24h.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label4
        '
        Me.Label4.AutoSize = True
        Me.Label4.Location = New System.Drawing.Point(12, 114)
        Me.Label4.Name = "Label4"
        Me.Label4.Size = New System.Drawing.Size(130, 20)
        Me.Label4.TabIndex = 6
        Me.Label4.Text = "Max Volume 24H"
        '
        'txtDestProfileId
        '
        Me.txtDestProfileId.Location = New System.Drawing.Point(176, 143)
        Me.txtDestProfileId.Name = "txtDestProfileId"
        Me.txtDestProfileId.Size = New System.Drawing.Size(161, 26)
        Me.txtDestProfileId.TabIndex = 9
        Me.txtDestProfileId.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        '
        'Label5
        '
        Me.Label5.AutoSize = True
        Me.Label5.Location = New System.Drawing.Point(12, 146)
        Me.Label5.Name = "Label5"
        Me.Label5.Size = New System.Drawing.Size(117, 20)
        Me.Label5.TabIndex = 8
        Me.Label5.Text = "Dest. Profile Id:"
        '
        'Label7
        '
        Me.Label7.AutoSize = True
        Me.Label7.Location = New System.Drawing.Point(12, 176)
        Me.Label7.Name = "Label7"
        Me.Label7.Size = New System.Drawing.Size(97, 20)
        Me.Label7.TabIndex = 12
        Me.Label7.Text = "Anonymous:"
        '
        'cbAnonymous
        '
        Me.cbAnonymous.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cbAnonymous.FormattingEnabled = True
        Me.cbAnonymous.Items.AddRange(New Object() {"None", "Exchange", "Monero"})
        Me.cbAnonymous.Location = New System.Drawing.Point(176, 176)
        Me.cbAnonymous.Name = "cbAnonymous"
        Me.cbAnonymous.Size = New System.Drawing.Size(161, 28)
        Me.cbAnonymous.TabIndex = 13
        '
        'btnRun
        '
        Me.btnRun.Location = New System.Drawing.Point(396, 699)
        Me.btnRun.Name = "btnRun"
        Me.btnRun.Size = New System.Drawing.Size(113, 37)
        Me.btnRun.TabIndex = 14
        Me.btnRun.Text = "Run"
        Me.btnRun.UseVisualStyleBackColor = True
        '
        'cbCoin
        '
        Me.cbCoin.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cbCoin.FormattingEnabled = True
        Me.cbCoin.Items.AddRange(New Object() {"None", "Exchange", "Monero"})
        Me.cbCoin.Location = New System.Drawing.Point(176, 210)
        Me.cbCoin.Name = "cbCoin"
        Me.cbCoin.Size = New System.Drawing.Size(161, 28)
        Me.cbCoin.TabIndex = 16
        '
        'Label6
        '
        Me.Label6.AutoSize = True
        Me.Label6.Location = New System.Drawing.Point(12, 210)
        Me.Label6.Name = "Label6"
        Me.Label6.Size = New System.Drawing.Size(45, 20)
        Me.Label6.TabIndex = 15
        Me.Label6.Text = "Coin:"
        '
        'txtLog
        '
        Me.txtLog.Location = New System.Drawing.Point(16, 289)
        Me.txtLog.Multiline = True
        Me.txtLog.Name = "txtLog"
        Me.txtLog.ReadOnly = True
        Me.txtLog.Size = New System.Drawing.Size(494, 397)
        Me.txtLog.TabIndex = 17
        '
        'Label8
        '
        Me.Label8.AutoSize = True
        Me.Label8.Location = New System.Drawing.Point(12, 256)
        Me.Label8.Name = "Label8"
        Me.Label8.Size = New System.Drawing.Size(60, 30)
        Me.Label8.TabIndex = 18
        Me.Label8.Text = "Log:"
        '
        'MigratePoolForm
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(9.0!, 20.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(521, 748)
        Me.Controls.Add(Me.Label8)
        Me.Controls.Add(Me.txtLog)
        Me.Controls.Add(Me.cbCoin)
        Me.Controls.Add(Me.Label6)
        Me.Controls.Add(Me.btnRun)
        Me.Controls.Add(Me.cbAnonymous)
        Me.Controls.Add(Me.Label7)
        Me.Controls.Add(Me.txtDestProfileId)
        Me.Controls.Add(Me.Label5)
        Me.Controls.Add(Me.txtMaxVolume24h)
        Me.Controls.Add(Me.Label4)
        Me.Controls.Add(Me.txtMaxTxSize)
        Me.Controls.Add(Me.Label3)
        Me.Controls.Add(Me.txtToPoolId)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.txtFromPoolId)
        Me.Controls.Add(Me.Label1)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "MigratePoolForm"
        Me.Text = "MigratePool"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label1 As Label
    Friend WithEvents txtFromPoolId As TextBox
    Friend WithEvents txtToPoolId As TextBox
    Friend WithEvents Label2 As Label
    Friend WithEvents txtMaxTxSize As TextBox
    Friend WithEvents Label3 As Label
    Friend WithEvents txtMaxVolume24h As TextBox
    Friend WithEvents Label4 As Label
    Friend WithEvents txtDestProfileId As TextBox
    Friend WithEvents Label5 As Label
    Friend WithEvents Label7 As Label
    Friend WithEvents cbAnonymous As ComboBox
    Friend WithEvents btnRun As Button
    Friend WithEvents cbCoin As ComboBox
    Friend WithEvents Label6 As Label
    Friend WithEvents txtLog As TextBox
    Friend WithEvents Label8 As Label
End Class

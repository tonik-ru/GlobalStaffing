<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class JsonConverter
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
        Me.butSaveInvoice = New System.Windows.Forms.Button()
        Me.Button1 = New System.Windows.Forms.Button()
        Me.Button2 = New System.Windows.Forms.Button()
        Me.SuspendLayout()
        '
        'butSaveInvoice
        '
        Me.butSaveInvoice.Location = New System.Drawing.Point(12, 12)
        Me.butSaveInvoice.Name = "butSaveInvoice"
        Me.butSaveInvoice.Size = New System.Drawing.Size(99, 23)
        Me.butSaveInvoice.TabIndex = 0
        Me.butSaveInvoice.Text = "Save invoice"
        Me.butSaveInvoice.UseVisualStyleBackColor = True
        '
        'Button1
        '
        Me.Button1.Location = New System.Drawing.Point(12, 41)
        Me.Button1.Name = "Button1"
        Me.Button1.Size = New System.Drawing.Size(99, 23)
        Me.Button1.TabIndex = 1
        Me.Button1.Text = "Mint NFT"
        Me.Button1.UseVisualStyleBackColor = True
        '
        'Button2
        '
        Me.Button2.Location = New System.Drawing.Point(12, 70)
        Me.Button2.Name = "Button2"
        Me.Button2.Size = New System.Drawing.Size(99, 23)
        Me.Button2.TabIndex = 2
        Me.Button2.Text = "Save NFT"
        Me.Button2.UseVisualStyleBackColor = True
        '
        'JsonConverter
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(800, 450)
        Me.Controls.Add(Me.Button2)
        Me.Controls.Add(Me.Button1)
        Me.Controls.Add(Me.butSaveInvoice)
        Me.Name = "JsonConverter"
        Me.Text = "JsonConverter"
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents butSaveInvoice As Button
    Friend WithEvents Button1 As Button
    Friend WithEvents Button2 As Button
End Class

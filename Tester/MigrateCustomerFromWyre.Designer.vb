<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class MigrateCustomerFromWyre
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
        Me.components = New System.ComponentModel.Container()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.txtCustomerId = New System.Windows.Forms.TextBox()
        Me.btnMigrate = New System.Windows.Forms.Button()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.Timer1 = New System.Windows.Forms.Timer(Me.components)
        Me.SuspendLayout()
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(15, 19)
        Me.Label1.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(124, 25)
        Me.Label1.TabIndex = 0
        Me.Label1.Text = "Customer Id:"
        '
        'txtCustomerId
        '
        Me.txtCustomerId.Location = New System.Drawing.Point(147, 16)
        Me.txtCustomerId.Margin = New System.Windows.Forms.Padding(4)
        Me.txtCustomerId.Name = "txtCustomerId"
        Me.txtCustomerId.Size = New System.Drawing.Size(388, 29)
        Me.txtCustomerId.TabIndex = 1
        '
        'btnMigrate
        '
        Me.btnMigrate.Location = New System.Drawing.Point(16, 64)
        Me.btnMigrate.Margin = New System.Windows.Forms.Padding(4)
        Me.btnMigrate.Name = "btnMigrate"
        Me.btnMigrate.Size = New System.Drawing.Size(208, 66)
        Me.btnMigrate.TabIndex = 2
        Me.btnMigrate.Text = "Migrate"
        Me.btnMigrate.UseVisualStyleBackColor = True
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(15, 164)
        Me.Label2.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(124, 25)
        Me.Label2.TabIndex = 3
        Me.Label2.Text = "Customer Id:"
        '
        'Timer1
        '
        '
        'MigrateCustomerFromWyre
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(11.0!, 24.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(548, 306)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.btnMigrate)
        Me.Controls.Add(Me.txtCustomerId)
        Me.Controls.Add(Me.Label1)
        Me.Margin = New System.Windows.Forms.Padding(4)
        Me.Name = "MigrateCustomerFromWyre"
        Me.Text = "MigrateCustomerFromWyre"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label1 As Label
    Friend WithEvents txtCustomerId As TextBox
    Friend WithEvents btnMigrate As Button
    Friend WithEvents Label2 As Label
    Friend WithEvents Timer1 As Timer
End Class

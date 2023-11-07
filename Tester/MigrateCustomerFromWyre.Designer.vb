<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class MigrateCustomerFromWyre
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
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
    <System.Diagnostics.DebuggerStepThrough()>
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
        Me.Label1.Location = New System.Drawing.Point(12, 16)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(100, 20)
        Me.Label1.TabIndex = 0
        Me.Label1.Text = "Customer Id:"
        '
        'txtCustomerId
        '
        Me.txtCustomerId.Location = New System.Drawing.Point(120, 13)
        Me.txtCustomerId.Name = "txtCustomerId"
        Me.txtCustomerId.Size = New System.Drawing.Size(318, 26)
        Me.txtCustomerId.TabIndex = 1
        '
        'btnMigrate
        '
        Me.btnMigrate.Location = New System.Drawing.Point(13, 53)
        Me.btnMigrate.Name = "btnMigrate"
        Me.btnMigrate.Size = New System.Drawing.Size(170, 55)
        Me.btnMigrate.TabIndex = 2
        Me.btnMigrate.Text = "Migrate"
        Me.btnMigrate.UseVisualStyleBackColor = True
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(12, 137)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(100, 20)
        Me.Label2.TabIndex = 3
        Me.Label2.Text = "Customer Id:"
        '
        'Timer1
        '
        '
        'MigrateCustomerFromWyre
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(9.0!, 20.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(448, 255)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.btnMigrate)
        Me.Controls.Add(Me.txtCustomerId)
        Me.Controls.Add(Me.Label1)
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

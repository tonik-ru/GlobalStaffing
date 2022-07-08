<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ViaBtc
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
        Me.Button1 = New System.Windows.Forms.Button()
        Me.DataGridView1 = New System.Windows.Forms.DataGridView()
        Me.ButtonWalltesMissmatch = New System.Windows.Forms.Button()
        Me.ButtonBalanceMoreThanSettings = New System.Windows.Forms.Button()
        Me.ButtonWithdrawSettingsMismatch = New System.Windows.Forms.Button()
        Me.ButtonOriginalData = New System.Windows.Forms.Button()
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'Button1
        '
        Me.Button1.Location = New System.Drawing.Point(13, 13)
        Me.Button1.Name = "Button1"
        Me.Button1.Size = New System.Drawing.Size(75, 23)
        Me.Button1.TabIndex = 0
        Me.Button1.Text = "Load Info"
        Me.Button1.UseVisualStyleBackColor = True
        '
        'DataGridView1
        '
        Me.DataGridView1.AllowUserToAddRows = False
        Me.DataGridView1.AllowUserToDeleteRows = False
        Me.DataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.DataGridView1.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.DataGridView1.Location = New System.Drawing.Point(0, 50)
        Me.DataGridView1.Name = "DataGridView1"
        Me.DataGridView1.ReadOnly = True
        Me.DataGridView1.Size = New System.Drawing.Size(1040, 489)
        Me.DataGridView1.TabIndex = 1
        '
        'ButtonWalltesMissmatch
        '
        Me.ButtonWalltesMissmatch.Location = New System.Drawing.Point(328, 13)
        Me.ButtonWalltesMissmatch.Name = "ButtonWalltesMissmatch"
        Me.ButtonWalltesMissmatch.Size = New System.Drawing.Size(113, 23)
        Me.ButtonWalltesMissmatch.TabIndex = 2
        Me.ButtonWalltesMissmatch.Text = "Walltes Missmatch"
        Me.ButtonWalltesMissmatch.UseVisualStyleBackColor = True
        '
        'ButtonBalanceMoreThanSettings
        '
        Me.ButtonBalanceMoreThanSettings.Location = New System.Drawing.Point(447, 13)
        Me.ButtonBalanceMoreThanSettings.Name = "ButtonBalanceMoreThanSettings"
        Me.ButtonBalanceMoreThanSettings.Size = New System.Drawing.Size(145, 23)
        Me.ButtonBalanceMoreThanSettings.TabIndex = 3
        Me.ButtonBalanceMoreThanSettings.Text = "Balance >Settings for 24h"
        Me.ButtonBalanceMoreThanSettings.UseVisualStyleBackColor = True
        '
        'ButtonWithdrawSettingsMismatch
        '
        Me.ButtonWithdrawSettingsMismatch.Location = New System.Drawing.Point(598, 13)
        Me.ButtonWithdrawSettingsMismatch.Name = "ButtonWithdrawSettingsMismatch"
        Me.ButtonWithdrawSettingsMismatch.Size = New System.Drawing.Size(155, 23)
        Me.ButtonWithdrawSettingsMismatch.TabIndex = 4
        Me.ButtonWithdrawSettingsMismatch.Text = "Withdraw Settings Mismatch"
        Me.ButtonWithdrawSettingsMismatch.UseVisualStyleBackColor = True
        '
        'ButtonOriginalData
        '
        Me.ButtonOriginalData.Location = New System.Drawing.Point(161, 13)
        Me.ButtonOriginalData.Name = "ButtonOriginalData"
        Me.ButtonOriginalData.Size = New System.Drawing.Size(161, 23)
        Me.ButtonOriginalData.TabIndex = 5
        Me.ButtonOriginalData.Text = "Loaded Data Without Filters"
        Me.ButtonOriginalData.UseVisualStyleBackColor = True
        '
        'ViaBtc
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1040, 539)
        Me.Controls.Add(Me.ButtonOriginalData)
        Me.Controls.Add(Me.ButtonWithdrawSettingsMismatch)
        Me.Controls.Add(Me.ButtonBalanceMoreThanSettings)
        Me.Controls.Add(Me.ButtonWalltesMissmatch)
        Me.Controls.Add(Me.DataGridView1)
        Me.Controls.Add(Me.Button1)
        Me.Name = "ViaBtc"
        Me.Text = "ViaBtc"
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents Button1 As Button
    Friend WithEvents DataGridView1 As DataGridView
    Friend WithEvents ButtonWalltesMissmatch As Button
    Friend WithEvents ButtonBalanceMoreThanSettings As Button
    Friend WithEvents ButtonWithdrawSettingsMismatch As Button
    Friend WithEvents ButtonOriginalData As Button
End Class

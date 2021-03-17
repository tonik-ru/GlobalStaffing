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
        Me.btnCheckLedger = New System.Windows.Forms.Button()
        Me.txtLog = New System.Windows.Forms.TextBox()
        Me.bw_CheckLedger = New System.ComponentModel.BackgroundWorker()
        Me.btnAdjustLedger = New System.Windows.Forms.Button()
        Me.bw_AdjustLedger = New System.ComponentModel.BackgroundWorker()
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
        Me.SplitContainer1.Panel1.Controls.Add(Me.btnAdjustLedger)
        Me.SplitContainer1.Panel1.Controls.Add(Me.btnCheckLedger)
        '
        'SplitContainer1.Panel2
        '
        Me.SplitContainer1.Panel2.Controls.Add(Me.txtLog)
        Me.SplitContainer1.Size = New System.Drawing.Size(1146, 729)
        Me.SplitContainer1.SplitterDistance = 130
        Me.SplitContainer1.SplitterWidth = 10
        Me.SplitContainer1.TabIndex = 0
        '
        'btnCheckLedger
        '
        Me.btnCheckLedger.Location = New System.Drawing.Point(24, 23)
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
        Me.txtLog.Size = New System.Drawing.Size(1006, 729)
        Me.txtLog.TabIndex = 0
        '
        'bw_CheckLedger
        '
        Me.bw_CheckLedger.WorkerReportsProgress = True
        '
        'btnAdjustLedger
        '
        Me.btnAdjustLedger.Location = New System.Drawing.Point(24, 97)
        Me.btnAdjustLedger.Margin = New System.Windows.Forms.Padding(4)
        Me.btnAdjustLedger.Name = "btnAdjustLedger"
        Me.btnAdjustLedger.Size = New System.Drawing.Size(216, 44)
        Me.btnAdjustLedger.TabIndex = 0
        Me.btnAdjustLedger.Text = "Adjust Ledger"
        Me.btnAdjustLedger.UseVisualStyleBackColor = True
        '
        'bw_AdjustLedger
        '
        Me.bw_AdjustLedger.WorkerReportsProgress = True
        '
        'Form1
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(12.0!, 25.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1146, 729)
        Me.Controls.Add(Me.SplitContainer1)
        Me.Margin = New System.Windows.Forms.Padding(4)
        Me.Name = "Form1"
        Me.Text = "Checker"
        Me.SplitContainer1.Panel1.ResumeLayout(False)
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
End Class

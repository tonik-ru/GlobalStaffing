<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Zammad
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
        Me.ButtonCreateTicket = New System.Windows.Forms.Button()
        Me.ButtonGetTickets = New System.Windows.Forms.Button()
        Me.SuspendLayout()
        '
        'ButtonCreateTicket
        '
        Me.ButtonCreateTicket.Location = New System.Drawing.Point(33, 33)
        Me.ButtonCreateTicket.Name = "ButtonCreateTicket"
        Me.ButtonCreateTicket.Size = New System.Drawing.Size(122, 30)
        Me.ButtonCreateTicket.TabIndex = 0
        Me.ButtonCreateTicket.Text = "Create Ticket"
        Me.ButtonCreateTicket.UseVisualStyleBackColor = True
        '
        'ButtonGetTickets
        '
        Me.ButtonGetTickets.Location = New System.Drawing.Point(33, 78)
        Me.ButtonGetTickets.Name = "ButtonGetTickets"
        Me.ButtonGetTickets.Size = New System.Drawing.Size(122, 29)
        Me.ButtonGetTickets.TabIndex = 1
        Me.ButtonGetTickets.Text = "Get Tickets"
        Me.ButtonGetTickets.UseVisualStyleBackColor = True
        '
        'Zammad
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(800, 450)
        Me.Controls.Add(Me.ButtonGetTickets)
        Me.Controls.Add(Me.ButtonCreateTicket)
        Me.Name = "Zammad"
        Me.Text = "Zammad"
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents ButtonCreateTicket As Button
    Friend WithEvents ButtonGetTickets As Button
End Class

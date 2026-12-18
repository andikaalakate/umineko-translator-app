Option Strict On
Option Explicit On

Imports System
Imports System.Windows.Forms

Namespace UminekoTranslator

    Partial Class LoginForm
        Inherits Form

        Private components As System.ComponentModel.IContainer

        Protected Overrides Sub Dispose(disposing As Boolean)
            Try
                If disposing AndAlso components IsNot Nothing Then
                    components.Dispose()
                End If
            Finally
                MyBase.Dispose(disposing)
            End Try
        End Sub

        Private Sub InitializeComponent()
            Me.lblTitle = New Label()
            Me.lblUserCode = New Label()
            Me.txtUserCode = New TextBox()
            Me.lnkVerify = New LinkLabel()
            Me.lblStatus = New Label()
            Me.btnDeviceLogin = New Button()
            Me.btnCancelPoll = New Button()
            Me.lblManual = New Label()
            Me.txtToken = New TextBox()
            Me.btnSaveToken = New Button()
            Me.btnClose = New Button()
            Me.SuspendLayout()
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Location = New Point(12, 12)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New Size(430, 13)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "Masuk dengan GitHub — OAuth Device Flow (scope repo, file hasil di-push ke work repo)."
            '
            'lblUserCode
            '
            Me.lblUserCode.AutoSize = True
            Me.lblUserCode.Location = New Point(12, 38)
            Me.lblUserCode.Name = "lblUserCode"
            Me.lblUserCode.Size = New Size(77, 13)
            Me.lblUserCode.TabIndex = 1
            Me.lblUserCode.Text = "Kode perangkat:"
            '
            'txtUserCode
            '
            Me.txtUserCode.Location = New Point(104, 35)
            Me.txtUserCode.Name = "txtUserCode"
            Me.txtUserCode.ReadOnly = True
            Me.txtUserCode.Size = New Size(160, 20)
            Me.txtUserCode.TabIndex = 2
            '
            'lnkVerify
            '
            Me.lnkVerify.AutoSize = True
            Me.lnkVerify.Location = New Point(276, 38)
            Me.lnkVerify.Name = "lnkVerify"
            Me.lnkVerify.Size = New Size(0, 13)
            Me.lnkVerify.TabIndex = 3
            '
            'lblStatus
            '
            Me.lblStatus.AutoSize = True
            Me.lblStatus.Location = New Point(12, 64)
            Me.lblStatus.Name = "lblStatus"
            Me.lblStatus.Size = New Size(0, 13)
            Me.lblStatus.TabIndex = 4
            '
            'btnDeviceLogin
            '
            Me.btnDeviceLogin.Location = New Point(12, 86)
            Me.btnDeviceLogin.Name = "btnDeviceLogin"
            Me.btnDeviceLogin.Size = New Size(170, 28)
            Me.btnDeviceLogin.TabIndex = 5
            Me.btnDeviceLogin.Text = "Masuk dengan GitHub"
            Me.btnDeviceLogin.UseVisualStyleBackColor = True
            '
            'btnCancelPoll
            '
            Me.btnCancelPoll.Enabled = False
            Me.btnCancelPoll.Location = New Point(190, 86)
            Me.btnCancelPoll.Name = "btnCancelPoll"
            Me.btnCancelPoll.Size = New Size(110, 28)
            Me.btnCancelPoll.TabIndex = 6
            Me.btnCancelPoll.Text = "Batalkan polling"
            Me.btnCancelPoll.UseVisualStyleBackColor = True
            '
            'lblManual
            '
            Me.lblManual.AutoSize = True
            Me.lblManual.Location = New Point(12, 130)
            Me.lblManual.Name = "lblManual"
            Me.lblManual.Size = New Size(430, 13)
            Me.lblManual.TabIndex = 7
            Me.lblManual.Text = "Fallback: tempel token manual (fine-grained PAT, Contents: write ke work repo)."
            '
            'txtToken
            '
            Me.txtToken.Location = New Point(12, 148)
            Me.txtToken.Name = "txtToken"
            Me.txtToken.PasswordChar = "*"c
            Me.txtToken.Size = New Size(360, 20)
            Me.txtToken.TabIndex = 8
            '
            'btnSaveToken
            '
            Me.btnSaveToken.Location = New Point(380, 146)
            Me.btnSaveToken.Name = "btnSaveToken"
            Me.btnSaveToken.Size = New Size(94, 24)
            Me.btnSaveToken.TabIndex = 9
            Me.btnSaveToken.Text = "Simpan token"
            Me.btnSaveToken.UseVisualStyleBackColor = True
            '
            'btnClose
            '
            Me.btnClose.Location = New Point(380, 184)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New Size(94, 26)
            Me.btnClose.TabIndex = 10
            Me.btnClose.Text = "Tutup"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'LoginForm
            '
            Me.AutoScaleDimensions = New SizeF(6.0F, 13.0F)
            Me.AutoScaleMode = AutoScaleMode.Font
            Me.ClientSize = New Size(486, 222)
            Me.Controls.Add(Me.btnClose)
            Me.Controls.Add(Me.btnSaveToken)
            Me.Controls.Add(Me.txtToken)
            Me.Controls.Add(Me.lblManual)
            Me.Controls.Add(Me.btnCancelPoll)
            Me.Controls.Add(Me.btnDeviceLogin)
            Me.Controls.Add(Me.lblStatus)
            Me.Controls.Add(Me.lnkVerify)
            Me.Controls.Add(Me.txtUserCode)
            Me.Controls.Add(Me.lblUserCode)
            Me.Controls.Add(Me.lblTitle)
            Me.Name = "LoginForm"
            Me.Text = "Login GitHub — Umineko Translator"
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents lblTitle As Label
        Friend WithEvents lblUserCode As Label
        Friend WithEvents txtUserCode As TextBox
        Friend WithEvents lnkVerify As LinkLabel
        Friend WithEvents lblStatus As Label
        Friend WithEvents btnDeviceLogin As Button
        Friend WithEvents btnCancelPoll As Button
        Friend WithEvents lblManual As Label
        Friend WithEvents txtToken As TextBox
        Friend WithEvents btnSaveToken As Button
        Friend WithEvents btnClose As Button
    End Class

End Namespace

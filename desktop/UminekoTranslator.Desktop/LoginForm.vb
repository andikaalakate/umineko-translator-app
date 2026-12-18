Imports System
Imports System.Diagnostics
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms

Namespace UminekoTranslator

    ''' <summary>OAuth Device Flow dialog + manual-token fallback (always available).</summary>
    Public Class LoginForm
        Inherits Form

        Private ReadOnly _client As GitHubClient
        Private _cancelPoll As Boolean

        Public Property LoggedInToken As String = Nothing

        Public Sub New(client As GitHubClient)
            InitializeComponent()
            _client = client
            If String.IsNullOrWhiteSpace(Config.GitHubClientId) Then
                btnDeviceLogin.Enabled = False
                lblStatus.Text = "client_id kosong (Config.GitHubClientId belum diisi owner) — device flow nonaktif, pakai token manual di bawah."
            End If
        End Sub

        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            _cancelPoll = True
            Close()
        End Sub

        Private Sub btnCancelPoll_Click(sender As Object, e As EventArgs) Handles btnCancelPoll.Click
            _cancelPoll = True
            lblStatus.Text = "Polling dibatalkan."
            btnCancelPoll.Enabled = False
        End Sub

        Private Sub lnkVerify_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles lnkVerify.LinkClicked
            Dim url As String = lnkVerify.Text
            If Not String.IsNullOrWhiteSpace(url) Then
                Try
                    Process.Start(url)
                Catch ex As Exception
                    lblStatus.Text = "Tidak bisa membuka browser: " & ex.Message
                End Try
            End If
        End Sub

        Private Sub btnSaveToken_Click(sender As Object, e As EventArgs) Handles btnSaveToken.Click
            Dim tok As String = txtToken.Text.Trim()
            If tok.Length = 0 Then
                lblStatus.Text = "Token kosong."
                Return
            End If
            _client.SaveManualToken(tok)
            LoggedInToken = tok
            lblStatus.Text = "Token tersimpan (DPAPI). Klik Tutup."
        End Sub

        Private Async Sub btnDeviceLogin_Click(sender As Object, e As EventArgs) Handles btnDeviceLogin.Click
            _cancelPoll = False
            btnDeviceLogin.Enabled = False
            btnCancelPoll.Enabled = True
            lblStatus.Text = "Meminta kode perangkat..."
            Try
                Dim info As GitHubClient.DeviceCodeInfo = Await Task.Run(Function() _client.StartDeviceFlow())
                txtUserCode.Text = info.UserCode
                lnkVerify.Text = info.VerificationUri
                lblStatus.Text = "Buka tautan, masukkan kode, lalu tunggu polling selesai..."
                Dim interval As Integer = info.IntervalSec
                Dim deviceCode As String = info.DeviceCode
                Dim elapsed As Integer = 0
                While Not _cancelPoll
                    Dim r As Object = Await Task.Run(Function() _client.PollDeviceFlow(deviceCode))
                    If _cancelPoll Then Exit While
                    If TypeOf r Is GitHubClient.PollSuccess Then
                        LoggedInToken = CType(r, GitHubClient.PollSuccess).Token
                        lblStatus.Text = "Login berhasil. Klik Tutup."
                        Exit While
                    ElseIf TypeOf r Is GitHubClient.PollSlowDown Then
                        interval = CType(r, GitHubClient.PollSlowDown).NewIntervalSec
                    ElseIf TypeOf r Is GitHubClient.PollFailed Then
                        lblStatus.Text = "Login gagal: " & CType(r, GitHubClient.PollFailed).Message
                        Exit While
                    End If
                    ' authorization_pending: keep waiting
                    If elapsed > 900 Then
                        lblStatus.Text = "Timeout menunggu otorisasi. Coba lagi."
                        Exit While
                    End If
                    Await Task.Delay(Math.Max(1, interval) * 1000)
                    elapsed += interval
                End While
            Catch ex As Exception
                lblStatus.Text = "Login gagal: " & ex.Message
            Finally
                btnDeviceLogin.Enabled = True
                btnCancelPoll.Enabled = False
            End Try
        End Sub

    End Class

End Namespace

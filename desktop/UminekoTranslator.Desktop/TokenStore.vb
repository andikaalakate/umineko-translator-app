Imports System
Imports System.IO
Imports System.Text
Imports System.Security.Cryptography

Namespace UminekoTranslator

    ''' <summary>DPAPI token storage: ProtectedData (CurrentUser scope) written as raw
    ''' bytes to %LocalAppData%\UminekoTranslator\token.bin. Never plaintext config,
    ''' never app.config. Same contract as Android EncryptedSharedPreferences.</summary>
    Public Class TokenStore

        Private ReadOnly _path As String

        Public Sub New()
            Dim dir As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UminekoTranslator")
            Directory.CreateDirectory(dir)
            _path = Path.Combine(dir, "token.bin")
        End Sub

        Public Sub Save(token As String)
            If String.IsNullOrWhiteSpace(token) Then
                Clear()
                Return
            End If
            Dim plain As Byte() = Encoding.UTF8.GetBytes(token)
            Dim encrypted As Byte() = ProtectedData.Protect(plain, Nothing, DataProtectionScope.CurrentUser)
            File.WriteAllBytes(_path, encrypted)
        End Sub

        Public Function Load() As String
            Try
                If Not File.Exists(_path) Then Return Nothing
                Dim encrypted As Byte() = File.ReadAllBytes(_path)
                If encrypted Is Nothing OrElse encrypted.Length = 0 Then Return Nothing
                Dim plain As Byte() = ProtectedData.Unprotect(encrypted, Nothing, DataProtectionScope.CurrentUser)
                Return Encoding.UTF8.GetString(plain)
            Catch ex As Exception
                Return Nothing
            End Try
        End Function

        Public Sub Clear()
            Try
                If File.Exists(_path) Then File.Delete(_path)
            Catch ex As Exception
                ' best-effort delete; nothing else sensible here
            End Try
        End Sub

    End Class

End Namespace

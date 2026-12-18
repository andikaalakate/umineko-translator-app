Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Namespace UminekoTranslator

    ''' <summary>GitHub OAuth Device Flow + Contents API for repo
    ''' andikaalakate/umineko-idn-translation-work. Synchronous HttpClient calls
    ''' (WinForms UI marshals via Task.Run at call sites). client_id from
    ''' Config.GitHubClientId (public identifier, "" allowed: device flow then
    ''' disabled and manual-token fallback is used).</summary>
    Public Class GitHubClient

        Private ReadOnly _tokenStore As TokenStore
        Private ReadOnly _clientId As String
        Private ReadOnly _http As HttpClient

        Public ReadOnly WorkRepo As String = Config.WorkRepo

        Public Sub New(tokenStore As TokenStore, clientId As String)
            _tokenStore = tokenStore
            _clientId = If(clientId, "")
            _http = New HttpClient()
            _http.Timeout = TimeSpan.FromSeconds(30)
        End Sub

        Public Class GitHubException
            Inherits Exception
            Public Sub New(message As String)
                MyBase.New(message)
            End Sub
        End Class

        Public Class DeviceCodeInfo
            Public Property DeviceCode As String = ""
            Public Property UserCode As String = ""
            Public Property VerificationUri As String = ""
            Public Property IntervalSec As Integer = 5
        End Class

        Public Class PollSuccess
            Public Property Token As String = ""
        End Class

        Public Class PollPending
        End Class

        Public Class PollSlowDown
            Public Property NewIntervalSec As Integer = 10
        End Class

        Public Class PollFailed
            Public Property Message As String = ""
        End Class

        ' ---------- helpers ----------

        Private Function ContentsUrl(path As String) As String
            Dim parts As String() = path.Split("/"c)
            Dim encoded As New List(Of String)()
            For Each p In parts
                encoded.Add(Uri.EscapeDataString(p))
            Next
            Return "https://api.github.com/repos/" & WorkRepo & "/contents/" & String.Join("/", encoded.ToArray())
        End Function

        Private Sub ApplyAuth(req As HttpRequestMessage)
            Dim tok As String = _tokenStore.Load()
            If Not String.IsNullOrEmpty(tok) Then
                req.Headers.Authorization = New AuthenticationHeaderValue("Bearer", tok)
            End If
        End Sub

        ''' <summary>Send and return (status, body). Throws GitHubException with a
        ''' human-readable message (incl. rate-limit) on non-2xx unless the caller
        ''' handles status via SendRaw.</summary>
        Private Function SendText(req As HttpRequestMessage) As Tuple(Of Integer, String)
            Dim resp As HttpResponseMessage = _http.SendAsync(req).GetAwaiter().GetResult()
            Dim body As String = ""
            Try
                body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
            Catch ex As Exception
                body = ""
            End Try
            If body Is Nothing Then body = ""
            Dim code As Integer = CInt(resp.StatusCode)
            Dim remaining As String = Nothing
            Dim rl As IEnumerable(Of String) = Nothing
            If resp.Headers.TryGetValues("X-RateLimit-Remaining", rl) Then
                For Each v In rl
                    remaining = v
                Next
            End If
            If code = 403 AndAlso (remaining = "0" OrElse body.ToLowerInvariant().Contains("rate limit")) Then
                Throw New GitHubException("GitHub rate limit tercapai. Coba lagi nanti.")
            End If
            If code < 200 OrElse code > 299 Then
                Dim shown As String = body
                If shown.Length > 300 Then shown = shown.Substring(0, 300)
                Throw New GitHubException("GitHub API " & code & ": " & shown)
            End If
            Return Tuple.Create(code, body)
        End Function

        Private Function JsonGet(obj As JObject, key As String) As String
            If obj Is Nothing Then Return ""
            Dim t As JToken = obj(key)
            If t Is Nothing OrElse t.Type = JTokenType.Null Then Return ""
            Return t.ToString()
        End Function

        Private Function JsonGetInt(obj As JObject, key As String, fallback As Integer) As Integer
            If obj Is Nothing Then Return fallback
            Dim t As JToken = obj(key)
            If t Is Nothing Then Return fallback
            Dim n As Integer
            If Integer.TryParse(t.ToString(), n) Then Return n
            Return fallback
        End Function

        ' ---------- Device flow ----------

        Public Function StartDeviceFlow() As DeviceCodeInfo
            If String.IsNullOrWhiteSpace(_clientId) Then
                Throw New GitHubException("client_id kosong (Config.GitHubClientId belum diisi owner). Gunakan token manual.")
            End If
            Dim form As New FormUrlEncodedContent(New Dictionary(Of String, String)() From {
                {"client_id", _clientId},
                {"scope", "repo"}
            })
            Dim req As New HttpRequestMessage(HttpMethod.Post, "https://github.com/login/device/code")
            req.Content = form
            req.Headers.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Dim r As Tuple(Of Integer, String) = SendText(req)
            Dim o As JObject = JObject.Parse(r.Item2)
            Dim err As String = JsonGet(o, "error")
            If err.Length > 0 Then
                Dim desc As String = JsonGet(o, "error_description")
                Throw New GitHubException("Device flow gagal: " & If(desc.Length > 0, desc, err))
            End If
            Dim info As New DeviceCodeInfo()
            info.DeviceCode = JsonGet(o, "device_code")
            info.UserCode = JsonGet(o, "user_code")
            Dim vuri As String = JsonGet(o, "verification_uri")
            If vuri.Length = 0 Then vuri = JsonGet(o, "verification_url")
            info.VerificationUri = vuri
            info.IntervalSec = JsonGetInt(o, "interval", 5)
            Return info
        End Function

        ''' <summary>One poll attempt. Returns PollSuccess / PollPending / PollSlowDown /
        ''' PollFailed (boxed as Object so call sites can use TypeOf/Select Case).</summary>
        Public Function PollDeviceFlow(deviceCode As String) As Object
            Try
                Dim form As New FormUrlEncodedContent(New Dictionary(Of String, String)() From {
                    {"client_id", _clientId},
                    {"device_code", deviceCode},
                    {"grant_type", "urn:ietf:params:oauth:grant-type:device_code"}
                })
                Dim req As New HttpRequestMessage(HttpMethod.Post, "https://github.com/login/oauth/access_token")
                req.Content = form
                req.Headers.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
                Dim r As Tuple(Of Integer, String) = SendText(req)
                Dim o As JObject = JObject.Parse(r.Item2)
                Dim e As String = JsonGet(o, "error")
                If e.Length = 0 Then
                    Dim tok As String = JsonGet(o, "access_token")
                    If tok.Length > 0 Then
                        _tokenStore.Save(tok)
                        Dim ok As New PollSuccess()
                        ok.Token = tok
                        Return ok
                    End If
                    Dim f0 As New PollFailed()
                    f0.Message = "Respons token kosong."
                    Return f0
                End If
                If e = "authorization_pending" Then
                    Return New PollPending()
                End If
                If e = "slow_down" Then
                    Dim sd As New PollSlowDown()
                    sd.NewIntervalSec = JsonGetInt(o, "interval", 5) + 5
                    Return sd
                End If
                If e = "access_denied" Then
                    Dim f1 As New PollFailed()
                    f1.Message = "Akses ditolak pengguna."
                    Return f1
                End If
                If e = "expired_token" Then
                    Dim f2 As New PollFailed()
                    f2.Message = "Kode kedaluwarsa. Mulai ulang login."
                    Return f2
                End If
                Dim desc2 As String = JsonGet(o, "error_description")
                Dim f3 As New PollFailed()
                f3.Message = If(desc2.Length > 0, desc2, e)
                Return f3
            Catch ex As GitHubException
                Dim f As New PollFailed()
                f.Message = ex.Message
                Return f
            Catch ex As Exception
                Dim f As New PollFailed()
                f.Message = ex.Message
                Return f
            End Try
        End Function

        ''' <summary>Poll loop with interval (+5s on slow_down) until success/failure/timeout.
        ''' Runs synchronously; call from a background thread (UI uses Task.Run).</summary>
        Public Function PollUntilDone(deviceCode As String, intervalSec As Integer, timeoutSec As Integer) As String
            Dim interval As Integer = intervalSec
            If interval < 1 Then interval = 5
            Dim elapsed As Integer = 0
            While True
                Dim r As Object = PollDeviceFlow(deviceCode)
                If TypeOf r Is PollSuccess Then
                    Return CType(r, PollSuccess).Token
                ElseIf TypeOf r Is PollPending Then
                    ' keep waiting
                ElseIf TypeOf r Is PollSlowDown Then
                    interval = CType(r, PollSlowDown).NewIntervalSec
                ElseIf TypeOf r Is PollFailed Then
                    Throw New GitHubException(CType(r, PollFailed).Message)
                End If
                If timeoutSec > 0 AndAlso elapsed >= timeoutSec Then
                    Throw New GitHubException("Timeout menunggu otorisasi GitHub. Mulai ulang login.")
                End If
                Thread.Sleep(interval * 1000)
                elapsed += interval
            End While
        End Function

        ''' <summary>Manual-token fallback: persist a pasted fine-grained/classic token.</summary>
        Public Sub SaveManualToken(token As String)
            _tokenStore.Save(If(token, "").Trim())
        End Sub

        ' ---------- Contents API ----------

        ''' <summary>Raw file text via Accept: application/vnd.github.raw+json.</summary>
        Public Function GetRawFile(path As String) As String
            Dim req As New HttpRequestMessage(HttpMethod.Get, ContentsUrl(path))
            ApplyAuth(req)
            req.Headers.Accept.Add(New MediaTypeWithQualityHeaderValue("application/vnd.github.raw+json"))
            req.Headers.Add("X-GitHub-Api-Version", "2022-11-28")
            Return SendText(req).Item2
        End Function

        Public Function GetPacket(path As String) As Packet
            Return JsonConvert.DeserializeObject(Of Packet)(GetRawFile(path))
        End Function

        Public Function GetPacketIndex(path As String) As PacketIndex
            Return JsonConvert.DeserializeObject(Of PacketIndex)(GetRawFile(path))
        End Function

        Public Function GetTasksYaml() As List(Of TasksEntry)
            Return TasksYaml.Parse(GetRawFile("tasks.yaml"))
        End Function

        ''' <summary>SHA of existing file at path, or Nothing if absent (404).</summary>
        Public Function GetFileSha(path As String) As String
            Try
                Dim req As New HttpRequestMessage(HttpMethod.Get, ContentsUrl(path))
                ApplyAuth(req)
                req.Headers.Accept.Add(New MediaTypeWithQualityHeaderValue("application/vnd.github+json"))
                req.Headers.Add("X-GitHub-Api-Version", "2022-11-28")
                Dim body As String = SendText(req).Item2
                Dim o As JObject = JObject.Parse(body)
                Return JsonGet(o, "sha")
            Catch ex As GitHubException
                If ex.Message.Contains("404") Then Return Nothing
                Throw
            End Try
        End Function

        ''' <summary>PUT file content (base64). Includes sha on overwrite. Callers gate
        ''' on validation; this client does 1 retry in PushChunkResult.</summary>
        Public Function PutFile(path As String, contentText As String, message As String, sha As String) As String
            Dim b64 As String = Convert.ToBase64String(Encoding.UTF8.GetBytes(contentText))
            Dim payload As New JObject()
            payload("message") = message
            payload("content") = b64
            payload("branch") = "main"
            If Not String.IsNullOrEmpty(sha) Then payload("sha") = sha
            Dim json As String = payload.ToString(Formatting.None)
            Dim req As New HttpRequestMessage(HttpMethod.Put, ContentsUrl(path))
            ApplyAuth(req)
            req.Headers.Accept.Add(New MediaTypeWithQualityHeaderValue("application/vnd.github+json"))
            req.Headers.Add("X-GitHub-Api-Version", "2022-11-28")
            req.Content = New StringContent(json, Encoding.UTF8, "application/json")
            Return SendText(req).Item2
        End Function

        ''' <summary>Push a chunk result with exactly ONE retry. Rate-limit is not retried.</summary>
        Public Sub PushChunkResult(path As String, resultJson As String, message As String)
            Dim last As Exception = Nothing
            For attempt As Integer = 0 To 1
                Try
                    Dim sha As String = GetFileSha(path)
                    PutFile(path, resultJson, message, sha)
                    Return
                Catch ex As GitHubException
                    If ex.Message.IndexOf("rate limit", StringComparison.OrdinalIgnoreCase) >= 0 Then Throw
                    last = ex
                    If attempt = 1 Then Throw
                Catch ex As IOException
                    last = ex
                    If attempt = 1 Then Throw
                Catch ex As HttpRequestException
                    last = ex
                    If attempt = 1 Then Throw
                End Try
            Next
            If last IsNot Nothing Then Throw last
            Throw New IOException("push gagal")
        End Sub

    End Class

End Namespace

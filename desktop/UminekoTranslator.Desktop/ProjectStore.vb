Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions
Imports Newtonsoft.Json

Namespace UminekoTranslator

    ''' <summary>.utproj projects + local draft autosave under
    ''' %LocalAppData%\UminekoTranslator\drafts\. Same shape as Android ProjectStore.kt.</summary>
    Public Class ProjectStore

        Private Shared ReadOnly DraftBase As String =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UminekoTranslator", "drafts")

        Public Shared Function ToUtProject(packetRelpath As String, results As Dictionary(Of Integer, String)) As UtProject
            Dim p As New UtProject()
            p.Version = 1
            p.PacketRelpath = If(packetRelpath, "")
            p.Results = New Dictionary(Of String, String)()
            If results IsNot Nothing Then
                For Each kv In results
                    p.Results(kv.Key.ToString()) = kv.Value
                Next
            End If
            p.SavedAt = DateTime.UtcNow.ToString("o")
            Return p
        End Function

        Public Shared Function ToResultMap(p As UtProject) As Dictionary(Of Integer, String)
            Dim m As New Dictionary(Of Integer, String)()
            If p Is Nothing OrElse p.Results Is Nothing Then Return m
            For Each kv In p.Results
                Dim n As Integer
                If Integer.TryParse(kv.Key, n) Then m(n) = kv.Value
            Next
            Return m
        End Function

        Public Shared Function ProjectToJson(p As UtProject) As String
            Return JsonConvert.SerializeObject(p, Formatting.Indented)
        End Function

        Public Shared Function ParseProject(json As String) As UtProject
            Return JsonConvert.DeserializeObject(Of UtProject)(json)
        End Function

        Public Shared Sub SaveProjectFile(path As String, p As UtProject)
            p.SavedAt = DateTime.UtcNow.ToString("o")
            File.WriteAllText(path, ProjectToJson(p), New UTF8Encoding(False))
        End Sub

        Public Shared Function LoadProjectFile(path As String) As UtProject
            Return ParseProject(File.ReadAllText(path, Encoding.UTF8))
        End Function

        Private Shared Function DraftFile(packetRelpath As String) As String
            Dim safe As String = Regex.Replace(If(packetRelpath, ""), "[^A-Za-z0-9._-]", "_")
            Return Path.Combine(DraftBase, safe & ".utproj")
        End Function

        Public Shared Sub SaveDraft(p As UtProject)
            Try
                Directory.CreateDirectory(DraftBase)
                SaveProjectFile(DraftFile(p.PacketRelpath), p)
            Catch ex As Exception
                ' autosave is best-effort; explicit Save/Open still surfaces errors
            End Try
        End Sub

        Public Shared Function LoadDraft(packetRelpath As String) As UtProject
            Try
                Dim f As String = DraftFile(packetRelpath)
                If Not File.Exists(f) Then Return Nothing
                Return LoadProjectFile(f)
            Catch ex As Exception
                Return Nothing
            End Try
        End Function

    End Class

End Namespace

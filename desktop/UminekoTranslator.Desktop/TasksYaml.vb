Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text.RegularExpressions

Namespace UminekoTranslator

    ''' <summary>Minimal parser for the exact shape gen_tasks.py writes: a top-level
    ''' list of maps with keys episode/file/chapter/status/translator/updated_at,
    ''' values plain or single/double-quoted. Same subset as Android TasksYaml.kt.</summary>
    Public Module TasksYaml

        Private ReadOnly KnownKeys As New HashSet(Of String)(New String() {"episode", "file", "chapter", "status", "translator", "updated_at"})

        Public Function Parse(text As String) As List(Of TasksEntry)
            Dim outList As New List(Of TasksEntry)()
            Dim cur As New Dictionary(Of String, String)()
            If text Is Nothing Then Return outList

            Using reader As New StringReader(text)
                Dim raw As String = reader.ReadLine()
                While raw IsNot Nothing
                    Dim line As String = raw.TrimEnd()
                    Dim trimmed As String = line.TrimStart()
                    If trimmed.Length = 0 OrElse trimmed.StartsWith("#") Then
                        raw = reader.ReadLine()
                        Continue While
                    End If
                    If trimmed.StartsWith("- episode:") OrElse trimmed.StartsWith("-episode:") Then
                        FlushInto(cur, outList)
                        cur = New Dictionary(Of String, String)()
                        Dim idx As Integer = trimmed.IndexOf("episode:", StringComparison.Ordinal)
                        cur("episode") = Unquote(trimmed.Substring(idx + "episode:".Length).Trim())
                        raw = reader.ReadLine()
                        Continue While
                    End If
                    Dim m As Match = Regex.Match(trimmed, "^([A-Za-z_]+):\s*(.*)$")
                    If m.Success Then
                        Dim key As String = m.Groups(1).Value
                        If KnownKeys.Contains(key) Then
                            cur(key) = Unquote(m.Groups(2).Value.Trim())
                        End If
                    End If
                    raw = reader.ReadLine()
                End While
            End Using
            FlushInto(cur, outList)
            Return outList
        End Function

        Private Sub FlushInto(cur As Dictionary(Of String, String), outList As List(Of TasksEntry))
            If cur.Count = 0 Then Return
            Dim e As New TasksEntry()
            e.Episode = GetOr(cur, "episode", "")
            e.File = GetOr(cur, "file", "")
            e.Chapter = GetOr(cur, "chapter", "")
            e.Status = GetOr(cur, "status", "belum")
            e.Translator = GetOr(cur, "translator", "")
            e.UpdatedAt = GetOr(cur, "updated_at", "")
            outList.Add(e)
        End Sub

        Private Function GetOr(d As Dictionary(Of String, String), k As String, fallback As String) As String
            Dim v As String = Nothing
            If d.TryGetValue(k, v) Then Return v
            Return fallback
        End Function

        Private Function Unquote(v As String) As String
            If v Is Nothing Then Return ""
            If v.Length >= 2 AndAlso v.StartsWith("'") AndAlso v.EndsWith("'") Then
                Return v.Substring(1, v.Length - 2).Replace("''", "'")
            End If
            If v.Length >= 2 AndAlso v.StartsWith("""") AndAlso v.EndsWith("""") Then
                Return v.Substring(1, v.Length - 2)
            End If
            Return v
        End Function

    End Module

End Namespace

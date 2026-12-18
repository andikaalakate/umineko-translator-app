Imports System
Imports System.Collections.Generic
Imports System.Text
Imports System.Text.RegularExpressions

Namespace UminekoTranslator

    ''' <summary>Local port of pipeline/check_chunk.py:validate_chunk + helpers in
    ''' pipeline/common.py (unwrap_backticks, strip_translator_notes, strip_all_tags,
    ''' extract_tag_signatures, extract_jp_inline_spans, extract_bracket_tokens)
    ''' + BANNED_TERM_RULES from pipeline/qa_scanner.py, filtered to HIGH/MEDIUM.
    ''' Faithful port of android/.../data/ChunkValidator.kt (same rule order).
    ''' Error strings mirror the Python messages verbatim: "L&lt;n&gt;: ...".</summary>
    Public Module ChunkValidator

        Private Class BannedRule
            Public Label As String
            Public Pattern As Regex
            Public Severity As String
            Public Advice As String
            Public Sub New(label As String, regex As Regex, severity As String, advice As String)
                Me.Label = label
                Me.Pattern = regex
                Me.Severity = severity
                Me.Advice = advice
            End Sub
        End Class

        Private Function Rx(p As String, ignoreCase As Boolean) As Regex
            If ignoreCase Then
                Return New Regex(p, RegexOptions.IgnoreCase)
            End If
            Return New Regex(p)
        End Function

        Private ReadOnly BANNED As New List(Of BannedRule)(New BannedRule() {
            New BannedRule("Taman Emas", Rx("\btaman emas\b", True), "HIGH", "Gunakan 'Tanah Emas' untuk Golden Land."),
            New BannedRule("Negeri Emas", Rx("\bnegeri emas\b", True), "HIGH", "Gunakan 'Tanah Emas' untuk Golden Land."),
            New BannedRule("Dunia Emas", Rx("\bdunia emas\b", True), "HIGH", "Gunakan 'Tanah Emas' untuk Golden Land."),
            New BannedRule("Perabot", Rx("\bperabot(?:an)?\b", True), "MEDIUM", "Untuk istilah sihir gunakan 'furnitur', bukan 'perabot'."),
            New BannedRule("Penyihir Tak Terbatas", Rx("\bpenyihir tak terbatas\b", True), "HIGH", "Gunakan 'Penyihir Tanpa Akhir'."),
            New BannedRule("Sihir Tak Terbatas", Rx("\bsihir tak terbatas\b", True), "MEDIUM", "Konsistenkan dengan Tanpa Akhir: 'Sihir Tanpa Akhir'."),
            New BannedRule("Penyihir Tak Berujung", Rx("\bpenyihir tak berujung\b", True), "MEDIUM", "Gunakan 'Penyihir Tanpa Akhir'."),
            New BannedRule("Penyihir Abadi", Rx("\bpenyihir abadi\b", True), "MEDIUM", "Gunakan 'Penyihir Tanpa Akhir'."),
            New BannedRule("Truth IDN lama (gunakan Red/Blue/Gold Truth)",
                Rx("\b[Kk]ebenaran (?:[Mm]erah|[Bb]iru|[Ee]mas|[Kk]eemasan)\b", False), "HIGH",
                "Kebijakan retensi Inggris: gunakan Red Truth / Blue Truth / Gold(en) Truth."),
            New BannedRule("Tombak Api Penyucian", Rx("\btombak api penyucian\b", True), "MEDIUM",
                "Standar kanon Chiru: 'Tujuh Pasak Api Penyucian'."),
            New BannedRule("Sakutaro tanpa u", Rx("\bsakutaro\b(?!u)", True), "MEDIUM",
                "Standar menu.txt Chiru: 'Sakutarou'."),
            New BannedRule("Lowercase 'anda'", Rx("\banda\b", False), "MEDIUM",
                "Sapaan formal 'Anda' wajib diawali huruf kapital."),
            New BannedRule("Spasi sebelum tanda baca", Rx("(?<!\.) [?!,;:]", False), "MEDIUM",
                "Hapus spasi berlebih sebelum tanda baca.")
        })

        Private ReadOnly PARAM_TAGS As New HashSet(Of String)(New String() {"p", "e", "f", "c", "a", "m", "o", "g", "y", "n", "loghint"})
        Private ReadOnly NOTE_TAGS As New HashSet(Of String)(New String() {"NOTE", "Comment", "FIXME"})
        Private ReadOnly LEAKS As String() = New String() {"{NOTE:", "{Comment:", "{FIXME", "{rubi:"}

        Public Class Unwrapped
            Public HasBackticks As Boolean
            Public Inner As String
            Public LeadSpace As Boolean
            Public TrailSpace As Boolean
        End Class

        Public Class StripResult
            Public Text As String
            Public Extracted As New List(Of String)()
        End Class

        Private Function Nz(s As String) As String
            If s Is Nothing Then Return ""
            Return s
        End Function

        ''' <summary>common.unwrap_backticks</summary>
        Public Function UnwrapBackticks(rawRaw As String) As Unwrapped
            Dim raw As String = Nz(rawRaw)
            Dim u As New Unwrapped()
            If raw.Length = 0 Then
                u.HasBackticks = False
                u.Inner = ""
                u.LeadSpace = False
                u.TrailSpace = False
                Return u
            End If
            Dim stripped As String = raw.TrimEnd(New Char() {Microsoft.VisualBasic.ChrW(13), Microsoft.VisualBasic.ChrW(10)})
            If stripped.Length >= 2 AndAlso stripped.StartsWith("`") AndAlso stripped.EndsWith("`") Then
                Dim inner As String = stripped.Substring(1, stripped.Length - 2)
                u.HasBackticks = True
                u.Inner = inner
                u.LeadSpace = inner.StartsWith(" ")
                u.TrailSpace = inner.EndsWith(" ")
            Else
                u.HasBackticks = False
                u.Inner = stripped
                u.LeadSpace = stripped.StartsWith(" ")
                u.TrailSpace = stripped.EndsWith(" ")
            End If
            Return u
        End Function

        ''' <summary>common.strip_translator_notes: remove balanced {NOTE}/{Comment}/{FIXME} spans.</summary>
        Public Function StripTranslatorNotes(textRaw As String) As StripResult
            Dim text As String = Nz(textRaw)
            Dim res As New StripResult()
            Dim outSb As New StringBuilder()
            Dim i As Integer = 0
            Dim n As Integer = text.Length
            While i < n
                If text(i) = "{"c Then
                    Dim depth As Integer = 0
                    Dim j As Integer = i
                    While j < n
                        If text(j) = "{"c Then
                            depth += 1
                        ElseIf text(j) = "}"c Then
                            depth -= 1
                            If depth = 0 Then Exit While
                        End If
                        j += 1
                    End While
                    If j < n AndAlso depth = 0 Then
                        Dim body As String = text.Substring(i + 1, j - (i + 1))
                        Dim colonIdx As Integer = body.IndexOf(":")
                        Dim tagName As String
                        If colonIdx >= 0 Then tagName = body.Substring(0, colonIdx) Else tagName = body
                        tagName = tagName.TrimEnd("?"c)
                        If NOTE_TAGS.Contains(tagName) OrElse body.StartsWith("FIXME") Then
                            res.Extracted.Add(text.Substring(i, j - i + 1))
                            i = j + 1
                            Continue While
                        End If
                    End If
                End If
                outSb.Append(text(i))
                i += 1
            End While
            res.Text = outSb.ToString()
            Return res
        End Function

        ''' <summary>common.strip_all_tags (notes removed; ruby/param/wrapper tags -> display;
        ''' {n|0|t|qt} -> space; whitespace collapsed).</summary>
        Public Function StripAllTags(textRaw As String) As String
            Dim cur As String = StripTranslatorNotes(textRaw).Text
            Dim prev As String = Nothing
            Do
                prev = cur
                cur = Regex.Replace(cur, "\{ruby:([^{}:]+):[^{}]*\}", "$1")
                cur = Regex.Replace(cur, "\{(?:p|e|f|c|a|m|o|g|y|n|loghint):[^{}:]*:([^{}]*)\}", "$1")
                cur = Regex.Replace(cur, "\{(?:i|nobr|nobreak):([^{}]*)\}", "$1")
                cur = Regex.Replace(cur, "\{(?:n|0|t|qt)\}", " ")
            Loop While prev <> cur
            Return Regex.Replace(cur, "\s+", " ").Trim()
        End Function

        ''' <summary>common.extract_tag_signatures — same walk/semantics as Python.</summary>
        Public Function ExtractTagSignatures(innerTextRaw As String) As List(Of String)
            Dim cleaned As String = StripTranslatorNotes(innerTextRaw).Text
            Dim sigs As New List(Of String)()
            Dim i As Integer = 0
            Dim n As Integer = cleaned.Length
            While i < n
                If cleaned(i) = "{"c Then
                    Dim j As Integer = i + 1
                    While j < n AndAlso cleaned(j) <> ":"c AndAlso cleaned(j) <> "}"c
                        j += 1
                    End While
                    Dim tagName As String = cleaned.Substring(i + 1, j - (i + 1))
                    If j < n AndAlso cleaned(j) = "}"c Then
                        sigs.Add("{" & tagName & "}")
                    ElseIf j < n AndAlso cleaned(j) = ":"c Then
                        If PARAM_TAGS.Contains(tagName) Then
                            Dim k As Integer = j + 1
                            While k < n AndAlso cleaned(k) <> ":"c AndAlso cleaned(k) <> "}"c
                                k += 1
                            End While
                            Dim param As String = cleaned.Substring(j + 1, k - (j + 1))
                            If tagName = "c" Then param = param.ToLowerInvariant()
                            sigs.Add("{" & tagName & ":" & param & "}")
                        Else
                            sigs.Add("{" & tagName & ":}")
                        End If
                    End If
                End If
                i += 1
            End While
            Return sigs
        End Function

        Private Class BalancedTag
            Public Raw As String
            Public Name As String
            Public Payload As String
            Public StartIdx As Integer
        End Class

        Private Function IterBalancedTags(textRaw As String) As List(Of BalancedTag)
            Dim text As String = Nz(textRaw)
            Dim results As New List(Of BalancedTag)()
            Dim stack As New List(Of Integer)()
            For i As Integer = 0 To text.Length - 1
                If text(i) = "{"c Then
                    stack.Add(i)
                ElseIf text(i) = "}"c Then
                    If stack.Count > 0 Then
                        Dim start As Integer = stack(stack.Count - 1)
                        stack.RemoveAt(stack.Count - 1)
                        Dim raw As String = text.Substring(start, i - start + 1)
                        Dim body As String = raw.Substring(1, raw.Length - 2)
                        Dim bt As New BalancedTag()
                        bt.Raw = raw
                        bt.StartIdx = start
                        If body.StartsWith("FIXME") Then
                            bt.Name = "FIXME"
                            bt.Payload = body
                        Else
                            Dim colon As Integer = body.IndexOf(":")
                            If colon >= 0 Then
                                bt.Name = body.Substring(0, colon)
                                bt.Payload = body.Substring(colon + 1)
                            Else
                                bt.Name = body
                                bt.Payload = ""
                            End If
                        End If
                        results.Add(bt)
                    End If
                End If
            Next
            ' sorted by start
            results.Sort(Function(a, b) a.StartIdx.CompareTo(b.StartIdx))
            Return results
        End Function

        ''' <summary>common.extract_jp_inline_spans: p payload first part in {0,4}, raw text, SORTED.</summary>
        Public Function ExtractJpInlineSpans(innerTextRaw As String) As List(Of String)
            Dim spans As New List(Of String)()
            For Each tag In IterBalancedTags(innerTextRaw)
                If tag.Name = "p" Then
                    Dim colon As Integer = NZ(tag.Payload).IndexOf(":")
                    If colon >= 0 Then
                        Dim first As String = tag.Payload.Substring(0, colon)
                        If first = "0" OrElse first = "4" Then spans.Add(tag.Raw)
                    End If
                End If
            Next
            spans.Sort()
            Return spans
        End Function

        ''' <summary>common.extract_bracket_tokens</summary>
        Public Function ExtractBracketTokens(innerTextRaw As String) As List(Of String)
            Dim outList As New List(Of String)()
            Dim m As Match = Regex.Match(Nz(innerTextRaw), "\[([^\]]+)\]")
            While m.Success
                outList.Add(m.Groups(1).Value)
                m = m.NextMatch()
            End While
            Return outList
        End Function

        Private Function MultisetMinus(a As List(Of String), b As List(Of String)) As List(Of String)
            Dim counts As New Dictionary(Of String, Integer)()
            For Each x In b
                Dim c As Integer = 0
                If counts.TryGetValue(x, c) Then counts(x) = c + 1 Else counts(x) = 1
            Next
            Dim outList As New List(Of String)()
            For Each x In a
                Dim c As Integer = 0
                If counts.TryGetValue(x, c) AndAlso c > 0 Then
                    counts(x) = c - 1
                Else
                    outList.Add(x)
                End If
            Next
            Return outList
        End Function

        Private Function CountsEqual(a As List(Of String), b As List(Of String)) As Boolean
            Dim ca As New Dictionary(Of String, Integer)()
            For Each x In a
                Dim c As Integer = 0
                If ca.TryGetValue(x, c) Then ca(x) = c + 1 Else ca(x) = 1
            Next
            Dim cb As New Dictionary(Of String, Integer)()
            For Each x In b
                Dim c As Integer = 0
                If cb.TryGetValue(x, c) Then cb(x) = c + 1 Else cb(x) = 1
            Next
            If ca.Count <> cb.Count Then Return False
            For Each kv In ca
                Dim c As Integer = 0
                If Not cb.TryGetValue(kv.Key, c) OrElse c <> kv.Value Then Return False
            Next
            Return True
        End Function

        Private Function JoinList(xs As List(Of String)) As String
            Return "[" & String.Join(", ", xs.ToArray()) & "]"
        End Function

        ''' <summary>check_chunk.validate_chunk over in-memory packet + result map. Order &amp; messages = Python.</summary>
        Public Function Validate(packet As Packet, outMapRaw As Dictionary(Of Integer, String)) As List(Of String)
            Dim errors As New List(Of String)()
            Dim outMap As Dictionary(Of Integer, String) = outMapRaw
            If outMap Is Nothing Then outMap = New Dictionary(Of Integer, String)()
            If packet Is Nothing OrElse packet.Items Is Nothing Then Return errors
            For Each it In packet.Items
                Dim ln As Integer = it.Line
                Dim idnRaw As String = Nothing
                If Not outMap.TryGetValue(ln, idnRaw) Then
                    errors.Add("L" & ln & ": missing translation entry")
                    Continue For
                End If
                idnRaw = Nz(idnRaw)
                Dim enRaw As String = Nz(it.En)

                If enRaw.Length = 0 Then
                    If idnRaw.Length <> 0 Then errors.Add("L" & ln & ": expected empty string for blank source line")
                    Continue For
                End If
                If idnRaw.Length = 0 Then
                    errors.Add("L" & ln & ": empty translation for non-empty source")
                    Continue For
                End If
                If idnRaw <> idnRaw.TrimEnd(New Char() {" "c, Microsoft.VisualBasic.ChrW(9), Microsoft.VisualBasic.ChrW(13), Microsoft.VisualBasic.ChrW(10)}) Then
                    errors.Add("L" & ln & ": trailing whitespace outside backticks")
                End If
                Dim idnU As Unwrapped = UnwrapBackticks(idnRaw)
                Dim enU As Unwrapped = UnwrapBackticks(enRaw)

                If it.HasBackticks AndAlso Not idnU.HasBackticks Then
                    errors.Add("L" & ln & ": must start and end with single backtick `...`")
                End If
                If idnU.Inner.Contains("`") Then errors.Add("L" & ln & ": stray backtick inside text")
                If idnU.TrailSpace AndAlso Not (it.Classification = "NON_TRANSLATABLE" AndAlso idnRaw = enRaw) Then
                    errors.Add("L" & ln & ": remove trailing space inside closing backtick")
                End If
                If enU.LeadSpace AndAlso Not idnU.LeadSpace Then
                    errors.Add("L" & ln & ": source starts with leading space inside backtick ([LEAD_SP]) -> preserve leading space")
                End If
                For Each leak In LEAKS
                    If idnU.Inner.Contains(leak) Then errors.Add("L" & ln & ": forbidden tag " & leak & " in output")
                Next
                Dim enClean As String = StripTranslatorNotes(enU.Inner).Text
                Dim enSigs As List(Of String) = ExtractTagSignatures(enU.Inner)
                Dim idnSigs As List(Of String) = ExtractTagSignatures(idnU.Inner)
                If Not CountsEqual(enSigs, idnSigs) Then
                    Dim missing As List(Of String) = MultisetMinus(enSigs, idnSigs)
                    Dim extra As List(Of String) = MultisetMinus(idnSigs, enSigs)
                    errors.Add("L" & ln & ": tag mismatch — missing=" & JoinList(missing) & ", extra=" & JoinList(extra))
                End If
                Dim enSpans As List(Of String) = ExtractJpInlineSpans(enU.Inner)
                Dim idnSpans As List(Of String) = ExtractJpInlineSpans(idnU.Inner)
                Dim spansEqual As Boolean = (enSpans.Count = idnSpans.Count)
                If spansEqual Then
                    For idx As Integer = 0 To enSpans.Count - 1
                        If enSpans(idx) <> idnSpans(idx) Then spansEqual = False
                    Next
                End If
                If Not spansEqual Then
                    errors.Add("L" & ln & ": Japanese inline span {p:0:...}/{p:4:...} altered")
                End If
                If Not CountsEqual(ExtractBracketTokens(enClean), ExtractBracketTokens(idnU.Inner)) Then
                    errors.Add("L" & ln & ": bracket token mismatch")
                End If
                Dim plainIdn As String = StripAllTags(idnU.Inner)
                For Each b In BANNED
                    If b.Pattern.IsMatch(plainIdn) Then
                        errors.Add("L" & ln & ": banned/flagged term [" & b.Label & "] -> " & b.Advice)
                    End If
                Next
            Next
            Return errors
        End Function

        Public Function Validate(packet As Packet, result As ChunkResult) As List(Of String)
            If result Is Nothing Then Return Validate(packet, New Dictionary(Of Integer, String)())
            Return Validate(packet, result.ToMap())
        End Function

        ''' <summary>Errors for a single line (editor realtime badges).</summary>
        Public Function ValidateLine(packet As Packet, item As PacketItem, outMap As Dictionary(Of Integer, String)) As List(Of String)
            Dim singlePkt As New Packet()
            singlePkt.Meta = packet.Meta
            singlePkt.Items = New List(Of PacketItem)()
            singlePkt.Items.Add(item)
            Return Validate(singlePkt, outMap)
        End Function

    End Module

End Namespace

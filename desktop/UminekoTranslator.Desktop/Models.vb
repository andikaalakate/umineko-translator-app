Imports System
Imports System.Collections.Generic
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Namespace UminekoTranslator

    ''' <summary>Shared packet/result models. JSON keys are the snake_case keys the
    ''' pipeline (context_builder.py / serializer.py) writes — exact names locked to
    ''' the Android models in app/android/.../data/Models.kt.</summary>
    Public Class Packet
        <JsonProperty("meta")>
        Public Property Meta As PacketMeta = New PacketMeta()
        <JsonProperty("items")>
        Public Property Items As List(Of PacketItem) = New List(Of PacketItem)()
    End Class

    Public Class PacketMeta
        <JsonProperty("episode")>
        Public Property Episode As String = ""
        <JsonProperty("file")>
        Public Property File As String = ""
        <JsonProperty("chunk_index")>
        Public Property ChunkIndex As Integer = 0
        <JsonProperty("total_chunks")>
        Public Property TotalChunks As Integer = 0
        <JsonProperty("line_start")>
        Public Property LineStart As Integer = 0
        <JsonProperty("line_end")>
        Public Property LineEnd As Integer = 0
        <JsonProperty("entry_count")>
        Public Property EntryCount As Integer = 0
        <JsonProperty("translatable_count")>
        Public Property TranslatableCount As Integer = 0
        <JsonProperty("prev_context")>
        Public Property PrevContext As List(Of ContextLine) = New List(Of ContextLine)()
        <JsonProperty("next_context")>
        Public Property NextContext As List(Of ContextLine) = New List(Of ContextLine)()
        <JsonProperty("speakers_in_chunk")>
        Public Property SpeakersInChunk As Dictionary(Of String, SpeakerInfo) = New Dictionary(Of String, SpeakerInfo)()
        <JsonProperty("matched_glossary")>
        Public Property MatchedGlossary As List(Of GlossaryHit) = New List(Of GlossaryHit)()
    End Class

    Public Class ContextLine
        <JsonProperty("line")>
        Public Property Line As Integer = 0
        <JsonProperty("speaker_id")>
        Public Property SpeakerId As String = ""
        <JsonProperty("en")>
        Public Property En As String = ""
        <JsonProperty("idn")>
        Public Property Idn As String = Nothing
    End Class

    Public Class SpeakerInfo
        <JsonProperty("name")>
        Public Property Name As String = ""
        <JsonProperty("role")>
        Public Property Role As String = ""
        <JsonProperty("voice_profile")>
        Public Property VoiceProfile As String = ""
    End Class

    Public Class GlossaryHit
        <JsonProperty("source")>
        Public Property Source As String = ""
        <JsonProperty("target")>
        Public Property Target As String = ""
        <JsonProperty("category")>
        Public Property Category As String = ""
        <JsonProperty("status")>
        Public Property Status As String = ""
        <JsonProperty("notes")>
        Public Property Notes As String = ""
    End Class

    Public Class TmMatch
        <JsonProperty("translation")>
        Public Property Translation As String = ""
        <JsonProperty("speaker")>
        Public Property Speaker As String = ""
        <JsonProperty("chapter")>
        Public Property Chapter As String = ""
        <JsonProperty("confidence")>
        Public Property Confidence As Double = 0
    End Class

    Public Class PacketItem
        <JsonProperty("line")>
        Public Property Line As Integer = 0
        <JsonProperty("game_line")>
        Public Property GameLine As JToken = Nothing
        <JsonProperty("game_cmd")>
        Public Property GameCmd As String = ""
        <JsonProperty("label")>
        Public Property Label As String = ""
        <JsonProperty("scene_comment")>
        Public Property SceneComment As String = ""
        <JsonProperty("speaker_id")>
        Public Property SpeakerId As String = ""
        <JsonProperty("speaker_name")>
        Public Property SpeakerName As String = ""
        <JsonProperty("context_type")>
        Public Property ContextType As String = ""
        <JsonProperty("classification")>
        Public Property Classification As String = ""
        <JsonProperty("status")>
        Public Property Status As String = ""
        <JsonProperty("has_backticks")>
        Public Property HasBackticks As Boolean = True
        <JsonProperty("lead_space_inside")>
        Public Property LeadSpaceInside As Boolean = False
        <JsonProperty("entry_brace_depth")>
        Public Property EntryBraceDepth As Integer = 0
        <JsonProperty("en")>
        Public Property En As String = ""
        <JsonProperty("en_clean")>
        Public Property EnClean As String = ""
        <JsonProperty("jp")>
        Public Property Jp As String = ""
        <JsonProperty("existing_idn")>
        Public Property ExistingIdn As String = ""
        <JsonProperty("tags_required")>
        Public Property TagsRequired As List(Of String) = New List(Of String)()
        <JsonProperty("jp_inline_spans")>
        Public Property JpInlineSpans As List(Of String) = New List(Of String)()
        <JsonProperty("brackets_required")>
        Public Property BracketsRequired As List(Of String) = New List(Of String)()
        <JsonProperty("translator_notes")>
        Public Property TranslatorNotes As List(Of String) = New List(Of String)()
        <JsonProperty("tm_matches")>
        Public Property TmMatches As List(Of TmMatch) = New List(Of TmMatch)()

        Public ReadOnly Property IsNonTranslatable As Boolean
            Get
                Return Classification = "NON_TRANSLATABLE"
            End Get
        End Property
    End Class

    ''' <summary>Translator output file: {"items":[{"line":&lt;int&gt;,"idn":&lt;str&gt;}]}.
    ''' Serialized manually by ChunkResult.ToJson via Newtonsoft so ordering/keys stay exact.</summary>
    Public Class ChunkResultItem
        <JsonProperty("line")>
        Public Property Line As Integer
        <JsonProperty("idn")>
        Public Property Idn As String = ""
    End Class

    Public Class ChunkResult
        <JsonProperty("items")>
        Public Property Items As List(Of ChunkResultItem) = New List(Of ChunkResultItem)()

        Public Function ToJson() As String
            Return JsonConvert.SerializeObject(Me)
        End Function

        Public Function ToMap() As Dictionary(Of Integer, String)
            Dim m As New Dictionary(Of Integer, String)()
            For Each it In Items
                m(it.Line) = it.Idn
            Next
            Return m
        End Function

        Public Shared Function FromMap(map As Dictionary(Of Integer, String)) As ChunkResult
            Dim r As New ChunkResult()
            Dim keys As New List(Of Integer)(map.Keys)
            keys.Sort()
            For Each k In keys
                r.Items.Add(New ChunkResultItem() With {.Line = k, .Idn = map(k)})
            Next
            Return r
        End Function

        Public Shared Function Parse(json As String) As ChunkResult
            Dim r As ChunkResult = JsonConvert.DeserializeObject(Of ChunkResult)(json)
            If r Is Nothing Then r = New ChunkResult()
            If r.Items Is Nothing Then r.Items = New List(Of ChunkResultItem)()
            Return r
        End Function
    End Class

    ''' <summary>&lt;stem&gt;_index.json: {episode,file,total_lines,chunks,packets[]}.</summary>
    Public Class PacketIndex
        <JsonProperty("episode")>
        Public Property Episode As String = ""
        <JsonProperty("file")>
        Public Property File As String = ""
        <JsonProperty("total_lines")>
        Public Property TotalLines As Integer = 0
        <JsonProperty("chunks")>
        Public Property Chunks As Integer = 0
        <JsonProperty("packets")>
        Public Property Packets As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>One tasks.yaml entry (subset parser in TasksYaml.vb).</summary>
    Public Class TasksEntry
        Public Property Episode As String = ""
        Public Property File As String = ""
        Public Property Chapter As String = ""
        Public Property Status As String = "belum"
        Public Property Translator As String = ""
        Public Property UpdatedAt As String = ""
    End Class

    ''' <summary>.utproj project file (TsukiRe .tsproj analogue):
    ''' {version, packet_relpath, results:{line:idn}, saved_at}.</summary>
    Public Class UtProject
        <JsonProperty("version")>
        Public Property Version As Integer = 1
        <JsonProperty("packet_relpath")>
        Public Property PacketRelpath As String = ""
        <JsonProperty("results")>
        Public Property Results As Dictionary(Of String, String) = New Dictionary(Of String, String)()
        <JsonProperty("saved_at")>
        Public Property SavedAt As String = ""
    End Class

End Namespace

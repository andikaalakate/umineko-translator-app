Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports Newtonsoft.Json

Namespace UminekoTranslator

    ''' <summary>TsukiRe-like layout (fungsi saja): tree kiri (episode > file),
    ''' grid tengah (baris chunk), panel detail kanan, progress bar atas.
    ''' Push hanya aktif bila validasi lolos (errors kosong) — identik Android.</summary>
    Public Class MainForm
        Inherits Form

        Private ReadOnly _tokenStore As New TokenStore()
        Private ReadOnly _client As GitHubClient
        Private _packet As Packet = Nothing
        Private _packetRelpath As String = ""
        Private _packetLocalPath As String = ""
        Private _results As New Dictionary(Of Integer, String)()
        Private _currentLine As Integer = -1
        Private _currentItem As PacketItem = Nothing
        Private _tasks As List(Of TasksEntry) = Nothing
        Private _suppressDetail As Boolean = False

        Public Sub New()
            InitializeComponent()
            _client = New GitHubClient(_tokenStore, Config.GitHubClientId)
            Dim tok As String = _tokenStore.Load()
            If Not String.IsNullOrEmpty(tok) Then
                SetStatus("Sudah login (token tersimpan).")
            Else
                SetStatus("Belum login — klik Login GitHub atau Open Packet (file lokal).")
            End If
        End Sub

        ' ---------- helpers ----------

        Private Sub SetStatus(s As String)
            lblStatus.Text = s
        End Sub

        Private Function Nzs(s As String) As String
            If s Is Nothing Then Return ""
            Return s
        End Function

        Private Function CurrentErrors() As List(Of String)
            If _packet Is Nothing Then Return New List(Of String)()
            Return ChunkValidator.Validate(_packet, _results)
        End Function

        Private Sub SaveCurrentEdit()
            If _suppressDetail Then Return
            If _currentLine < 0 Then Return
            _results(_currentLine) = txtIdn.Text
        End Sub

        Private Sub AutosaveDraft()
            If _packet Is Nothing Then Return
            Dim rel As String = If(String.IsNullOrWhiteSpace(_packetRelpath), _packetLocalPath, _packetRelpath)
            ProjectStore.SaveDraft(ProjectStore.ToUtProject(rel, _results))
        End Sub

        Private Sub RefreshProgress()
            If _packet Is Nothing Then
                lblProgress.Text = "Progres chunk: -"
                pbarProgress.Maximum = 100
                pbarProgress.Value = 0
                btnPush.Enabled = False
                Return
            End If
            Dim total As Integer = _packet.Items.Count
            Dim filled As Integer = 0
            Dim translatable As Integer = 0
            For Each it In _packet.Items
                If Not it.IsNonTranslatable Then translatable += 1
                Dim v As String = Nothing
                If _results.TryGetValue(it.Line, v) AndAlso Not String.IsNullOrEmpty(v) Then filled += 1
            Next
            Dim errs As List(Of String) = CurrentErrors()
            lblProgress.Text = "Progres chunk: " & filled & "/" & total & " terisi (" & translatable & " translatable), " & errs.Count & " error validasi"
            pbarProgress.Maximum = Math.Max(1, total)
            pbarProgress.Value = Math.Min(total, filled)
            btnPush.Enabled = (errs.Count = 0 AndAlso total > 0)
        End Sub

        Private Sub RefreshGridStates()
            ' Recompute per-row state cheaply: re-validate single line only for visible rows is fine for chunk sizes.
            For r As Integer = 0 To dgvItems.Rows.Count - 1
                Dim lineObj As Object = dgvItems.Rows(r).Cells(0).Value
                If lineObj Is Nothing Then Continue For
                Dim ln As Integer = CInt(lineObj)
                Dim item As PacketItem = FindItem(ln)
                If item Is Nothing Then Continue For
                Dim state As String
                If item.IsNonTranslatable Then
                    state = "NON_TRANSLATABLE"
                Else
                    Dim v As String = Nothing
                    If Not _results.TryGetValue(ln, v) OrElse String.IsNullOrEmpty(v) Then
                        state = "belum"
                    Else
                        Dim lineErrs As List(Of String) = ChunkValidator.ValidateLine(_packet, item, _results)
                        If lineErrs.Count = 0 Then state = "ok" Else state = "error"
                    End If
                End If
                dgvItems.Rows(r).Cells(3).Value = state
            Next
        End Sub

        Private Function FindItem(line As Integer) As PacketItem
            If _packet Is Nothing Then Return Nothing
            For Each it In _packet.Items
                If it.Line = line Then Return it
            Next
            Return Nothing
        End Function

        ' ---------- detail panel ----------

        Private Sub ShowItem(item As PacketItem)
            _suppressDetail = True
            Try
                _currentItem = item
                _currentLine = item.Line
                lblDetailLine.Text = "Baris " & item.Line & " — " & Nzs(item.Classification) & If(item.IsNonTranslatable, " (read-only)", "")
                txtEn.Text = item.En
                txtJp.Text = item.Jp
                txtExisting.Text = item.ExistingIdn

                lstTm.Items.Clear()
                If item.TmMatches IsNot Nothing Then
                    For Each tm In item.TmMatches
                        lstTm.Items.Add(Nzs(tm.Translation) & "  [" & Nzs(tm.Speaker) & " / " & Nzs(tm.Chapter) & ", " & tm.Confidence.ToString("0.00") & "]")
                    Next
                End If

                lstGlossary.Items.Clear()
                If _packet IsNot Nothing AndAlso _packet.Meta IsNot Nothing AndAlso _packet.Meta.MatchedGlossary IsNot Nothing Then
                    For Each g In _packet.Meta.MatchedGlossary
                        lstGlossary.Items.Add(Nzs(g.Source) & " -> " & Nzs(g.Target) & " (" & Nzs(g.Category) & ")")
                    Next
                End If

                Dim spkText As String = Nzs(item.SpeakerName) & " (" & Nzs(item.SpeakerId) & ")"
                If _packet IsNot Nothing AndAlso _packet.Meta IsNot Nothing AndAlso _packet.Meta.SpeakersInChunk IsNot Nothing _
                   AndAlso _packet.Meta.SpeakersInChunk.ContainsKey(item.SpeakerId) Then
                    Dim sp As SpeakerInfo = _packet.Meta.SpeakersInChunk(item.SpeakerId)
                    spkText = spkText & " — " & Nzs(sp.Name) & " / " & Nzs(sp.Role) & " / " & Nzs(sp.VoiceProfile)
                End If
                txtSpeaker.Text = spkText

                Dim v As String = Nothing
                If _results.TryGetValue(item.Line, v) Then
                    txtIdn.Text = v
                ElseIf Not String.IsNullOrEmpty(item.ExistingIdn) Then
                    txtIdn.Text = item.ExistingIdn
                Else
                    txtIdn.Text = ""
                End If
                txtIdn.ReadOnly = item.IsNonTranslatable

                ' prev/next context (expandable text block; always visible)
                Dim sb As New StringBuilder()
                If _packet IsNot Nothing AndAlso _packet.Meta IsNot Nothing Then
                    If _packet.Meta.PrevContext IsNot Nothing Then
                        For Each c In _packet.Meta.PrevContext
                            sb.AppendLine("[prev L" & c.Line & "] " & Nzs(c.En))
                        Next
                    End If
                    If _packet.Meta.NextContext IsNot Nothing Then
                        For Each c In _packet.Meta.NextContext
                            sb.AppendLine("[next L" & c.Line & "] " & Nzs(c.En))
                        Next
                    End If
                End If
                txtContext.Text = sb.ToString()

                RefreshLineErrors(item)
            Finally
                _suppressDetail = False
            End Try
        End Sub

        Private Sub RefreshLineErrors(item As PacketItem)
            If _packet Is Nothing OrElse item Is Nothing Then
                txtErrors.Text = ""
                Return
            End If
            Dim errs As List(Of String) = ChunkValidator.ValidateLine(_packet, item, _results)
            txtErrors.Text = String.Join(Environment.NewLine, errs.ToArray())
        End Sub

        Private Sub txtIdn_TextChanged(sender As Object, e As EventArgs) Handles txtIdn.TextChanged
            If _suppressDetail Then Return
            SaveCurrentEdit()
            If _currentItem IsNot Nothing Then RefreshLineErrors(_currentItem)
            RefreshProgress()
            RefreshGridStates()
            AutosaveDraft()
        End Sub

        Private Sub lstTm_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lstTm.SelectedIndexChanged
            If _suppressDetail Then Return
            If lstTm.SelectedItem Is Nothing OrElse _currentItem Is Nothing Then Return
            Dim idx As Integer = lstTm.SelectedIndex
            If _currentItem.TmMatches IsNot Nothing AndAlso idx >= 0 AndAlso idx < _currentItem.TmMatches.Count Then
                txtIdn.Text = _currentItem.TmMatches(idx).Translation
            End If
        End Sub

        Private Sub dgvItems_SelectionChanged(sender As Object, e As EventArgs) Handles dgvItems.SelectionChanged
            If dgvItems.CurrentRow Is Nothing Then Return
            Dim lineObj As Object = dgvItems.CurrentRow.Cells(0).Value
            If lineObj Is Nothing Then Return
            SaveCurrentEdit()
            Dim item As PacketItem = FindItem(CInt(lineObj))
            If item IsNot Nothing Then ShowItem(item)
        End Sub

        ' ---------- top buttons ----------

        Private Sub btnLogin_Click(sender As Object, e As EventArgs) Handles btnLogin.Click
            Using dlg As New LoginForm(_client)
                dlg.ShowDialog(Me)
                If Not String.IsNullOrEmpty(dlg.LoggedInToken) Then
                    SetStatus("Login berhasil.")
                End If
            End Using
            TryLoadTasksAsync()
        End Sub

        Private Async Sub TryLoadTasksAsync()
            Try
                Dim tasks As List(Of TasksEntry) = Await Task.Run(Function() _client.GetTasksYaml())
                _tasks = tasks
                BuildTreeFromTasks(tasks)
                SetStatus("tasks.yaml dimuat: " & tasks.Count & " entri.")
            Catch ex As Exception
                ' offline/no token: tree stays as-is (Open Packet lokal tetap jalan)
                SetStatus("tasks.yaml tidak dimuat (" & ex.Message & ") — Open Packet lokal tetap bisa.")
            End Try
        End Sub

        Private Sub BuildTreeFromTasks(tasks As List(Of TasksEntry))
            tvTree.Nodes.Clear()
            Dim byEpisode As New Dictionary(Of String, TreeNode)()
            For Each t In tasks
                Dim ep As String = If(String.IsNullOrEmpty(t.Episode), "(tanpa episode)", t.Episode)
                Dim root As TreeNode = Nothing
                If Not byEpisode.TryGetValue(ep, root) Then
                    root = New TreeNode(ep)
                    byEpisode(ep) = root
                    tvTree.Nodes.Add(root)
                End If
                Dim label As String = Nzs(t.File) & " — " & Nzs(t.Chapter) & " [" & Nzs(t.Status) & "]"
                Dim node As New TreeNode(label)
                node.Tag = t
                root.Nodes.Add(node)
            Next
            tvTree.ExpandAll()
        End Sub

        Private Sub tvTree_AfterSelect(sender As Object, e As TreeViewEventArgs) Handles tvTree.AfterSelect
            ' Informasi saja di v1 desktop: packet dimuat via Open Packet / push path.
            ' Node file menyimpan TasksEntry; klik tidak mengunduh otomatis.
            If e.Node Is Nothing OrElse e.Node.Tag Is Nothing Then Return
            Dim t As TasksEntry = CType(e.Node.Tag, TasksEntry)
            SetStatus(t.Episode & "/" & t.File & " — " & t.Chapter & " [" & t.Status & "] (pakai Open Packet untuk memuat chunk)")
        End Sub

        Private Sub btnOpenPacket_Click(sender As Object, e As EventArgs) Handles btnOpenPacket.Click
            Using dlg As New OpenFileDialog()
                dlg.Title = "Pilih file packet chunk (*_chunk_NNN.json)"
                dlg.Filter = "Packet JSON (*.json)|*.json|Semua file (*.*)|*.*"
                If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
                Try
                    LoadPacketFile(dlg.FileName)
                    SetStatus("Packet dimuat: " & dlg.FileName)
                Catch ex As Exception
                    MessageBox.Show(Me, ex.Message, "Gagal memuat packet", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End Using
        End Sub

        Private Sub LoadPacketFile(path As String)
            SaveCurrentEdit()
            Dim json As String = File.ReadAllText(path, Encoding.UTF8)
            _packet = JsonConvert.DeserializeObject(Of Packet)(json)
            If _packet Is Nothing Then Throw New InvalidOperationException("Packet JSON kosong/tidak valid.")
            If _packet.Items Is Nothing Then _packet.Items = New List(Of PacketItem)()
            _packetLocalPath = path
            _packetRelpath = DeriveRelpath(_packet)
            _results = New Dictionary(Of Integer, String)()
            ' seed draft bila ada
            Dim draft As UtProject = ProjectStore.LoadDraft(_packetRelpath)
            If draft IsNot Nothing Then
                _results = ProjectStore.ToResultMap(draft)
            End If
            ' seed existing_idn untuk baris yang belum terisi dan bukan blank
            For Each it In _packet.Items
                If Not _results.ContainsKey(it.Line) AndAlso Not String.IsNullOrEmpty(it.ExistingIdn) Then
                    _results(it.Line) = it.ExistingIdn
                End If
            Next
            FillGrid()
            If dgvItems.Rows.Count > 0 Then
                dgvItems.Rows(0).Selected = True
                Dim first As PacketItem = FindItem(CInt(dgvItems.Rows(0).Cells(0).Value))
                If first IsNot Nothing Then ShowItem(first)
            End If
            RefreshProgress()
            RefreshGridStates()
        End Sub

        Private Function DeriveRelpath(p As Packet) As String
            If p Is Nothing OrElse p.Meta Is Nothing Then Return ""
            Dim ep As String = Nzs(p.Meta.Episode)
            Dim f As String = Nzs(p.Meta.File)
            If ep.Length = 0 OrElse f.Length = 0 Then Return ""
            Dim stem As String = Path.GetFileNameWithoutExtension(f)
            Return "translation/packets/" & ep & "/" & stem & "_chunk_" & Math.Max(0, p.Meta.ChunkIndex).ToString("000") & ".json"
        End Function

        Private Sub FillGrid()
            dgvItems.Rows.Clear()
            If _packet Is Nothing Then Return
            For Each it In _packet.Items
                Dim enPreview As String = Nzs(it.En)
                If enPreview.Length > 90 Then enPreview = enPreview.Substring(0, 90) & "..."
                Dim r As Integer = dgvItems.Rows.Add(it.Line, Nzs(it.SpeakerName), enPreview, "")
                dgvItems.Rows(r).Tag = it.Line
            Next
        End Sub

        Private Sub btnValidate_Click(sender As Object, e As EventArgs) Handles btnValidate.Click
            If _packet Is Nothing Then
                SetStatus("Belum ada packet.")
                MessageBox.Show(Me, "Buka packet dulu (Open Packet).", "Validate", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            SaveCurrentEdit()
            Dim errs As List(Of String) = CurrentErrors()
            RefreshProgress()
            RefreshGridStates()
            If errs.Count = 0 Then
                SetStatus("Validasi lolos (0 error). Push tersedia.")
                MessageBox.Show(Me, "Validasi lolos — tidak ada error.", "Validate", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Else
                SetStatus("Validasi gagal: " & errs.Count & " error (lihat panel detail / grid).")
                Dim sb As New StringBuilder()
                For Each err In errs
                    sb.AppendLine(err)
                Next
                MessageBox.Show(Me, sb.ToString(), "Validate — " & errs.Count & " error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        End Sub

        Private Sub btnExport_Click(sender As Object, e As EventArgs) Handles btnExport.Click
            If _packet Is Nothing Then
                SetStatus("Belum ada packet untuk diekspor.")
                Return
            End If
            SaveCurrentEdit()
            Using dlg As New SaveFileDialog()
                dlg.Title = "Export hasil chunk"
                dlg.Filter = "Chunk result JSON (*.json)|*.json"
                dlg.FileName = Path.GetFileNameWithoutExtension(_packetLocalPath) & "_result.json"
                If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
                Dim result As ChunkResult = ChunkResult.FromMap(_results)
                File.WriteAllText(dlg.FileName, result.ToJson(), New UTF8Encoding(False))
                SetStatus("Hasil diekspor: " & dlg.FileName)
            End Using
        End Sub

        Private Sub btnSaveProject_Click(sender As Object, e As EventArgs) Handles btnSaveProject.Click
            If _packet Is Nothing Then
                SetStatus("Belum ada packet.")
                Return
            End If
            SaveCurrentEdit()
            Using dlg As New SaveFileDialog()
                dlg.Title = "Simpan proyek .utproj"
                dlg.Filter = "Proyek Umineko (*.utproj)|*.utproj|JSON (*.json)|*.json"
                dlg.FileName = "project.utproj"
                If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
                Dim rel As String = If(String.IsNullOrWhiteSpace(_packetRelpath), _packetLocalPath, _packetRelpath)
                ProjectStore.SaveProjectFile(dlg.FileName, ProjectStore.ToUtProject(rel, _results))
                SetStatus("Proyek disimpan: " & dlg.FileName)
            End Using
        End Sub

        Private Sub btnOpenProject_Click(sender As Object, e As EventArgs) Handles btnOpenProject.Click
            Using dlg As New OpenFileDialog()
                dlg.Title = "Buka proyek .utproj"
                dlg.Filter = "Proyek Umineko (*.utproj)|*.utproj|JSON (*.json)|*.json|Semua file (*.*)|*.*"
                If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
                Try
                    Dim proj As UtProject = ProjectStore.LoadProjectFile(dlg.FileName)
                    If proj Is Nothing Then Throw New InvalidOperationException("File .utproj tidak valid.")
                    _packetRelpath = Nzs(proj.PacketRelpath)
                    _results = ProjectStore.ToResultMap(proj)
                    If String.IsNullOrWhiteSpace(_packetLocalPath) = False AndAlso File.Exists(_packetLocalPath) Then
                        ' reload packet dari path terakhir supaya grid sinkron
                    End If
                    If _packet IsNot Nothing Then
                        FillGrid()
                        RefreshProgress()
                        RefreshGridStates()
                        If dgvItems.Rows.Count > 0 Then dgvItems.Rows(0).Selected = True
                    End If
                    SetStatus("Proyek dimuat: " & dlg.FileName & " (" & _results.Count & " hasil)")
                Catch ex As Exception
                    MessageBox.Show(Me, ex.Message, "Gagal membuka .utproj", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End Using
        End Sub

        Private Async Sub btnPush_Click(sender As Object, e As EventArgs) Handles btnPush.Click
            If _packet Is Nothing Then Return
            SaveCurrentEdit()
            Dim errs As List(Of String) = CurrentErrors()
            If errs.Count > 0 Then
                MessageBox.Show(Me, "Validasi gagal (" & errs.Count & " error). Push diblokir.", "Push diblokir", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim ep As String = Nzs(_packet.Meta.Episode)
            Dim fileName As String = Nzs(_packet.Meta.File)
            Dim stem As String = Path.GetFileNameWithoutExtension(fileName)
            Dim chunkIdx As Integer = _packet.Meta.ChunkIndex
            Dim remotePath As String = "translation/draft/chunks/" & ep & "/" & stem & "_chunk_" & Math.Max(0, chunkIdx).ToString("000") & ".json"
            Dim resultJson As String = ChunkResult.FromMap(_results).ToJson()
            ' translator dari tasks.yaml bila cocok, else kosong (pesan tetap translate(...))
            Dim translator As String = ""
            If _tasks IsNot Nothing Then
                For Each t In _tasks
                    If t.Episode = ep AndAlso t.File = fileName AndAlso Not String.IsNullOrEmpty(t.Translator) Then
                        translator = t.Translator
                        Exit For
                    End If
                Next
            End If
            Dim msg As String
            If translator.Length > 0 Then
                msg = "translate(" & ep & "/" & stem & " chunk " & chunkIdx.ToString("000") & "): " & translator
            Else
                msg = "translate(" & ep & "/" & stem & " chunk " & chunkIdx.ToString("000") & ")"
            End If
            btnPush.Enabled = False
            SetStatus("Push ke " & remotePath & " ...")
            Try
                Await Task.Run(Sub() _client.PushChunkResult(remotePath, resultJson, msg))
                SetStatus("Push berhasil: " & remotePath)
                MessageBox.Show(Me, "Push berhasil commit ke work repo.", "Push", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                SetStatus("Push gagal: " & ex.Message)
                MessageBox.Show(Me, ex.Message, "Push gagal", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                RefreshProgress()
            End Try
        End Sub

        Private Sub MainForm_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
            SaveCurrentEdit()
            AutosaveDraft()
        End Sub

    End Class

End Namespace

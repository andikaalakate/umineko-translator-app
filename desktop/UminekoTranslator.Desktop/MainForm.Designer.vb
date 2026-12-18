Option Strict On
Option Explicit On

Imports System
Imports System.Windows.Forms

Namespace UminekoTranslator

    Partial Class MainForm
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
            Me.SplitContainer1 = New SplitContainer()
            Me.pnlTop = New Panel()
            Me.lblProgress = New Label()
            Me.pbarProgress = New ProgressBar()
            Me.lblStatus = New Label()
            Me.btnLogin = New Button()
            Me.btnOpenPacket = New Button()
            Me.btnOpenProject = New Button()
            Me.btnSaveProject = New Button()
            Me.btnValidate = New Button()
            Me.btnExport = New Button()
            Me.btnPush = New Button()
            Me.tvTree = New TreeView()
            Me.dgvItems = New DataGridView()
            Me.colLine = New DataGridViewTextBoxColumn()
            Me.colSpeaker = New DataGridViewTextBoxColumn()
            Me.colEn = New DataGridViewTextBoxColumn()
            Me.colState = New DataGridViewTextBoxColumn()
            Me.pnlDetail = New Panel()
            Me.lblDetailLine = New Label()
            Me.lblEn = New Label()
            Me.txtEn = New TextBox()
            Me.lblJp = New Label()
            Me.txtJp = New TextBox()
            Me.lblExisting = New Label()
            Me.txtExisting = New TextBox()
            Me.lblTm = New Label()
            Me.lstTm = New ListBox()
            Me.lblGlossary = New Label()
            Me.lstGlossary = New ListBox()
            Me.lblSpeaker = New Label()
            Me.txtSpeaker = New TextBox()
            Me.lblIdn = New Label()
            Me.txtIdn = New TextBox()
            Me.lblErrors = New Label()
            Me.txtErrors = New TextBox()
            Me.lblContext = New Label()
            Me.txtContext = New TextBox()
            Me.SplitContainer1.Panel1.SuspendLayout()
            Me.SplitContainer1.Panel2.SuspendLayout()
            Me.SplitContainer1.SuspendLayout()
            Me.pnlTop.SuspendLayout()
            CType(Me.dgvItems, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlDetail.SuspendLayout()
            Me.SuspendLayout()
            '
            'SplitContainer1
            '
            Me.SplitContainer1.Dock = DockStyle.Fill
            Me.SplitContainer1.Location = New Point(0, 0)
            Me.SplitContainer1.Name = "SplitContainer1"
            '
            'SplitContainer1.Panel1
            '
            Me.SplitContainer1.Panel1.Controls.Add(Me.pnlTop)
            Me.SplitContainer1.Panel1.Controls.Add(Me.tvTree)
            Me.SplitContainer1.Panel1.Controls.Add(Me.dgvItems)
            '
            'SplitContainer1.Panel2
            '
            Me.SplitContainer1.Panel2.Controls.Add(Me.pnlDetail)
            Me.SplitContainer1.Size = New Size(1180, 760)
            Me.SplitContainer1.SplitterDistance = 820
            Me.SplitContainer1.TabIndex = 0
            '
            'pnlTop
            '
            Me.pnlTop.Controls.Add(Me.lblProgress)
            Me.pnlTop.Controls.Add(Me.pbarProgress)
            Me.pnlTop.Controls.Add(Me.lblStatus)
            Me.pnlTop.Controls.Add(Me.btnLogin)
            Me.pnlTop.Controls.Add(Me.btnOpenPacket)
            Me.pnlTop.Controls.Add(Me.btnOpenProject)
            Me.pnlTop.Controls.Add(Me.btnSaveProject)
            Me.pnlTop.Controls.Add(Me.btnValidate)
            Me.pnlTop.Controls.Add(Me.btnExport)
            Me.pnlTop.Controls.Add(Me.btnPush)
            Me.pnlTop.Dock = DockStyle.Top
            Me.pnlTop.Location = New Point(0, 0)
            Me.pnlTop.Name = "pnlTop"
            Me.pnlTop.Size = New Size(820, 92)
            Me.pnlTop.TabIndex = 0
            '
            'lblProgress
            '
            Me.lblProgress.AutoSize = True
            Me.lblProgress.Location = New Point(8, 8)
            Me.lblProgress.Name = "lblProgress"
            Me.lblProgress.Size = New Size(120, 13)
            Me.lblProgress.TabIndex = 0
            Me.lblProgress.Text = "Progres chunk: -"
            '
            'pbarProgress
            '
            Me.pbarProgress.Location = New Point(8, 24)
            Me.pbarProgress.Name = "pbarProgress"
            Me.pbarProgress.Size = New Size(300, 16)
            Me.pbarProgress.TabIndex = 1
            '
            'lblStatus
            '
            Me.lblStatus.AutoSize = True
            Me.lblStatus.Location = New Point(320, 26)
            Me.lblStatus.Name = "lblStatus"
            Me.lblStatus.Size = New Size(0, 13)
            Me.lblStatus.TabIndex = 2
            '
            'btnLogin
            '
            Me.btnLogin.Location = New Point(8, 52)
            Me.btnLogin.Name = "btnLogin"
            Me.btnLogin.Size = New Size(110, 26)
            Me.btnLogin.TabIndex = 3
            Me.btnLogin.Text = "Login GitHub"
            Me.btnLogin.UseVisualStyleBackColor = True
            '
            'btnOpenPacket
            '
            Me.btnOpenPacket.Location = New Point(124, 52)
            Me.btnOpenPacket.Name = "btnOpenPacket"
            Me.btnOpenPacket.Size = New Size(104, 26)
            Me.btnOpenPacket.TabIndex = 4
            Me.btnOpenPacket.Text = "Open Packet"
            Me.btnOpenPacket.UseVisualStyleBackColor = True
            '
            'btnOpenProject
            '
            Me.btnOpenProject.Location = New Point(234, 52)
            Me.btnOpenProject.Name = "btnOpenProject"
            Me.btnOpenProject.Size = New Size(104, 26)
            Me.btnOpenProject.TabIndex = 5
            Me.btnOpenProject.Text = "Open .utproj"
            Me.btnOpenProject.UseVisualStyleBackColor = True
            '
            'btnSaveProject
            '
            Me.btnSaveProject.Location = New Point(344, 52)
            Me.btnSaveProject.Name = "btnSaveProject"
            Me.btnSaveProject.Size = New Size(104, 26)
            Me.btnSaveProject.TabIndex = 6
            Me.btnSaveProject.Text = "Save .utproj"
            Me.btnSaveProject.UseVisualStyleBackColor = True
            '
            'btnValidate
            '
            Me.btnValidate.Location = New Point(454, 52)
            Me.btnValidate.Name = "btnValidate"
            Me.btnValidate.Size = New Size(104, 26)
            Me.btnValidate.TabIndex = 7
            Me.btnValidate.Text = "Validate now"
            Me.btnValidate.UseVisualStyleBackColor = True
            '
            'btnExport
            '
            Me.btnExport.Location = New Point(564, 52)
            Me.btnExport.Name = "btnExport"
            Me.btnExport.Size = New Size(104, 26)
            Me.btnExport.TabIndex = 8
            Me.btnExport.Text = "Export Result"
            Me.btnExport.UseVisualStyleBackColor = True
            '
            'btnPush
            '
            Me.btnPush.Enabled = False
            Me.btnPush.Location = New Point(674, 52)
            Me.btnPush.Name = "btnPush"
            Me.btnPush.Size = New Size(104, 26)
            Me.btnPush.TabIndex = 9
            Me.btnPush.Text = "Push"
            Me.btnPush.UseVisualStyleBackColor = True
            '
            'tvTree
            '
            Me.tvTree.Dock = DockStyle.Left
            Me.tvTree.Location = New Point(0, 92)
            Me.tvTree.Name = "tvTree"
            Me.tvTree.Size = New Size(220, 668)
            Me.tvTree.TabIndex = 1
            '
            'dgvItems
            '
            Me.dgvItems.AllowUserToAddRows = False
            Me.dgvItems.AllowUserToDeleteRows = False
            Me.dgvItems.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
            Me.dgvItems.Columns.AddRange(New DataGridViewColumn() {Me.colLine, Me.colSpeaker, Me.colEn, Me.colState})
            Me.dgvItems.Dock = DockStyle.Fill
            Me.dgvItems.Location = New Point(220, 92)
            Me.dgvItems.MultiSelect = False
            Me.dgvItems.Name = "dgvItems"
            Me.dgvItems.ReadOnly = True
            Me.dgvItems.RowHeadersVisible = False
            Me.dgvItems.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            Me.dgvItems.Size = New Size(600, 668)
            Me.dgvItems.TabIndex = 2
            '
            'colLine
            '
            Me.colLine.HeaderText = "Line"
            Me.colLine.Name = "colLine"
            Me.colLine.ReadOnly = True
            Me.colLine.Width = 60
            '
            'colSpeaker
            '
            Me.colSpeaker.HeaderText = "Pembicara"
            Me.colSpeaker.Name = "colSpeaker"
            Me.colSpeaker.ReadOnly = True
            Me.colSpeaker.Width = 120
            '
            'colEn
            '
            Me.colEn.HeaderText = "EN (pratinjau)"
            Me.colEn.Name = "colEn"
            Me.colEn.ReadOnly = True
            Me.colEn.Width = 280
            '
            'colState
            '
            Me.colState.HeaderText = "Status"
            Me.colState.Name = "colState"
            Me.colState.ReadOnly = True
            Me.colState.Width = 110
            '
            'pnlDetail
            '
            Me.pnlDetail.AutoScroll = True
            Me.pnlDetail.Controls.Add(Me.lblDetailLine)
            Me.pnlDetail.Controls.Add(Me.lblEn)
            Me.pnlDetail.Controls.Add(Me.txtEn)
            Me.pnlDetail.Controls.Add(Me.lblJp)
            Me.pnlDetail.Controls.Add(Me.txtJp)
            Me.pnlDetail.Controls.Add(Me.lblExisting)
            Me.pnlDetail.Controls.Add(Me.txtExisting)
            Me.pnlDetail.Controls.Add(Me.lblTm)
            Me.pnlDetail.Controls.Add(Me.lstTm)
            Me.pnlDetail.Controls.Add(Me.lblGlossary)
            Me.pnlDetail.Controls.Add(Me.lstGlossary)
            Me.pnlDetail.Controls.Add(Me.lblSpeaker)
            Me.pnlDetail.Controls.Add(Me.txtSpeaker)
            Me.pnlDetail.Controls.Add(Me.lblIdn)
            Me.pnlDetail.Controls.Add(Me.txtIdn)
            Me.pnlDetail.Controls.Add(Me.lblErrors)
            Me.pnlDetail.Controls.Add(Me.txtErrors)
            Me.pnlDetail.Controls.Add(Me.lblContext)
            Me.pnlDetail.Controls.Add(Me.txtContext)
            Me.pnlDetail.Dock = DockStyle.Fill
            Me.pnlDetail.Location = New Point(0, 0)
            Me.pnlDetail.Name = "pnlDetail"
            Me.pnlDetail.Size = New Size(356, 760)
            Me.pnlDetail.TabIndex = 0
            '
            'lblDetailLine
            '
            Me.lblDetailLine.AutoSize = True
            Me.lblDetailLine.Location = New Point(8, 8)
            Me.lblDetailLine.Name = "lblDetailLine"
            Me.lblDetailLine.Size = New Size(28, 13)
            Me.lblDetailLine.TabIndex = 0
            Me.lblDetailLine.Text = "Baris"
            '
            'lblEn
            '
            Me.lblEn.AutoSize = True
            Me.lblEn.Location = New Point(8, 28)
            Me.lblEn.Name = "lblEn"
            Me.lblEn.Size = New Size(77, 13)
            Me.lblEn.TabIndex = 1
            Me.lblEn.Text = "EN (sumber):"
            '
            'txtEn
            '
            Me.txtEn.Location = New Point(8, 44)
            Me.txtEn.Multiline = True
            Me.txtEn.Name = "txtEn"
            Me.txtEn.ReadOnly = True
            Me.txtEn.ScrollBars = ScrollBars.Vertical
            Me.txtEn.Size = New Size(336, 70)
            Me.txtEn.TabIndex = 2
            '
            'lblJp
            '
            Me.lblJp.AutoSize = True
            Me.lblJp.Location = New Point(8, 120)
            Me.lblJp.Name = "lblJp"
            Me.lblJp.Size = New Size(75, 13)
            Me.lblJp.TabIndex = 3
            Me.lblJp.Text = "JP (referensi):"
            '
            'txtJp
            '
            Me.txtJp.Location = New Point(8, 136)
            Me.txtJp.Multiline = True
            Me.txtJp.Name = "txtJp"
            Me.txtJp.ReadOnly = True
            Me.txtJp.ScrollBars = ScrollBars.Vertical
            Me.txtJp.Size = New Size(336, 60)
            Me.txtJp.TabIndex = 4
            '
            'lblExisting
            '
            Me.lblExisting.AutoSize = True
            Me.lblExisting.Location = New Point(8, 202)
            Me.lblExisting.Name = "lblExisting"
            Me.lblExisting.Size = New Size(91, 13)
            Me.lblExisting.TabIndex = 5
            Me.lblExisting.Text = "existing_idn:"
            '
            'txtExisting
            '
            Me.txtExisting.Location = New Point(8, 218)
            Me.txtExisting.Multiline = True
            Me.txtExisting.Name = "txtExisting"
            Me.txtExisting.ReadOnly = True
            Me.txtExisting.ScrollBars = ScrollBars.Vertical
            Me.txtExisting.Size = New Size(336, 50)
            Me.txtExisting.TabIndex = 6
            '
            'lblTm
            '
            Me.lblTm.AutoSize = True
            Me.lblTm.Location = New Point(8, 274)
            Me.lblTm.Name = "lblTm"
            Me.lblTm.Size = New Size(128, 13)
            Me.lblTm.TabIndex = 7
            Me.lblTm.Text = "TM matches (klik = pakai):"
            '
            'lstTm
            '
            Me.lstTm.FormattingEnabled = True
            Me.lstTm.Location = New Point(8, 290)
            Me.lstTm.Name = "lstTm"
            Me.lstTm.Size = New Size(336, 69)
            Me.lstTm.TabIndex = 8
            '
            'lblGlossary
            '
            Me.lblGlossary.AutoSize = True
            Me.lblGlossary.Location = New Point(8, 365)
            Me.lblGlossary.Name = "lblGlossary"
            Me.lblGlossary.Size = New Size(98, 13)
            Me.lblGlossary.TabIndex = 9
            Me.lblGlossary.Text = "Glosarium cocok:"
            '
            'lstGlossary
            '
            Me.lstGlossary.FormattingEnabled = True
            Me.lstGlossary.Location = New Point(8, 381)
            Me.lstGlossary.Name = "lstGlossary"
            Me.lstGlossary.Size = New Size(336, 56)
            Me.lstGlossary.TabIndex = 10
            '
            'lblSpeaker
            '
            Me.lblSpeaker.AutoSize = True
            Me.lblSpeaker.Location = New Point(8, 443)
            Me.lblSpeaker.Name = "lblSpeaker"
            Me.lblSpeaker.Size = New Size(150, 13)
            Me.lblSpeaker.TabIndex = 11
            Me.lblSpeaker.Text = "Pembicara / voice profile:"
            '
            'txtSpeaker
            '
            Me.txtSpeaker.Location = New Point(8, 459)
            Me.txtSpeaker.Name = "txtSpeaker"
            Me.txtSpeaker.ReadOnly = True
            Me.txtSpeaker.Size = New Size(336, 20)
            Me.txtSpeaker.TabIndex = 12
            '
            'lblIdn
            '
            Me.lblIdn.AutoSize = True
            Me.lblIdn.Location = New Point(8, 485)
            Me.lblIdn.Name = "lblIdn"
            Me.lblIdn.Size = New Size(108, 13)
            Me.lblIdn.TabIndex = 13
            Me.lblIdn.Text = "Terjemahan IDN:"
            '
            'txtIdn
            '
            Me.txtIdn.Location = New Point(8, 501)
            Me.txtIdn.Multiline = True
            Me.txtIdn.Name = "txtIdn"
            Me.txtIdn.ScrollBars = ScrollBars.Vertical
            Me.txtIdn.Size = New Size(336, 90)
            Me.txtIdn.TabIndex = 14
            '
            'lblErrors
            '
            Me.lblErrors.AutoSize = True
            Me.lblErrors.Location = New Point(8, 597)
            Me.lblErrors.Name = "lblErrors"
            Me.lblErrors.Size = New Size(110, 13)
            Me.lblErrors.TabIndex = 15
            Me.lblErrors.Text = "Error validasi baris:"
            '
            'txtErrors
            '
            Me.txtErrors.BackColor = System.Drawing.Color.MistyRose
            Me.txtErrors.Location = New Point(8, 613)
            Me.txtErrors.Multiline = True
            Me.txtErrors.Name = "txtErrors"
            Me.txtErrors.ReadOnly = True
            Me.txtErrors.ScrollBars = ScrollBars.Vertical
            Me.txtErrors.Size = New Size(336, 60)
            Me.txtErrors.TabIndex = 16
            '
            'lblContext
            '
            Me.lblContext.AutoSize = True
            Me.lblContext.Location = New Point(8, 679)
            Me.lblContext.Name = "lblContext"
            Me.lblContext.Size = New Size(150, 13)
            Me.lblContext.TabIndex = 17
            Me.lblContext.Text = "Konteks (prev/next):"
            '
            'txtContext
            '
            Me.txtContext.Location = New Point(8, 695)
            Me.txtContext.Multiline = True
            Me.txtContext.Name = "txtContext"
            Me.txtContext.ReadOnly = True
            Me.txtContext.ScrollBars = ScrollBars.Vertical
            Me.txtContext.Size = New Size(336, 80)
            Me.txtContext.TabIndex = 18
            '
            'MainForm
            '
            Me.AutoScaleDimensions = New SizeF(6.0F, 13.0F)
            Me.AutoScaleMode = AutoScaleMode.Font
            Me.ClientSize = New Size(1180, 760)
            Me.Controls.Add(Me.SplitContainer1)
            Me.Name = "MainForm"
            Me.Text = "Umineko Translator — Desktop (VB.NET)"
            Me.SplitContainer1.Panel1.ResumeLayout(False)
            Me.SplitContainer1.Panel2.ResumeLayout(False)
            Me.SplitContainer1.ResumeLayout(False)
            Me.pnlTop.ResumeLayout(False)
            Me.pnlTop.PerformLayout()
            CType(Me.dgvItems, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlDetail.ResumeLayout(False)
            Me.pnlDetail.PerformLayout()
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents SplitContainer1 As SplitContainer
        Friend WithEvents pnlTop As Panel
        Friend WithEvents lblProgress As Label
        Friend WithEvents pbarProgress As ProgressBar
        Friend WithEvents lblStatus As Label
        Friend WithEvents btnLogin As Button
        Friend WithEvents btnOpenPacket As Button
        Friend WithEvents btnOpenProject As Button
        Friend WithEvents btnSaveProject As Button
        Friend WithEvents btnValidate As Button
        Friend WithEvents btnExport As Button
        Friend WithEvents btnPush As Button
        Friend WithEvents tvTree As TreeView
        Friend WithEvents dgvItems As DataGridView
        Friend WithEvents colLine As DataGridViewTextBoxColumn
        Friend WithEvents colSpeaker As DataGridViewTextBoxColumn
        Friend WithEvents colEn As DataGridViewTextBoxColumn
        Friend WithEvents colState As DataGridViewTextBoxColumn
        Friend WithEvents pnlDetail As Panel
        Friend WithEvents lblDetailLine As Label
        Friend WithEvents lblEn As Label
        Friend WithEvents txtEn As TextBox
        Friend WithEvents lblJp As Label
        Friend WithEvents txtJp As TextBox
        Friend WithEvents lblExisting As Label
        Friend WithEvents txtExisting As TextBox
        Friend WithEvents lblTm As Label
        Friend WithEvents lstTm As ListBox
        Friend WithEvents lblGlossary As Label
        Friend WithEvents lstGlossary As ListBox
        Friend WithEvents lblSpeaker As Label
        Friend WithEvents txtSpeaker As TextBox
        Friend WithEvents lblIdn As Label
        Friend WithEvents txtIdn As TextBox
        Friend WithEvents lblErrors As Label
        Friend WithEvents txtErrors As TextBox
        Friend WithEvents lblContext As Label
        Friend WithEvents txtContext As TextBox
    End Class

End Namespace

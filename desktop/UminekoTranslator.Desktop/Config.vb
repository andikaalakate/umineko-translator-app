Imports System

Namespace UminekoTranslator

    ''' <summary>App constants. Edit GitHubClientId when the owner registers the OAuth App.</summary>
    Public Module Config
        ''' <summary>GitHub OAuth App client_id (public identifier, NOT a secret).
        ''' Empty = device flow disabled; manual token fallback still works.
        ''' Owner fills this single constant after registering the OAuth App
        ''' (Settings -> Developer settings -> OAuth Apps). Same value as Android.</summary>
        Public Const GitHubClientId As String = ""

        Public Const WorkRepoOwner As String = "andikaalakate"
        Public Const WorkRepoName As String = "umineko-idn-translation-work"
        Public Const WorkRepo As String = "andikaalakate/umineko-idn-translation-work"

        Public Const AppVersion As String = "0.1.0"
    End Module

End Namespace

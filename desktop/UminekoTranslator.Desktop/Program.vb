Imports System
Imports System.Windows.Forms

Namespace UminekoTranslator

    Module Program
        <STAThread()>
        Sub Main()
            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)
            Application.Run(New MainForm())
        End Sub
    End Module

End Namespace

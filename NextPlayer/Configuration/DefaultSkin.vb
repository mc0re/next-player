Imports System.IO
Imports System.Resources


''' <summary>
''' The default skin: the Dark skin, embedded in the application.
''' </summary>
Public NotInheritable Class DefaultSkin

#Region " Constants "

    ''' <summary>
    ''' The key of the skin file in the application's WPF resources.
    ''' </summary>
    Private Const ResourceKey = "resources/skins/darkskin.tps"

#End Region


#Region " Init and clean-up "

    Private Sub New()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Open the skin file; Nothing when it is missing.
    ''' </summary>
    Public Shared Function Open() As Stream
        Dim asm = GetType(DefaultSkin).Assembly
        Dim manager As New ResourceManager(asm.GetName().Name & ".g", asm)

        Try
            Return manager.GetStream(ResourceKey)
        Catch ex As MissingManifestResourceException
            Return Nothing
        End Try
    End Function

#End Region

End Class

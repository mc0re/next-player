''' <summary>
''' The voice feedback settings (channel and voice) of settings saved by an older player, which kept them per
''' environment: those of the current environment become the general ones.
''' </summary>
Public NotInheritable Class VoiceFeedbackMigration

#Region " Init and clean-up "

    Private Sub New()
        ' Shared members only
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The saved environment whose voice feedback settings become the general ones: the current one, else the first.
    ''' </summary>
    ''' <returns>Nothing when no environment is saved: the defaults stay</returns>
    Public Shared Function FindSource(
        environments As IEnumerable(Of EnvironmentConfigurationElement), currentName As String
    ) As EnvironmentConfigurationElement

        Dim list = environments.ToList()

        Return If(list.FirstOrDefault(Function(e) e.Name = currentName), list.FirstOrDefault())
    End Function

#End Region

End Class

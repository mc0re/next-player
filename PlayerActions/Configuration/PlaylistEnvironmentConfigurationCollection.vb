Imports System.ComponentModel


<Serializable>
Public Class PlaylistEnvironmentConfigurationCollection
    Inherits BindingList(Of PlaylistEnvironmentConfiguration)

    Public Function Clone() As PlaylistEnvironmentConfigurationCollection
        Dim res As New PlaylistEnvironmentConfigurationCollection

        For Each env In Me
            res.Add(env.Clone())
        Next

        Return res
    End Function


    ''' <summary>
    ''' The environment of the given name for the given computer; Nothing when there is none.
    ''' </summary>
    Public Function Find(envName As String, machineId As String, machineName As String) As PlaylistEnvironmentConfiguration
        Return FirstOrDefault(Function(e) e.Name = envName AndAlso e.IsOnMachine(machineId, machineName))
    End Function


    ''' <summary>
    ''' Add the environment of the given name for the given computer: a copy of the one of that name for another
    ''' computer, or a new one.
    ''' </summary>
    ''' <returns>The environment; the existing one when the computer has it already</returns>
    Public Function AddFor(envName As String, machineId As String, machineName As String) As PlaylistEnvironmentConfiguration
        Dim existing = Find(envName, machineId, machineName)
        If existing IsNot Nothing Then Return existing

        Dim source = FirstOrDefault(Function(e) e.Name = envName)
        Dim newEnv = If(source?.Clone(), New PlaylistEnvironmentConfiguration With {.Name = envName})
        newEnv.MachineId = machineId
        newEnv.MachineName = machineName
        Add(newEnv)

        Return newEnv
    End Function

End Class

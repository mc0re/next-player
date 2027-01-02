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


    ''' <summary>
    ''' The environment names in the playlist's order: the order of their first entries.
    ''' </summary>
    Public Function GetNames() As List(Of String)
        Return Me.Select(Function(e) e.Name).Distinct().ToList()
    End Function


    ''' <summary>
    ''' Move an environment, with its entries for every computer, by <paramref name="offset"/> places among the names
    ''' (-1 up, +1 down).
    ''' </summary>
    ''' <returns>False when the name is not in the list or the move would leave the list: nothing changed</returns>
    ''' <remarks>The entries are grouped by name in the new order; the entries of one name keep their order. One list
    ''' reset is raised, so the playlist is marked modified once.</remarks>
    Public Function MoveName(envName As String, offset As Integer) As Boolean
        Dim names = GetNames()
        Dim oldIdx = names.IndexOf(envName)
        Dim newIdx = oldIdx + offset
        If oldIdx < 0 OrElse offset = 0 OrElse newIdx < 0 OrElse newIdx >= names.Count Then Return False

        names.RemoveAt(oldIdx)
        names.Insert(newIdx, envName)
        Dim ordered = names.SelectMany(Function(n) Me.Where(Function(e) e.Name = n)).ToList()
        RaiseListChangedEvents = False

        Try
            Clear()

            For Each env In ordered
                Add(env)
            Next
        Finally
            RaiseListChangedEvents = True
        End Try

        ResetBindings()

        Return True
    End Function

End Class

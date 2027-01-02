Imports System.Runtime.CompilerServices


''' <summary>
''' The elements that show the waveform of each file, so that a computed waveform refreshes only those.
''' </summary>
''' <remarks>One thread (the UI thread). The elements are held weakly; an element shows one file at a time.</remarks>
Public NotInheritable Class WaveformTargets

#Region " Fields "

    ''' <summary>
    ''' Refreshes one element.
    ''' </summary>
    Private ReadOnly mRefresh As Action(Of DependencyObject)


    ''' <summary>
    ''' The elements by the file they show.
    ''' </summary>
    Private ReadOnly mTargets As New Dictionary(Of String, List(Of WeakReference(Of DependencyObject)))()


    ''' <summary>
    ''' The file each element shows.
    ''' </summary>
    Private ReadOnly mFiles As New ConditionalWeakTable(Of DependencyObject, String)()

#End Region


#Region " Init and clean-up "

    ''' <param name="refresh">Refreshes one element (its waveform binding)</param>
    Public Sub New(refresh As Action(Of DependencyObject))
        mRefresh = refresh
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The element shows the waveform of the file (and no longer the one it showed before).
    ''' </summary>
    Public Sub Register(fileName As String, target As DependencyObject)
        If String.IsNullOrEmpty(fileName) OrElse target Is Nothing Then Return

        Dim known As String = Nothing

        If mFiles.TryGetValue(target, known) Then
            If known = fileName Then Return

            RemoveTarget(known, target)
            mFiles.Remove(target)
        End If

        mFiles.Add(target, fileName)
        Dim list As List(Of WeakReference(Of DependencyObject)) = Nothing

        If Not mTargets.TryGetValue(fileName, list) Then
            list = New List(Of WeakReference(Of DependencyObject))()
            mTargets.Add(fileName, list)
        End If

        list.Add(New WeakReference(Of DependencyObject)(target))
    End Sub


    ''' <summary>
    ''' Refresh the elements that show the waveform of the file.
    ''' </summary>
    Public Sub Refresh(fileName As String)
        For Each target In GetTargets(fileName)
            mRefresh(target)
        Next
    End Sub


    ''' <summary>
    ''' The live elements that show the waveform of the file; the collected ones are forgotten.
    ''' </summary>
    Public Function GetTargets(fileName As String) As IReadOnlyList(Of DependencyObject)
        Dim live As New List(Of DependencyObject)()
        Dim list As List(Of WeakReference(Of DependencyObject)) = Nothing
        If fileName Is Nothing OrElse Not mTargets.TryGetValue(fileName, list) Then Return live

        For Each reference In list
            Dim target As DependencyObject = Nothing

            If reference.TryGetTarget(target) Then
                live.Add(target)
            End If
        Next

        If live.Count < list.Count Then
            list.RemoveAll(Function(r) Not live.Any(Function(t) IsTarget(r, t)))
        End If

        If list.Count = 0 Then
            mTargets.Remove(fileName)
        End If

        Return live
    End Function

#End Region


#Region " Utility "

    Private Sub RemoveTarget(fileName As String, target As DependencyObject)
        Dim list As List(Of WeakReference(Of DependencyObject)) = Nothing
        If Not mTargets.TryGetValue(fileName, list) Then Return

        list.RemoveAll(Function(r) IsTarget(r, target))

        If list.Count = 0 Then
            mTargets.Remove(fileName)
        End If
    End Sub


    Private Shared Function IsTarget(reference As WeakReference(Of DependencyObject), target As DependencyObject) As Boolean
        Dim current As DependencyObject = Nothing
        Return reference.TryGetTarget(current) AndAlso current Is target
    End Function

#End Region

End Class

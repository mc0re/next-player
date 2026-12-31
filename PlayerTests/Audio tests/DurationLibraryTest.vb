Imports System.Collections.Concurrent
Imports System.Threading
Imports Common
Imports AudioPlayerLibrary
Imports System.Windows


<TestClass>
Public Class DurationLibraryTest

#Region " Needed classes "

    Private Class TestDurationPlayer
        Implements IDurationPlayer

#Region " Events "

        Public Event MediaFailed(sender As Object, args As MediaFailedEventArgs) Implements IDurationPlayer.MediaFailed

        Public Event MediaOpened(sender As Object, args As EventArgs) Implements IDurationPlayer.MediaOpened

#End Region


#Region " Fields "

        Private ReadOnly mAnswers As New Dictionary(Of String, Double?)(StringComparer.OrdinalIgnoreCase)

        Private ReadOnly mOpens As New ConcurrentDictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)

#End Region


#Region " NaturalDuration read-only property "

        Private mDuration As Duration


        Public ReadOnly Property NaturalDuration As Duration Implements IDurationPlayer.NaturalDuration
            Get
                Return mDuration
            End Get
        End Property

#End Region


#Region " Init and clean-up "

        Public Sub New(ParamArray answers As (FileName As String, Seconds As Double?)())
            For Each answer In answers
                mAnswers(answer.FileName) = answer.Seconds
            Next
        End Sub

#End Region


#Region " API "

        Public Sub Open(fileName As String, channelNo As Integer) Implements IDurationPlayer.Open
            Dim name = IO.Path.GetFileName(fileName)
            mOpens.AddOrUpdate(name, 1, Function(key, count) count + 1)

            Tasks.Task.Run(
                Sub()
                    Thread.Sleep(100)
                    Dim seconds As Double? = Nothing

                    If mAnswers.TryGetValue(name, seconds) AndAlso seconds.HasValue Then
                        mDuration = New Duration(TimeSpan.FromSeconds(seconds.Value))
                        RaiseEvent MediaOpened(Me, Nothing)
                    Else
                        RaiseEvent MediaFailed(Me, Nothing)
                    End If
                End Sub)
        End Sub


        Public Function OpenCount(fileName As String) As Integer
            Dim count As Integer
            mOpens.TryGetValue(fileName, count)

            Return count
        End Function


        Public Sub Close() Implements IDurationPlayer.Close
            ' Nothing
        End Sub

#End Region


#Region " IDisposable implementation "

        Public Sub Dispose() Implements IDisposable.Dispose
            ' Do nothing
        End Sub

#End Region

    End Class


    ''' <summary>
    ''' Answers after a while with a duration that depends on the file opened (its name's length in seconds).
    ''' </summary>
    Private Class TestNamedDurationPlayer
        Implements IDurationPlayer

        Public Event MediaFailed(sender As Object, args As MediaFailedEventArgs) Implements IDurationPlayer.MediaFailed

        Public Event MediaOpened(sender As Object, args As EventArgs) Implements IDurationPlayer.MediaOpened


        Public Property NaturalDuration As Duration Implements IDurationPlayer.NaturalDuration


        Public Property Opens As Integer


        Public Sub Open(fileName As String, channelNo As Integer) Implements IDurationPlayer.Open
            Opens += 1
            Dim seconds = IO.Path.GetFileName(fileName).Length

            Tasks.Task.Run(Sub()
                               Thread.Sleep(50)
                               NaturalDuration = New Duration(TimeSpan.FromSeconds(seconds))
                               RaiseEvent MediaOpened(Me, Nothing)
                           End Sub)
        End Sub


        Public Sub Close() Implements IDurationPlayer.Close
        End Sub


        Public Sub Dispose() Implements IDisposable.Dispose
        End Sub

    End Class

#End Region


#Region " Asynchronous constants "

    Private Const FileOpenDelay As Integer = 5000

    Private Const NoNewOpenDelay As Integer = 200

#End Region


#Region " Tests "

    <TestInitialize()>
    Public Sub InitTests()
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestLogger())
    End Sub


    <TestMethod(), TestCategory("Duration")>
    Public Sub Duration_OneFile_Ok()
        ' Get the file
        Dim info As New TestDurationItem(GetTestFilePath("Electronic [Nokia].mp3"))

        ' Action
        Dim inst = New TestDurationPlayer(("Electronic [Nokia].mp3", 5.0))
        InterfaceMapper.SetInstance(Of IDurationPlayer)(inst)
        Assert.IsFalse(info.HasDuration)

        DurationLibrary.GetDuration(info)

        Assert.IsTrue(SpinWait.SpinUntil(Function() info.HasDuration, FileOpenDelay))
		Assert.AreEqual(5.0, info.Duration.TotalSeconds)
        Thread.Sleep(NoNewOpenDelay)
        Assert.AreEqual(1, inst.OpenCount("Electronic [Nokia].mp3"))
    End Sub


	<TestMethod(), TestCategory("Duration")>
	Public Sub Duration_TwoFiles_Ok()
		' Get the files
		Dim info1 As New TestDurationItem(GetTestFilePath("Electronic [Nokia].mp3"))
		Dim info2 As New TestDurationItem(GetTestFilePath("Ericcson ringing tone [].mp3"))

		' Action
		Dim inst = New TestDurationPlayer(("Electronic [Nokia].mp3", 5.0), ("Ericcson ringing tone [].mp3", 4.0))
		InterfaceMapper.SetInstance(Of IDurationPlayer)(inst)
		DurationLibrary.GetDuration(info1)
		DurationLibrary.GetDuration(info2)

		' Both shall come
		Assert.IsFalse(info1.HasDuration)
		Assert.IsFalse(info2.HasDuration)

        Assert.IsTrue(SpinWait.SpinUntil(Function() info1.HasDuration, FileOpenDelay))
		Assert.AreEqual(5.0, info1.Duration.TotalSeconds)

        Assert.IsTrue(SpinWait.SpinUntil(Function() info2.HasDuration, FileOpenDelay))
		Assert.AreEqual(4.0, info2.Duration.TotalSeconds)

        Thread.Sleep(NoNewOpenDelay)
        Assert.AreEqual(1, inst.OpenCount("Electronic [Nokia].mp3"))
        Assert.AreEqual(1, inst.OpenCount("Ericcson ringing tone [].mp3"))
    End Sub


	<TestMethod(), TestCategory("Duration")>
	Public Sub Duration_OneFile_Error()
		' Get the file
		Dim info As New TestDurationItem(GetTestFilePath("WrongMp3.mp3"))

		' Action
		Dim inst = New TestDurationPlayer(("WrongMp3.mp3", CType(Nothing, Double?)))
		InterfaceMapper.SetInstance(Of IDurationPlayer)(inst)
		DurationLibrary.GetDuration(info)

		Assert.IsFalse(info.HasDuration)
		Assert.AreEqual(0.0, info.Duration.TotalSeconds)

        Assert.IsTrue(SpinWait.SpinUntil(Function() info.IsLoadingFailed, FileOpenDelay))
        Assert.IsFalse(info.HasDuration)
		Assert.IsTrue(info.IsLoadingFailed)

        Thread.Sleep(NoNewOpenDelay)
        Assert.AreEqual(1, inst.OpenCount("WrongMp3.mp3"))
    End Sub


    <TestMethod(), TestCategory("Duration")>
    Public Sub Duration_TwoRequestsAtOnce_EachOnItsItem()
        Dim player As New TestNamedDurationPlayer()
        InterfaceMapper.SetInstance(Of IDurationPlayer)(player)
        Dim wrong = 0

        For i = 1 To 20
            Dim nokia As New TestDurationItem(GetTestFilePath("Electronic [Nokia].mp3"))
            Dim ericsson As New TestDurationItem(GetTestFilePath("Ericcson ringing tone [].mp3"))

            Using start As New Barrier(2)
                Dim first = Tasks.Task.Run(Sub()
                                               start.SignalAndWait()
                                               DurationLibrary.GetDuration(nokia)
                                           End Sub)
                start.SignalAndWait()
                DurationLibrary.GetDuration(ericsson)
                first.Wait()
            End Using

            SpinWait.SpinUntil(Function() nokia.HasDuration AndAlso ericsson.HasDuration, 1000)

            If nokia.Duration.TotalSeconds <> "Electronic [Nokia].mp3".Length OrElse
               ericsson.Duration.TotalSeconds <> "Ericcson ringing tone [].mp3".Length Then
                wrong += 1
            End If
        Next

        Assert.AreEqual(0, wrong)
    End Sub


    <TestMethod(), TestCategory("Duration")>
    Public Sub Duration_FileReplacedWhilePending_ResultDropped()
        Dim player As New TestNamedDurationPlayer()
        InterfaceMapper.SetInstance(Of IDurationPlayer)(player)
        Dim item As New TestDurationItem(GetTestFilePath("Electronic [Nokia].mp3"))
        Dim other As New TestDurationItem(GetTestFilePath("Ericcson ringing tone [].mp3"))

        DurationLibrary.GetDuration(item)
        item.ReplaceFile(GetTestFilePath("Ericcson ringing tone [].mp3"))
        DurationLibrary.GetDuration(other)

        Assert.IsTrue(SpinWait.SpinUntil(Function() other.HasDuration, 2000))
        Assert.IsFalse(item.HasDuration)
    End Sub


	<TestMethod(), TestCategory("Duration")>
	Public Sub Duration_TwoFile_ErrorOk()
		' Get the file
		Dim info1 As New TestDurationItem(GetTestFilePath("WrongMp3.mp3"))
		Dim info2 As New TestDurationItem(GetTestFilePath("Electronic [Nokia].mp3"))

		' Action
		Dim inst = New TestDurationPlayer(("WrongMp3.mp3", CType(Nothing, Double?)), ("Electronic [Nokia].mp3", 5.0))
		InterfaceMapper.SetInstance(Of IDurationPlayer)(inst)
		DurationLibrary.GetDuration(info1)
		DurationLibrary.GetDuration(info2)

		Assert.IsFalse(info1.HasDuration)
		Assert.IsFalse(info1.IsLoadingFailed)

		Assert.IsTrue(SpinWait.SpinUntil(Function() info1.IsLoadingFailed, FileOpenDelay))
		Assert.IsFalse(info1.HasDuration)

        Assert.IsTrue(SpinWait.SpinUntil(Function() info2.HasDuration, FileOpenDelay))
        Assert.IsFalse(info2.IsLoadingFailed)
		Assert.AreEqual(5.0, info2.Duration.TotalSeconds)

        Thread.Sleep(NoNewOpenDelay)
        Assert.AreEqual(1, inst.OpenCount("WrongMp3.mp3"))
        Assert.AreEqual(1, inst.OpenCount("Electronic [Nokia].mp3"))
	End Sub

#End Region

End Class

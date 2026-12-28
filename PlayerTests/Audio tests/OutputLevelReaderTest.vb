Imports AudioChannelLibrary


<TestClass>
<TestCategory("Audio output")>
Public Class OutputLevelReaderTest

#Region " Fields "

    ''' <summary>
    ''' The endpoint IDs the opener was asked for.
    ''' </summary>
    Private ReadOnly mOpened As New List(Of String)


    ''' <summary>
    ''' Each meter the opener returned.
    ''' </summary>
    Private ReadOnly mMeters As New List(Of TestEndpointMeter)


    ''' <summary>
    ''' The readers to dispose after the test.
    ''' </summary>
    Private ReadOnly mReaders As New List(Of OutputLevelReader)


    Private mIsOpenFailing As Boolean


    ''' <summary>
    ''' The channel peaks a newly opened meter reports.
    ''' </summary>
    Private mNextChannelPeaks As Single() = {0F, 0F}


    ''' <summary>
    ''' The master peak a newly opened meter reports.
    ''' </summary>
    Private mNextMasterPeak As Single

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Setup()
        SetupTestIo()
        mOpened.Clear()
        mMeters.Clear()
        mReaders.Clear()
        mIsOpenFailing = False
        mNextChannelPeaks = {0F, 0F}
        mNextMasterPeak = 0
    End Sub


    <TestCleanup>
    Public Sub CleanUp()
        For Each reader In mReaders
            reader.Dispose()
        Next
    End Sub

#End Region


#Region " Utility "

    Private Function Open(endpointId As String) As IEndpointMeter
        mOpened.Add(endpointId)
        If mIsOpenFailing Then Return Nothing

        Dim meter As New TestEndpointMeter With {.ChannelPeaks = mNextChannelPeaks, .MasterPeak = mNextMasterPeak}
        mMeters.Add(meter)
        Return meter
    End Function


    Private Shared Function CreateChannel(endpointId As String) As AudioPhysicalChannel
        Dim channel As New AudioPhysicalChannel()

        If endpointId IsNot Nothing Then
            channel.AudioInterface = New TestEndpointOutputInterface With {.EndpointId = endpointId}
        End If

        Return channel
    End Function


    Private Function CreateReader(channel As AudioPhysicalChannel) As OutputLevelReader
        Dim reader As New OutputLevelReader(channel, AddressOf Open)
        mReaders.Add(reader)
        Return reader
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub OutputLevelReader_NoEndpoint_PlayerLevelOnly()
        Dim channel = CreateChannel(Nothing)
        Dim reader = CreateReader(channel)
        reader.Update()
        channel.LevelMeter.Add(0.5F, 1.0, 4)

        reader.Update()

        Assert.AreEqual(0.5F, reader.PlayerPeak)
        Assert.AreEqual(0F, reader.DevicePeak)
        Assert.AreEqual(OutputLevelSource.None, reader.DeviceSource)
        Assert.IsFalse(reader.HasDeviceLevel)
        Assert.AreEqual(0, mOpened.Count)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_PlayerLevel_LogKeepsItsLevel()
        Dim channel = CreateChannel(Nothing)
        Dim reader = CreateReader(channel)
        channel.LevelMeter.Add(0.5F, 1.0, 4)

        reader.Update()

        Assert.AreEqual(0.5F, channel.LevelMeter.ReadAndReset().Peak)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_LogRead_PlayerLevelKept()
        Dim channel = CreateChannel(Nothing)
        Dim reader = CreateReader(channel)
        reader.Update()
        channel.LevelMeter.Add(0.5F, 1.0, 4)
        channel.LevelMeter.ReadAndReset()

        reader.Update()

        Assert.AreEqual(0.5F, reader.PlayerPeak)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_NothingPlayed_Zero()
        Dim channel = CreateChannel(Nothing)
        Dim reader = CreateReader(channel)

        reader.Update()

        Assert.AreEqual(0F, reader.PlayerPeak)
        Assert.AreEqual(OutputLevelSource.None, reader.DeviceSource)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_EndpointChannel_BothFigures()
        Dim channel = CreateChannel("endpoint-1")
        channel.DeviceChannel = 2
        mNextChannelPeaks = {0.2F, 0.7F}
        channel.LevelMeter.Add(0.9F, 1.0, 4)
        Dim reader = CreateReader(channel)

        reader.Update()

        Assert.AreEqual(0.7F, reader.DevicePeak)
        Assert.AreEqual(OutputLevelSource.EndpointChannel, reader.DeviceSource)
        Assert.IsTrue(reader.HasDeviceLevel)
        Assert.AreEqual(0.9F, reader.PlayerPeak)
        CollectionAssert.AreEqual({"endpoint-1"}, mOpened)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_ChannelBeyondMeter_MasterPeak()
        Dim channel = CreateChannel("endpoint-1")
        channel.DeviceChannel = 3
        mNextMasterPeak = 0.4F
        Dim reader = CreateReader(channel)

        reader.Update()

        Assert.AreEqual(0.4F, reader.DevicePeak)
        Assert.AreEqual(OutputLevelSource.EndpointMaster, reader.DeviceSource)
    End Sub


    <TestMethod>
    <DataRow(1.0E-7F, 0F)>
    <DataRow(1.5F, 1.0F)>
    <DataRow(Single.NaN, 0F)>
    <DataRow(0.5F, 0.5F)>
    Public Sub OutputLevelReader_DevicePeakOutOfRange_Clamped(value As Single, expected As Single)
        Dim channel = CreateChannel("endpoint-1")
        channel.DeviceChannel = 2
        mNextChannelPeaks = {0F, value}
        Dim reader = CreateReader(channel)

        reader.Update()

        Assert.AreEqual(expected, reader.DevicePeak)
    End Sub


    <TestMethod>
    <DataRow(1.0E-7F, 0F)>
    <DataRow(1.5F, 1.0F)>
    <DataRow(0.5F, 0.5F)>
    Public Sub OutputLevelReader_PlayerPeakOutOfRange_Clamped(value As Single, expected As Single)
        Dim channel = CreateChannel(Nothing)
        Dim reader = CreateReader(channel)
        channel.LevelMeter.Add(value, 1.0, 4)

        reader.Update()

        Assert.AreEqual(expected, reader.PlayerPeak)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_MeterFails_DeviceLevelDroppedThenRetry()
        Dim channel = CreateChannel("endpoint-1")
        channel.DeviceChannel = 1
        Dim reader = CreateReader(channel)
        reader.Update()
        channel.LevelMeter.Add(0.9F, 1.0, 4)
        mMeters(0).IsFailing = True

        reader.Update()

        Assert.AreEqual(0F, reader.DevicePeak)
        Assert.AreEqual(OutputLevelSource.None, reader.DeviceSource)
        Assert.AreEqual(0.9F, reader.PlayerPeak)
        Assert.AreEqual(1, mMeters(0).DisposeCount)

        channel.LevelMeter.Add(0.3F, 1.0, 4)
        reader.Update()

        Assert.AreEqual(0.3F, reader.PlayerPeak)
        Assert.AreEqual(OutputLevelSource.None, reader.DeviceSource)

        For i = 1 To OutputLevelReader.RetryUpdates - 2
            reader.Update()
        Next

        Assert.AreEqual(1, mOpened.Count)

        reader.Update()

        Assert.AreEqual(2, mOpened.Count)
        Assert.AreEqual(OutputLevelSource.EndpointChannel, reader.DeviceSource)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_OpenFails_PlayerLevelThenRetry()
        mIsOpenFailing = True
        Dim channel = CreateChannel("endpoint-1")
        channel.LevelMeter.Add(0.5F, 1.0, 4)
        Dim reader = CreateReader(channel)

        reader.Update()

        Assert.AreEqual(0.5F, reader.PlayerPeak)
        Assert.AreEqual(OutputLevelSource.None, reader.DeviceSource)
        Assert.AreEqual(1, mOpened.Count)

        For i = 1 To OutputLevelReader.RetryUpdates
            reader.Update()
        Next

        Assert.AreEqual(2, mOpened.Count)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_LookupThrows_PlayerLevel()
        Dim channel = CreateChannel(Nothing)
        channel.AudioInterface = New TestEndpointOutputInterface With {.IsLookupFailing = True}
        Dim reader = CreateReader(channel)

        reader.Update()

        Assert.AreEqual(OutputLevelSource.None, reader.DeviceSource)
        Assert.AreEqual(0, mOpened.Count)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_NoEndpointId_NoRetry()
        Dim channel = CreateChannel(Nothing)
        Dim endpointInterface As New TestEndpointOutputInterface With {.EndpointId = Nothing}
        channel.AudioInterface = endpointInterface
        Dim reader = CreateReader(channel)

        For i = 1 To OutputLevelReader.RetryUpdates + 5
            reader.Update()
        Next

        Assert.AreEqual(1, endpointInterface.LookupCount)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_InterfaceChanged_NewEndpointOpened()
        Dim channel = CreateChannel("endpoint-1")
        Dim reader = CreateReader(channel)
        reader.Update()

        channel.AudioInterface = New TestEndpointOutputInterface With {.EndpointId = "endpoint-2"}
        reader.Update()

        CollectionAssert.AreEqual({"endpoint-1", "endpoint-2"}, mOpened)
        Assert.AreEqual(1, mMeters(0).DisposeCount)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_Invalidate_OpenedAgain()
        Dim channel = CreateChannel("endpoint-1")
        Dim reader = CreateReader(channel)
        reader.Update()

        reader.Invalidate()
        reader.Update()

        Assert.AreEqual(2, mOpened.Count)
        Assert.AreEqual(1, mMeters(0).DisposeCount)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_Dispose_MeterReleasedOnce()
        Dim channel = CreateChannel("endpoint-1")
        Dim reader = CreateReader(channel)
        reader.Update()

        reader.Dispose()
        reader.Dispose()

        Assert.AreEqual(1, mMeters(0).DisposeCount)

        channel.AudioInterface = New TestEndpointOutputInterface With {.EndpointId = "endpoint-2"}
        reader.Update()

        Assert.AreEqual(1, mOpened.Count)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_DeviceSourceChange_RaisesHasDeviceLevel()
        Dim channel = CreateChannel("endpoint-1")
        Dim reader = CreateReader(channel)
        Dim names As New List(Of String)
        AddHandler reader.PropertyChanged, Sub(sender, args) names.Add(args.PropertyName)

        reader.Update()

        CollectionAssert.Contains(names, NameOf(OutputLevelReader.DeviceSource))
        CollectionAssert.Contains(names, NameOf(OutputLevelReader.HasDeviceLevel))
    End Sub

#End Region

End Class

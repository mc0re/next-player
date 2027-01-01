Imports System.Collections.Concurrent
Imports Common
Imports RoomDivisionLibrary


<Serializable>
<CLSCompliant(True)>
Public Class AudioEnvironmentStorage
    Inherits ChannelEnvironmentStorage(Of AudioPhysicalChannel, AudioChannelLink)
    Implements IAudioEnvironmentStorage

#Region " Fields "

    Private mIsLoaded As Boolean


    Private ReadOnly mLayoutters As New ConcurrentDictionary(Of Integer, I3DLayouter(Of AudioPhysicalChannel))()

#End Region


#Region " General API "

    ''' <summary>
    ''' If no physical channels present (a new environment), create the default outputs and links.
    ''' Removes the links that are not valid and checks the devices of the outputs.
    ''' </summary>
    ''' <remarks>
    ''' Once per environment, after it is created or loaded: an environment whose outputs or links are deleted later keeps
    ''' none.
    ''' </remarks>
    Public Overrides Sub AfterLoad()
        If Physical.Count = 0 Then
            Dim firstCh = Physical.CreateNewChannel()
            firstCh.Description = "Default device"

            Dim nofDeviceChannels = firstCh.AudioInterface.Channels

            ' First position and distance between channels in default location
            Dim xFirst = If(nofDeviceChannels = 1, 0, -1)
            Dim xDist = If(nofDeviceChannels = 1, 1, 2.0F / (nofDeviceChannels - 1))
            firstCh.X = xFirst

            ' The first channel (#0) is already created, therefore from 1
            For extraCh = 1 To nofDeviceChannels - 1
                Dim nextCh = Physical.CreateNewChannel()
                nextCh.Description = firstCh.Description
                nextCh.DeviceChannel = firstCh.DeviceChannel + extraCh
                nextCh.X = xFirst + xDist * extraCh
            Next

            Links.Clear()

            For Each ch In Physical
                Links.CreateNewLink(1, ch.Channel)
            Next

            For Each lnk In Links
                lnk.DefaultPanning = GetDefaultPanning(lnk)
            Next
        End If

        RemoveInvalidLinks()
        PrepareLinks()
        CheckDevices()
        ReportDevicesByNumber()

        mIsLoaded = True
    End Sub


    ''' <summary>
    ''' Follow the devices of the outputs whose numbers changed; a missing device is reported in the message list once.
    ''' </summary>
    ''' <remarks>Runs on the UI thread: after a load and when the devices change.</remarks>
    Public Sub CheckDevices()
        For Each ph In Physical.ToList()
            Dim problem = ph.AudioInterface.CheckDevice()
            If problem Is Nothing Then Continue For

            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogWarning(
                "Physical channel '{0}': {1}", ph.Description, problem)
        Next
    End Sub


    ''' <summary>
    ''' Say in the message list which device an output of an older playlist plays on: the playlist saved only the
    ''' device's number, and the output took the name of the device that has the number on this computer now.
    ''' </summary>
    ''' <remarks>UI thread, after a load; once per output.</remarks>
    Private Sub ReportDevicesByNumber()
        For Each ph In Physical.ToList()
            Dim name = TryCast(ph.AudioInterface, WaveOutAudioInterface)?.TakeNameFromNumber()
            If name Is Nothing Then Continue For

            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogInformation(
                "Physical channel '{0}' uses device '{1}'.", ph.Description, name)
        Next
    End Sub


    ''' <summary>
    ''' Give the links their default mappings (a new link has none).
    ''' </summary>
    ''' <remarks>
    ''' A link made after the load (by a click) takes its panning from its output's place
    ''' (<see cref="GetDefaultPanning"/>), once; a link loaded without mappings keeps the centre.
    ''' </remarks>
    Public Sub PrepareLinks()
        For Each lnk In Links.ToList()
            If mIsLoaded AndAlso lnk.MappingCollection.Count = 0 Then
                lnk.DefaultPanning = GetDefaultPanning(lnk)
            End If

            lnk.AfterLoad()
        Next
    End Sub


    ''' <summary>
    ''' Stop all test sounds, also of outputs deleted or of another environment.
    ''' </summary>
    ''' <remarks>Runs on the UI thread.</remarks>
    Public Sub StopAllTests() Implements IAudioEnvironmentStorage.StopAllTests
        AudioPhysicalChannel.StopAllTestSounds()
    End Sub

#End Region


#Region " Room API "

    ''' <summary>
    ''' Pre-calculate 3D parameters to speed up later usage during playback.
    ''' </summary>
    ''' <param name="room">Room characteristic</param>
    ''' <remarks>
    ''' <see cref="AfterLoad"/> shall be called before this method.
    ''' 
    ''' Based on the list of physical channels and their coordinates in <see cref="IAudioEnvironmentStorage.Physical"/>,
    ''' calculate for the whole room parameters to be used, when the list of links
    ''' will be requested for a particular position.
    ''' 
    ''' Calculation is done for each logical channel.
    '''
    ''' A layouter swaps in a finished layout, so player threads reading it meanwhile see the old or the new one.
    ''' </remarks>
    Public Sub SetRoom(room As Room3D)
        ' Not ready yet, will be called later
        If room Is Nothing Then Return
        If Not mIsLoaded Then Return

        Dim logList = (From l In Links Select l.Logical Distinct).ToList()

        For Each logCh In logList
            Dim logChNr = logCh
            Dim layoutter = mLayoutters.GetOrAdd(logChNr, Function(ch) New Room3DFlattenedLayouter(Of AudioPhysicalChannel)())
            Dim spkList = (
                From ch In Links.GetForLogical(logChNr)
                Let ph = Physical.Channel(ch.Physical)
                Where ph IsNot Nothing
                Select Point3DHelper.Create(ph.X, ph.Y, ph.Z, {ph})
                ).ToList()

            layoutter.PrepareLayout(room, spkList)
        Next
    End Sub


    ''' <summary>
    ''' Get room layout engine for the given logical channel.
    ''' </summary>
    Public Function GetLayouter(logCh As Integer) As I3DLayouter(Of AudioPhysicalChannel) Implements IAudioEnvironmentStorage.GetLayouter
        Dim res As I3DLayouter(Of AudioPhysicalChannel) = Nothing
        Dim found = mLayoutters.TryGetValue(logCh, res)

        If Not found Then
            Throw New ArgumentException($"Cannot find layout for logical channel {logCh}.")
        End If

        Return res
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The panning of a new link: its output's place by X among the enabled outputs of the enabled links of its logical
    ''' channel (<see cref="GetOutputPanning"/>), the scale of the 2D output factor.
    ''' </summary>
    Private Function GetDefaultPanning(link As AudioChannelLink) As Single
        Dim output = Physical.Channel(link.Physical)
        If output Is Nothing Then Return 0

        Dim xList = (From lnk In GetLinks(link.Logical)
                     Where lnk.Link.IsEnabled AndAlso lnk.Physical.IsEnabled
                     Select lnk.Physical.X).ToList()

        Return GetOutputPanning(output.X, xList)
    End Function

#End Region

End Class

Imports Common


''' <summary>
''' A collection of methods for calculating channel coefficients.
''' </summary>
Public Module SoundPositionUtility

#Region " Constants "

    ''' <summary>
    ''' Speed of sound in air at room temperature [m/s]
    ''' </summary>
    Public Const SpeedOfSound As Single = 343


    Private ReadOnly RelativeCoordPrecision As Single


    Public ReadOnly RelativeVolumePrecision As Single


    ''' <summary>
    ''' A link's panning -1..1 spans the line of its ticked source channels, -0.5..0.5.
    ''' </summary>
    Private Const PanningPerLinePosition As Single = 2

#End Region


#Region " Init and clean-up "

    Sub New()
        Dim config = InterfaceMapper.GetImplementation(Of IVolumeConfiguration)()
        RelativeCoordPrecision = config.BalancePrecision
        RelativeVolumePrecision = config.VolumePrecision
    End Sub

#End Region


#Region " Panning model "

    ''' <summary>
    ''' Get panned channel influence, according to the model.
    ''' </summary>
    ''' <param name="relDist">
    ''' Relative distance between the single-point and one of the multi-point channels, 0..1
    ''' </param>
    ''' <returns>Value 0..1</returns>
    ''' <remarks>
    ''' It should always be that model(0) = 1.
    ''' Usually model(-1) = model(1) = 0.
    ''' The function must be smooth in the definition interval.
    ''' </remarks>
    Public Function GetModelValue(model As PanningModels, relDist As Single) As Single
        If relDist < 0 OrElse relDist > 1 Then Return 0

        Dim cf As Single

        Select Case model
            Case PanningModels.Fixed
                cf = 1

            Case PanningModels.ConstantVolume
                ' This is linear panning.
                cf = 1 - relDist

            Case PanningModels.ConstantPower
                ' This is square-law panning,
                ' correct for 2 outputs, less so for more.
                cf = CSng(Math.Sqrt(1.0F - relDist))

            Case PanningModels.Angular
                ' This is sine-law panning.
                cf = CSng(Math.Cos(relDist * Math.PI / 2))

            Case Else
                Throw New ArgumentException("Unsupported panning model")
        End Select

        Return cf
    End Function


    ''' <summary>
    ''' Scale the coefficients so that their level does not depend on how many channels share it: the sum of their
    ''' squares becomes 1 (constant power), for constant volume their sum.
    ''' </summary>
    ''' <remarks>
    ''' With constant power two ticked channels already give 1 and keep their values; one channel alone gives 1. All
    ''' zero (a panning beyond -1..1) stays zero.
    ''' </remarks>
    Private Sub NormalizeCoefficients(model As PanningModels, coefficients As Single())
        Dim norm = If(model = PanningModels.ConstantVolume,
                      CDbl(coefficients.Sum()),
                      Math.Sqrt(coefficients.Sum(Function(cf) CDbl(cf) * cf)))
        If norm <= 0 Then Return

        For idx = 0 To coefficients.Length - 1
            coefficients(idx) = CSng(coefficients(idx) / norm)
        Next
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Count enabled channels.
    ''' </summary>
    Public Function CountEnabledChannels(map As AudioChannelLinkMapping, allDisabled As Boolean) As EnabledChannelsCollection
        Dim res As New EnabledChannelsCollection() With {
            .SourceCount = map.MappingList.Count,
            .IsEnabled = (From m In map.MappingList Select If(allDisabled, False, m.IsSet)).ToList()
        }

        ' It's always faster with indices than with a Linq query calling lambda functions.
        Dim enabledSrcCount = 0

        For srcIdx = 0 To res.SourceCount - 1
            If res.IsEnabled(srcIdx) Then
                enabledSrcCount += 1
            End If
        Next

        res.EnabledCount = enabledSrcCount

        Return res
    End Function


    ''' <summary>
    ''' The place of a ticked source channel on the line of the ticked channels: -0.5 for the first, 0.5 for the last,
    ''' evenly spread between; 0 when only one is ticked.
    ''' </summary>
    ''' <param name="enabledIdx">The channel's index among the ticked ones, 0..</param>
    Public Function GetSourceChannelPosition(enabledIdx As Integer, enabledCount As Integer) As Single
        If enabledCount = 1 Then Return 0

        Return -1.0F / 2 + enabledIdx / (enabledCount - 1.0F)
    End Function


    ''' <summary>
    ''' The place of an output by its X among the outputs at <paramref name="xList"/>: -0.5 for the left-most, 0.5 for
    ''' the right-most, scaled between; 0 when all are at the same X.
    ''' </summary>
    Public Function GetOutputPlace(x As Double, xList As IEnumerable(Of Double)) As Single
        Dim xMin = xList.Aggregate(x, Function(m, v) Math.Min(m, v))
        Dim xMax = xList.Aggregate(x, Function(m, v) Math.Max(m, v))
        If IsEqual(xMin, xMax) Then Return 0

        Return CSng((x - xMin) / (xMax - xMin) - 0.5)
    End Function


    ''' <summary>
    ''' The link panning (-1..1) of an output's place (<see cref="GetOutputPlace"/>): the first channel of a file on the
    ''' left-most output, the last on the right-most.
    ''' </summary>
    Public Function GetOutputPanning(x As Double, xList As IEnumerable(Of Double)) As Single
        Return GetOutputPlace(x, xList) * PanningPerLinePosition
    End Function


    ''' <summary>
    ''' The link panning (-1..1) that puts the sound on each ticked channel of the mapping, in the order of the ticks.
    ''' </summary>
    Public Function GetTickedChannelPannings(map As AudioChannelLinkMapping) As Single()
        Dim info = CountEnabledChannels(map, False)

        Return (From idx In Enumerable.Range(0, info.EnabledCount)
                Select GetSourceChannelPosition(idx, info.EnabledCount) * PanningPerLinePosition).ToArray()
    End Function


    ''' <summary>
    ''' Calculate distances between the enabled source channels
    ''' and the single mono channel, offset by <paramref name="srcPanning"/>.
    ''' </summary>
    ''' <param name="srcPanning">
    ''' Location of the source on the line, where the source channels are distributed.
    ''' </param>
    ''' <param name="normalize">
    ''' If True, keep the level whatever the number of channels (<see cref="NormalizeCoefficients"/>)
    ''' </param>
    ''' <returns>An array of distances, 0 where disabled</returns>
    ''' <remarks>
    ''' The channels in the source data are evenly distributed
    ''' within a line, centered at 0 and having a length of 1.
    ''' 
    ''' The outer channels are thus placed at -0.5 and 0.5;
    ''' if there is only one channel, it's location is 0.
    ''' 
    ''' Source panning is only applicable if there is more than one
    ''' enabled source channel.
    ''' </remarks>
    Public Function CalculatePanningCoefficients(
        model As PanningModels,
        srcPanning As Single,
        chInfo As EnabledChannelsCollection,
        normalize As Boolean
    ) As Single()
        Dim res = New Single(chInfo.SourceCount - 1) {}
        Dim enabledSrcIdx = 0

        ' If there is only one channel, its location is 0
        If chInfo.EnabledCount = 1 Then
            srcPanning = 0
        End If

        For srcIdx = 0 To chInfo.SourceCount - 1
            If Not chInfo.IsEnabled(srcIdx) Then Continue For

            ' A value in [-0.5..0.5], 0 if only 1 input channel is enabled
            Dim srcChPos = GetSourceChannelPosition(enabledSrcIdx, chInfo.EnabledCount)

            ' Distance between the given sound source and the current sound sink
            Dim dist = Math.Abs(srcChPos - srcPanning)

            Dim cf As Single

            If dist < RelativeCoordPrecision Then
                cf = 1
            ElseIf dist > 1.0F - RelativeCoordPrecision Then
                cf = 0
            Else
                cf = GetModelValue(model, dist)
            End If

            res(srcIdx) = cf

            enabledSrcIdx += 1
        Next

        If normalize Then
            NormalizeCoefficients(model, res)
        End If

        Return res
    End Function


    ''' <summary>
    ''' Multiply the given arrays, then multiply by <paramref name="volume"/>.
    ''' </summary>
    Public Function MultiplyCoef(
        chInfo As EnabledChannelsCollection, volume As Single,
        ParamArray srcToCh As Single()()
    ) As Single()
        Dim res = New Single(chInfo.SourceCount - 1) {}

        For srcIdx = 0 To chInfo.SourceCount - 1
            If Not chInfo.IsEnabled(srcIdx) Then Continue For

            Dim mult = volume

            For Each arr In srcToCh
                mult *= arr(srcIdx)
            Next

            res(srcIdx) = mult
        Next

        Return res
    End Function


    ''' <summary>
    ''' Trim the value to be within the given boundaries.
    ''' </summary>
    Public Function Trim(value As Double, min As Double, max As Double) As Double
        If value < min Then
            Return min
        ElseIf value > max Then
            Return max
        Else
            Return value
        End If
    End Function


    ''' <summary>
    ''' Adjust volume of the sample and eventually clip it; NaN becomes silence.
    ''' </summary>
    Public Function TrimSample(sample As Single) As Single
        If Single.IsNaN(sample) Then
            sample = 0
        ElseIf sample < -1 Then
            sample = -1
        ElseIf sample > 1 Then
            sample = 1
        End If

        Return sample
    End Function


    ''' <summary>
    ''' Create coefficients for a physical channel and the corresponding link.
    ''' </summary>
    ''' <remarks>
    ''' Panning is calculated based on the X-coordinate of a speaker,
    ''' where the left-most is -1, right-most - +1.
    ''' 
    ''' If <see cref="SourcePanningInfo.IsEnabled"/> is False,
    ''' the array of coefficients is not created.
    ''' </remarks>
    Public Function CreatePanningInfo(Of TPosition)(
        nofSourceChannels As Integer,
        lnk As LinkResult(Of AudioChannelLink, AudioPhysicalChannel),
        position As TPosition
    ) As SourcePanningInfo(Of TPosition)
        Dim link = lnk.Link
        Dim physical = lnk.Physical

        Dim info As New SourcePanningInfo(Of TPosition) With {
            .PhysicalNr = physical.Channel,
            .IsEnabled = link.IsEnabled AndAlso physical.IsEnabled,
            .SpeakerPosition = position
        }

        Dim map = link.GetMappingOrDefault(nofSourceChannels)
        info.EnabledMap = CountEnabledChannels(map, Not info.IsEnabled)

        If info.EnabledMap.EnabledCount = 0 Then
            ' None enabled, act as if the link is disabled
            info.IsEnabled = False
        End If

        If Not info.IsEnabled Then
            Return info
        End If

        ' The link's panning defines the source mono point location.
        ' Normalized: the ticked channels share the power, however many they are.
        info.SourceToMono =
            MultiplyCoef(info.EnabledMap, GetOutputVolume(link, physical),
            CalculatePanningCoefficients(map.PanningModel, map.Panning / PanningPerLinePosition, info.EnabledMap, True))

        info.Delay = link.Delay + physical.Delay

        Return info
    End Function


    ''' <summary>
    ''' The volume of a link and its output together; negative when one of them reverses the phase.
    ''' </summary>
    Public Function GetOutputVolume(link As AudioChannelLink, physical As AudioPhysicalChannel) As Single
        Dim volume = link.Volume * physical.Volume

        Return If(link.ReversedPhase Xor physical.ReversedPhase, -volume, volume)
    End Function

#End Region

End Module

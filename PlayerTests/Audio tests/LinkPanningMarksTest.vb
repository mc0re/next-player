Imports System.Globalization
Imports System.Windows
Imports AudioChannelLibrary
Imports Common
Imports WpfResources


<TestClass>
<TestCategory("Link panning marks")>
Public Class LinkPanningMarksTest

#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub

#End Region


#Region " Test utility "

    Private Shared Function CreateMapping(ticks As String) As AudioChannelLinkMapping
        Dim map As New AudioChannelLinkMapping(ticks.Length, 0)

        For idx = 0 To ticks.Length - 1
            map.MappingList(idx).IsSet = (ticks(idx) = "+"c)
        Next

        Return map
    End Function


    Private Shared Function GetCoefficients(ticks As String, panning As Single) As Single()
        Dim storage As New TestAudioEnvironmentStorage("1:0:" & ticks)
        Dim lnk = storage.GetLinks(storage.LastLogicalChannel).Single()
        lnk.Link.GetMappingOrDefault(ticks.Length).Panning = panning

        Return CreatePanningInfo(ticks.Length, lnk, 0F).SourceToMono
    End Function


    Private Shared Function GetTickedIndices(ticks As String) As Integer()
        Return Enumerable.Range(0, ticks.Length).Where(Function(idx) ticks(idx) = "+"c).ToArray()
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    <DataRow("++", "-1 1")>
    <DataRow("+++", "-1 0 1")>
    <DataRow("++++", "-1 -0.3333 0.3333 1")>
    <DataRow("++++++", "-1 -0.6 -0.2 0.2 0.6 1")>
    <DataRow("++--+-", "-1 0 1")>
    <DataRow("-+--+-", "-1 1")>
    <DataRow("--+---", "0")>
    <DataRow("------", "")>
    Public Sub TickedChannelPannings_Ticks_Ok(ticks As String, expected As String)
        Dim exp = expected.Split({" "c}, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(s) Single.Parse(s, CultureInfo.InvariantCulture)).ToArray()

        Dim actual = GetTickedChannelPannings(CreateMapping(ticks))

        Assert.AreEqual(exp.Length, actual.Length)

        For idx = 0 To exp.Length - 1
            Assert.AreEqual(exp(idx), actual(idx), 0.0001F)
        Next
    End Sub


    <TestMethod>
    <DataRow("++")>
    <DataRow("+++")>
    <DataRow("++++")>
    <DataRow("++++++")>
    <DataRow("++--+-")>
    <DataRow("+-+-++")>
    <DataRow("-+--+-")>
    Public Sub TickedChannelPannings_AtEachMark_ThatChannelLoudest(ticks As String)
        Dim marks = GetTickedChannelPannings(CreateMapping(ticks))
        Dim ticked = GetTickedIndices(ticks)

        For k = 0 To marks.Length - 1
            Dim coef = GetCoefficients(ticks, marks(k))

            For Each j In ticked
                If j = ticked(k) Then Continue For

                Assert.IsTrue(coef(ticked(k)) > coef(j),
                              $"Mark {k} of {ticks}: channel {ticked(k) + 1} {coef(ticked(k))}, channel {j + 1} {coef(j)}")
            Next

            For idx = 0 To ticks.Length - 1
                If ticks(idx) = "+"c Then Continue For

                Assert.AreEqual(0F, coef(idx))
            Next
        Next
    End Sub


    <TestMethod>
    <DataRow("+++")>
    <DataRow("++++")>
    <DataRow("++++++")>
    <DataRow("++--+-")>
    Public Sub TickedChannelPannings_BetweenTwoMarks_NeighboursEqual(ticks As String)
        Dim marks = GetTickedChannelPannings(CreateMapping(ticks))
        Dim ticked = GetTickedIndices(ticks)

        For k = 0 To marks.Length - 2
            Dim coef = GetCoefficients(ticks, (marks(k) + marks(k + 1)) / 2)

            Assert.AreEqual(coef(ticked(k)), coef(ticked(k + 1)), 0.00001F,
                            $"Between marks {k} and {k + 1} of {ticks}: channel {ticked(k) + 1} {coef(ticked(k))}, channel {ticked(k + 1) + 1} {coef(ticked(k + 1))}")
        Next
    End Sub


    <TestMethod>
    <DataRow("++--+-", "-1 0 1")>
    <DataRow("-+--+-", "-1 1")>
    <DataRow("+-", "none")>
    <DataRow("------", "none")>
    Public Sub MappingChannelPositionsConverter_Ticks_Ok(ticks As String, expected As String)
        Dim mapping = CreateMapping(ticks)

        Dim actual = New MappingChannelPositionsConverter().Convert(
            New Object() {mapping, mapping.MappingList}, GetType(IList(Of Double)), Nothing, CultureInfo.InvariantCulture)

        If expected = "none" Then
            Assert.IsNull(actual)
            Return
        End If

        Dim exp = expected.Split({" "c}, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(s) Double.Parse(s, CultureInfo.InvariantCulture)).ToArray()
        Dim act = CType(actual, IList(Of Double))

        Assert.AreEqual(exp.Length, act.Count)

        For idx = 0 To exp.Length - 1
            Assert.AreEqual(exp(idx), act(idx), 0.0001)
        Next
    End Sub


    <TestMethod>
    Public Sub MappingChannelPositionsConverter_MissingMapping_Nothing()
        Dim actual = New MappingChannelPositionsConverter().Convert(
            New Object() {DependencyProperty.UnsetValue, DependencyProperty.UnsetValue},
            GetType(IList(Of Double)), Nothing, CultureInfo.InvariantCulture)

        Assert.IsNull(actual)
    End Sub


    <TestMethod>
    Public Sub BalanceControl_GetMarkOffsets_Ok()
        Dim actual = BalanceControl.GetMarkOffsets({-1.0, 0.0, 0.5, 1.0}, -1, 1, 200)
        Dim expected = {0.0, 100.0, 150.0, 200.0}

        Assert.AreEqual(expected.Length, actual.Count)

        For idx = 0 To expected.Length - 1
            Assert.AreEqual(expected(idx), actual(idx), 0.0001)
        Next
    End Sub


    <TestMethod>
    Public Sub BalanceControl_GetMarkOffsets_NoPositions_Nothing()
        Assert.IsNull(BalanceControl.GetMarkOffsets(Nothing, -1, 1, 200))
        Assert.IsNull(BalanceControl.GetMarkOffsets({0.0}, 1, 1, 200))
    End Sub


    <TestMethod>
    <DataRow(0.0, 200.0, 3.0, 3.0)>
    <DataRow(1.0, 200.0, 3.0, 197.0)>
    <DataRow(0.5, 200.0, 3.0, 100.0)>
    <DataRow(0.0, 200.0, 0.0, 0.0)>
    <DataRow(1.0, 200.0, 0.0, 200.0)>
    <DataRow(0.5, 4.0, 3.0, 3.0)>
    Public Sub PositionedRangeBase_GetIndicatorWidth_Ok(relPos As Double, trackLength As Double, inset As Double,
                                                        expected As Double)
        Assert.AreEqual(expected, PositionedRangeBase.GetIndicatorWidth(relPos, trackLength, inset), 0.0001)
    End Sub


    <TestMethod>
    <DataRow(3.0, 200.0, 3.0, 0.0)>
    <DataRow(197.0, 200.0, 3.0, 1.0)>
    <DataRow(100.0, 200.0, 3.0, 0.5)>
    <DataRow(0.0, 200.0, 3.0, 0.0)>
    <DataRow(200.0, 200.0, 3.0, 1.0)>
    <DataRow(50.0, 200.0, 0.0, 0.25)>
    <DataRow(210.0, 200.0, 0.0, 1.05)>
    <DataRow(10.0, 6.0, 3.0, 0.0)>
    Public Sub PositionedRangeBase_GetRelativePosition_Ok(coord As Double, trackLength As Double, inset As Double,
                                                          expected As Double)
        Assert.AreEqual(expected, PositionedRangeBase.GetRelativePosition(coord, trackLength, inset), 0.0001)
    End Sub


    <TestMethod>
    Public Sub BalanceControl_GetMarkOffsets_Inset_ThumbCentres()
        Dim actual = BalanceControl.GetMarkOffsets({-1.0, 0.0, 1.0}, -1, 1, 200, BalanceControl.ThumbHalfWidth)
        Dim expected = {3.0, 100.0, 197.0}

        Assert.AreEqual(expected.Length, actual.Count)

        For idx = 0 To expected.Length - 1
            Assert.AreEqual(expected(idx), actual(idx), 0.0001)
        Next
    End Sub

#End Region

End Class

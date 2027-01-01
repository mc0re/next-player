Imports WpfResources


<TestClass>
<TestCategory("Converters")>
Public Class LevelBarBallisticsTest

    Private Const Delta As Double = 0.000001


    <TestMethod>
    <DataRow(0.0, -60.0)>
    <DataRow(-1.0, -60.0)>
    <DataRow(1.0, 0.0)>
    <DataRow(2.0, 0.0)>
    <DataRow(0.1, -20.0)>
    <DataRow(0.01, -40.0)>
    <DataRow(0.0001, -60.0)>
    Public Sub LevelBarBallistics_ToDecibels(peak As Double, expected As Double)
        Assert.AreEqual(expected, LevelBarBallistics.ToDecibels(peak), Delta)
    End Sub


    <TestMethod>
    <DataRow(-60.0, 0.0)>
    <DataRow(-80.0, 0.0)>
    <DataRow(-30.0, 0.5)>
    <DataRow(0.0, 1.0)>
    <DataRow(6.0, 1.0)>
    Public Sub LevelBarBallistics_ToPosition(decibels As Double, expected As Double)
        Assert.AreEqual(expected, LevelBarBallistics.ToPosition(decibels), Delta)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_Silence_Empty()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(0, 0.033)

        Assert.AreEqual(0.0, ballistics.LevelPosition, Delta)
        Assert.AreEqual(0.0, ballistics.HoldPosition, Delta)
        Assert.IsFalse(ballistics.IsFullScale)
        Assert.AreEqual(String.Empty, ballistics.ReadOut)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_Rise_Immediate()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(0.1, 0.033)

        Assert.AreEqual(40.0 / 60, ballistics.LevelPosition, Delta)
        Assert.AreEqual("-20 dB", ballistics.ReadOut)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_Fall_TwentyDecibelsPerSecond()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(1, 0)
        ballistics.Update(0, 0.5)

        Assert.AreEqual(50.0 / 60, ballistics.LevelPosition, Delta)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_Fall_StopsAtMinimum()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(1, 0)
        ballistics.Update(0, 10)

        Assert.AreEqual(0.0, ballistics.LevelPosition, Delta)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_Hold_KeepsPeak()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(0.1, 0)
        ballistics.Update(0, 1.0)

        Assert.AreEqual(40.0 / 60, ballistics.HoldPosition, Delta)
        Assert.AreEqual("-20 dB", ballistics.ReadOut)
        Assert.AreEqual(20.0 / 60, ballistics.LevelPosition, Delta)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_Hold_Expires_FollowsLevel()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(0.1, 0)
        ballistics.Update(0, 1.0)
        ballistics.Update(0, 0.6)

        Assert.AreEqual(8.0 / 60, ballistics.LevelPosition, Delta)
        Assert.AreEqual(8.0 / 60, ballistics.HoldPosition, Delta)
        Assert.AreEqual("-52 dB", ballistics.ReadOut)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_HigherPeak_ResetsHold()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(0.1, 0)
        ballistics.Update(0.5, 1.0)

        Assert.AreEqual("-6 dB", ballistics.ReadOut)
        Assert.AreEqual((60 + 20 * Math.Log10(0.5)) / 60, ballistics.HoldPosition, Delta)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_FullScale()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(0.995, 0)

        Assert.IsTrue(ballistics.IsFullScale)
        Assert.AreEqual("0.0 dB", ballistics.ReadOut)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_BelowFullScale()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(0.9, 0)

        Assert.IsFalse(ballistics.IsFullScale)
        Assert.AreEqual("-0.9 dB", ballistics.ReadOut)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_AtThreshold_FullScale()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(0.98, 0)

        Assert.IsTrue(ballistics.IsFullScale)
        Assert.AreEqual("-0.2 dB", ballistics.ReadOut)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_JustBelowThreshold_NotFullScale()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(0.975, 0)

        Assert.IsFalse(ballistics.IsFullScale)
        Assert.AreEqual("-0.2 dB", ballistics.ReadOut)
    End Sub


    <TestMethod>
    <DataRow(0.0, "0.0 dB")>
    <DataRow(-0.04, "0.0 dB")>
    <DataRow(-0.3, "-0.3 dB")>
    <DataRow(-0.94, "-0.9 dB")>
    <DataRow(-0.96, "-1 dB")>
    <DataRow(-1.0, "-1 dB")>
    <DataRow(-1.4, "-1 dB")>
    <DataRow(-12.4, "-12 dB")>
    <DataRow(-59.6, "-60 dB")>
    <DataRow(-60.0, "")>
    <DataRow(-80.0, "")>
    Public Sub LevelBarBallistics_FormatReadOut_Ok(decibels As Double, expected As String)
        Assert.AreEqual(expected, LevelBarBallistics.FormatReadOut(decibels))
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_FullPeak_ReadsZero()
        Dim ballistics As New LevelBarBallistics()

        ballistics.Update(1, 0)

        Assert.IsTrue(ballistics.IsFullScale)
        Assert.AreEqual("0.0 dB", ballistics.ReadOut)
    End Sub


    <TestMethod>
    Public Sub LevelBarBallistics_Update_RaisesPropertyChanged()
        Dim ballistics As New LevelBarBallistics()
        Dim names As New List(Of String)()
        AddHandler ballistics.PropertyChanged, Sub(sender, args) names.Add(args.PropertyName)

        ballistics.Update(0.5, 0)

        CollectionAssert.Contains(names, NameOf(LevelBarBallistics.LevelPosition))
        CollectionAssert.Contains(names, NameOf(LevelBarBallistics.ReadOut))
    End Sub


    <TestMethod>
    <DataRow("-9 dB", "-15 dB", True, False, "Player -9 dB; device -15 dB")>
    <DataRow("-9 dB", "", True, False, "Player -9 dB; device silent")>
    <DataRow("", "", True, False, "Player silent; device silent")>
    <DataRow("-9 dB", "-15 dB", False, False, "Player -9 dB; no device level")>
    <DataRow("", Nothing, False, False, "Player silent; no device level")>
    <DataRow("-9 dB", "-15 dB", True, True, "Player -9 dB; device -15 dB; clipped")>
    <DataRow("", Nothing, False, True, "Player silent; no device level; clipped")>
    Public Sub LevelBarBallistics_FormatStatus_Ok(player As String, device As String, hasDevice As Boolean,
                                                  isClipped As Boolean, expected As String)
        Assert.AreEqual(expected, LevelBarBallistics.FormatStatus(player, device, hasDevice, isClipped))
    End Sub

End Class

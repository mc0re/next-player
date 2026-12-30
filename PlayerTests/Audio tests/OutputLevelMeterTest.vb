Imports System.Threading.Tasks
Imports AudioChannelLibrary


<TestClass>
<TestCategory("Audio output")>
Public Class OutputLevelMeterTest

#Region " Tests "

    <TestMethod>
    Public Sub OutputLevelMeter_NothingAdded_Zero()
        Dim level = New OutputLevelMeter().ReadAndReset()

        Assert.AreEqual(0F, level.Peak)
        Assert.AreEqual(0F, level.Rms)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_TwoBuffers_PeakIsLargestRmsOfAll()
        Dim meter As New OutputLevelMeter()
        meter.Add(0.5F, 1.0, 4)
        meter.Add(0.25F, 0.5, 4)

        Dim level = meter.ReadAndReset()

        Assert.AreEqual(0.5F, level.Peak)
        Assert.AreEqual(Math.Sqrt(1.5 / 8), level.Rms, 0.0001)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_Read_StartsAgainFromSilence()
        Dim meter As New OutputLevelMeter()
        meter.Add(0.5F, 1.0, 4)
        meter.ReadAndReset()

        Dim level = meter.ReadAndReset()

        Assert.AreEqual(0F, level.Peak)
        Assert.AreEqual(0F, level.Rms)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_NoSamples_NothingAdded()
        Dim meter As New OutputLevelMeter()
        meter.Add(0.9F, 1.0, 0)

        Dim level = meter.ReadAndReset()

        Assert.AreEqual(0F, level.Peak)
        Assert.AreEqual(0F, level.Rms)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_NotANumber_LeftOut()
        Dim meter As New OutputLevelMeter()
        meter.Add(Single.NaN, 1.0, 4)
        meter.Add(0.5F, Double.NaN, 4)
        meter.Add(0.25F, 0.25, 4)

        Dim level = meter.ReadAndReset()

        Assert.AreEqual(0.25F, level.Peak)
        Assert.AreEqual(Math.Sqrt(0.25 / 4), level.Rms, 0.0001)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_ManyThreads_AllCounted()
        Dim meter As New OutputLevelMeter()

        Parallel.For(0, 10000, Sub(i) meter.Add(If(i = 5000, 0.75F, 0.5F), 1.0, 1))
        Dim level = meter.ReadAndReset()

        Assert.AreEqual(0.75F, level.Peak)
        Assert.AreEqual(1.0, level.Rms, 0.0001)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_DisplayPeak_IndependentOfRead()
        Dim meter As New OutputLevelMeter()
        meter.Add(0.5F, 1.0, 4)
        meter.ReadAndReset()

        Assert.AreEqual(0.5F, meter.ReadDisplayPeak())
        Assert.AreEqual(0F, meter.ReadDisplayPeak())
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_DisplayPeak_LargestSinceRead()
        Dim meter As New OutputLevelMeter()
        meter.Add(0.25F, 0.1, 4)
        meter.Add(0.5F, 0.1, 4)

        Assert.AreEqual(0.5F, meter.ReadDisplayPeak())
        Assert.AreEqual(0.5F, meter.ReadAndReset().Peak)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_NothingClipped_NotClipped()
        Assert.IsFalse(New OutputLevelMeter().IsClipped)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_Clipped_ClippedOnlyWithinHold()
        Dim meter As New OutputLevelMeter()
        meter.AddClipped(3)
        Dim now = Stopwatch.GetTimestamp()
        Dim hold = Stopwatch.Frequency * OutputLevelMeter.ClipHoldMilliseconds \ 1000
        Dim margin = Stopwatch.Frequency \ 10

        Assert.IsTrue(meter.IsClipped)
        Assert.IsTrue(meter.IsClippedAt(now + hold - margin))
        Assert.IsFalse(meter.IsClippedAt(now + hold + margin))
        Assert.AreEqual(3L, meter.ClippedSamples)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_ResetClipping_NotClipped()
        Dim meter As New OutputLevelMeter()
        meter.AddClipped(5)

        meter.ResetClipping()

        Assert.IsFalse(meter.IsClipped)
        Assert.AreEqual(0L, meter.ClippedSamples)
    End Sub


    <TestMethod>
    Public Sub OutputLevelMeter_AddClippedZero_NotClipped()
        Dim meter As New OutputLevelMeter()

        meter.AddClipped(0)

        Assert.IsFalse(meter.IsClipped)
    End Sub


    <TestMethod>
    Public Sub OutputLevel_ToString_PeakSlashRms()
        Assert.AreEqual("0.5000/0.2500", New OutputLevel(0.5F, 0.25F).ToString())
    End Sub

#End Region

End Class

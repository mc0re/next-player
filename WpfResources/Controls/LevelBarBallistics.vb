Imports System.Globalization
Imports Common


''' <summary>
''' The output level as a bar shows it: decibels, fall-off, peak hold and read-out.
''' </summary>
''' <remarks>Pure logic; the caller passes the time between updates.</remarks>
Public Class LevelBarBallistics
    Inherits PropertyChangedHelper

#Region " Constants "

    ''' <summary>
    ''' The empty end of the bar, in decibels.
    ''' </summary>
    Public Const MinimumDecibels As Double = -60


    ''' <summary>
    ''' How fast the bar falls, in decibels per second.
    ''' </summary>
    Public Const FallDecibelsPerSecond As Double = 20


    ''' <summary>
    ''' How long the peak mark stays, in seconds.
    ''' </summary>
    Public Const HoldSeconds As Double = 1.5


    ''' <summary>
    ''' A peak at or above this counts as full scale.
    ''' </summary>
    Public Const FullScalePeak As Double = 0.98

#End Region


#Region " Fields "

    Private Shared ReadOnly FullScaleDecibels As Double = 20 * Math.Log10(FullScalePeak)


    Private mLevelDecibels As Double = MinimumDecibels


    Private mHoldDecibels As Double = MinimumDecibels


    ''' <summary>
    ''' Seconds since the hold was set.
    ''' </summary>
    Private mHoldAge As Double

#End Region


#Region " LevelPosition notifying property "

    Private mLevelPosition As Double


    ''' <summary>
    ''' The level as a share of the bar, 0..1.
    ''' </summary>
    Public Property LevelPosition As Double
        Get
            Return mLevelPosition
        End Get
        Private Set(value As Double)
            SetField(mLevelPosition, value, Function() LevelPosition)
        End Set
    End Property

#End Region


#Region " HoldPosition notifying property "

    Private mHoldPosition As Double


    ''' <summary>
    ''' The held peak as a share of the bar, 0..1.
    ''' </summary>
    Public Property HoldPosition As Double
        Get
            Return mHoldPosition
        End Get
        Private Set(value As Double)
            SetField(mHoldPosition, value, Function() HoldPosition)
        End Set
    End Property

#End Region


#Region " IsFullScale notifying property "

    Private mIsFullScale As Boolean


    ''' <summary>
    ''' Whether the held peak is at full scale.
    ''' </summary>
    Public Property IsFullScale As Boolean
        Get
            Return mIsFullScale
        End Get
        Private Set(value As Boolean)
            SetField(mIsFullScale, value, Function() IsFullScale)
        End Set
    End Property

#End Region


#Region " ReadOut notifying property "

    Private mReadOut As String = String.Empty


    ''' <summary>
    ''' The held peak as text ("-12 dB", "-0.3 dB"), empty below the scale.
    ''' </summary>
    Public Property ReadOut As String
        Get
            Return mReadOut
        End Get
        Private Set(value As String)
            SetField(mReadOut, value, Function() ReadOut)
        End Set
    End Property

#End Region


#Region " API "

    ''' <summary>
    ''' Take a new peak (linear, 0..1) and the seconds since the last update.
    ''' </summary>
    Public Sub Update(peak As Double, elapsedSeconds As Double)
        Dim peakDecibels = ToDecibels(peak)
        Dim elapsed = Math.Max(0, elapsedSeconds)

        mLevelDecibels = Math.Max(peakDecibels, Math.Max(MinimumDecibels, mLevelDecibels - FallDecibelsPerSecond * elapsed))
        mHoldAge += elapsed

        If peakDecibels >= mHoldDecibels Then
            mHoldDecibels = peakDecibels
            mHoldAge = 0
        ElseIf mHoldAge > HoldSeconds Then
            mHoldDecibels = mLevelDecibels
        End If

        LevelPosition = ToPosition(mLevelDecibels)
        HoldPosition = ToPosition(mHoldDecibels)
        IsFullScale = mHoldDecibels >= FullScaleDecibels
        ReadOut = FormatReadOut(mHoldDecibels)
    End Sub


    ''' <summary>
    ''' A linear peak in decibels, limited to <see cref="MinimumDecibels"/> and 0.
    ''' </summary>
    Public Shared Function ToDecibels(peak As Double) As Double
        If Double.IsNaN(peak) OrElse peak <= 0 Then Return MinimumDecibels

        Return Math.Max(MinimumDecibels, 20 * Math.Log10(Math.Min(peak, 1)))
    End Function


    ''' <summary>
    ''' Decibels as a share of the bar, 0..1.
    ''' </summary>
    Public Shared Function ToPosition(decibels As Double) As Double
        Return Math.Max(0, Math.Min(1, (decibels - MinimumDecibels) / -MinimumDecibels))
    End Function


    ''' <summary>
    ''' The text for a held peak: one decimal above -1 dB ("-0.3 dB", "0.0 dB"), whole decibels below ("-12 dB"),
    ''' empty below the scale.
    ''' </summary>
    Public Shared Function FormatReadOut(decibels As Double) As String
        If decibels <= MinimumDecibels Then Return String.Empty

        Dim tenths = Math.Round(decibels, 1)

        If tenths >= 0 Then Return "0.0 dB"
        If tenths > -1 Then Return String.Format(CultureInfo.InvariantCulture, "{0:0.0} dB", tenths)

        Return String.Format(CultureInfo.InvariantCulture, "{0} dB", CInt(Math.Round(decibels)))
    End Function


    ''' <summary>
    ''' Both figures and the clip for scripts and screen readers: "Player -9 dB; device -15 dB",
    ''' "Player silent; no device level; clipped".
    ''' </summary>
    Public Shared Function FormatStatus(playerReadOut As String, deviceReadOut As String, hasDeviceLevel As Boolean,
                                        isClipped As Boolean) As String
        Dim player = "Player " & If(String.IsNullOrEmpty(playerReadOut), "silent", playerReadOut)
        Dim device = If(hasDeviceLevel,
            "device " & If(String.IsNullOrEmpty(deviceReadOut), "silent", deviceReadOut),
            "no device level")
        Dim status = player & "; " & device

        Return If(isClipped, status & "; clipped", status)
    End Function

#End Region

End Class

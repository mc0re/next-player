Imports System.Globalization


''' <summary>
''' The level played on a physical channel over a period: the peak and the RMS of the samples, 1 = full scale.
''' </summary>
<CLSCompliant(True)>
Public Structure OutputLevel

#Region " Properties "

    ''' <summary>
    ''' The largest magnitude of a sample.
    ''' </summary>
    Public ReadOnly Property Peak As Single


    ''' <summary>
    ''' The root of the mean square of the samples.
    ''' </summary>
    Public ReadOnly Property Rms As Single

#End Region


#Region " Init and clean-up "

    Public Sub New(peak As Single, rms As Single)
        Me.Peak = peak
        Me.Rms = rms
    End Sub

#End Region


#Region " ToString "

    ''' <summary>
    ''' Peak and RMS as "0.5000/0.3536", in the invariant culture.
    ''' </summary>
    Public Overrides Function ToString() As String
        Return String.Format(CultureInfo.InvariantCulture, "{0:0.0000}/{1:0.0000}", Peak, Rms)
    End Function

#End Region

End Structure

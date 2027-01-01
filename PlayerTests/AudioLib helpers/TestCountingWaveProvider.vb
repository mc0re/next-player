Imports System.Threading
Imports NAudio.Wave


''' <summary>
''' Gives silence and counts the bytes read; fails on demand.
''' </summary>
Friend Class TestCountingWaveProvider
    Implements IWaveProvider

#Region " Fields "

    Private mBytesRead As Long

#End Region


#Region " Properties "

    Public ReadOnly Property WaveFormat As WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2) Implements IWaveProvider.WaveFormat


    Public ReadOnly Property BytesRead As Long
        Get
            Return Interlocked.Read(mBytesRead)
        End Get
    End Property


    Public Property IsFailing As Boolean

#End Region


#Region " IWaveProvider implementation "

    Public Function Read(buffer() As Byte, offset As Integer, count As Integer) As Integer Implements IWaveProvider.Read
        If IsFailing Then Throw New InvalidOperationException("Test read failure.")

        Array.Clear(buffer, offset, count)
        Interlocked.Add(mBytesRead, count)

        Return count
    End Function

#End Region

End Class

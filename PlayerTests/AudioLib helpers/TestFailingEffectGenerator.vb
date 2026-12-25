Imports AudioPlayerLibrary
Imports PlayerActions


''' <summary>
''' The effect generator of the player, failing on demand: a library operation that generates a fade fails halfway.
''' </summary>
Friend Class TestFailingEffectGenerator
    Implements IEffectGenerator

#Region " Fields "

    Private ReadOnly mGenerator As New EffectGenerator()

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether generating an effect throws.
    ''' </summary>
    Public Property IsFailing As Boolean

#End Region


#Region " IEffectGenerator implementation "

    Public Function Generate(
        genType As GeneratedVolumeAutomationTypes,
        target As ISoundProducer,
        duration As TimeSpan) As IPlayerAction Implements IEffectGenerator.Generate

        If IsFailing Then Throw New InvalidOperationException("Effect not generated.")

        Return mGenerator.Generate(genType, target, duration)
    End Function

#End Region

End Class

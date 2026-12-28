Imports AudioChannelLibrary


''' <summary>
''' A coefficient generator that gives the same modifiers to every output.
''' </summary>
Public Class TestCoefficientGenerator
    Implements ICoefficientGenerator

#Region " Fields "

    Private ReadOnly mModifiers As ChannelModifier()

#End Region


#Region " Init and clean-up "

    Public Sub New(ParamArray modifiers As ChannelModifier())
        mModifiers = modifiers
    End Sub

#End Region


#Region " ICoefficientGenerator implementation "

    Public Function Generate(phChNr As Integer) As ChannelModifierCollection Implements ICoefficientGenerator.Generate
        Dim res As New ChannelModifierCollection()
        res.AddRange(mModifiers)

        Return res
    End Function

#End Region

End Class

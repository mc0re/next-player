Imports Common
Imports WpfResources


''' <summary>
''' A channel editor without a template and without channels, for its switches and the rule of the shown parts.
''' </summary>
Public Class TestChannelEditor
    Inherits ChannelEditorControlBase

#Region " ChannelEditorControlBase implementation "

    Protected Overrides Sub AddLogicalCommandOverride()
    End Sub


    Protected Overrides Sub DeleteLogicalCommandOverride(logChannel As ILogicalChannel)
    End Sub


    Protected Overrides Sub TestLogicalCommandOverride(logChannel As ILogicalChannel)
    End Sub


    Protected Overrides Sub AddPhysicalCommandOverride()
    End Sub


    Protected Overrides Sub DeletePhysicalCommandOverride(physChannel As IPhysicalChannel)
    End Sub


    Protected Overrides Sub TestPhysicalCommandOverride(physChannel As IPhysicalChannel)
    End Sub

#End Region

End Class

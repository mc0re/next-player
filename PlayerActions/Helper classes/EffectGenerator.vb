Imports AudioPlayerLibrary


Public Class EffectGenerator
    Implements IEffectGenerator

    Public Function Generate(
        genType As GeneratedVolumeAutomationTypes,
        target As ISoundProducer,
        duration As TimeSpan
    ) As IPlayerAction Implements IEffectGenerator.Generate

        Dim eff As New PlayerActionEffect(genType, duration) With {
            .Name = If(genType = GeneratedVolumeAutomationTypes.FadeIn, "Auto fade in", "Auto fade out"),
            .TargetList = {target},
            .DelayType = If(genType = GeneratedVolumeAutomationTypes.FadeIn, DelayTypes.TimedFromStart, DelayTypes.TimedBeforeEnd),
            .DelayReference = DelayReferences.LastProducer,
            .ReferenceAction = target,
            .ExecutionType = ExecutionTypes.Parallel
        }

        If genType = GeneratedVolumeAutomationTypes.FadeOut Then
            eff.DelayBefore = duration
        End If

        target.GeneratedEffects = target.GeneratedEffects.Concat({eff}).ToList()

        Return eff
    End Function

End Class
